using System.Text.Json.Serialization;

namespace SealPlus.Models;

public sealed class MediaFormat
{
    [JsonPropertyName("format_id")] public string? FormatId { get; set; }
    [JsonPropertyName("ext")] public string? Ext { get; set; }
    [JsonPropertyName("width")] public int? Width { get; set; }
    [JsonPropertyName("height")] public int? Height { get; set; }
    [JsonPropertyName("fps")] public double? Fps { get; set; }
    [JsonPropertyName("vcodec")] public string? VCodec { get; set; }
    [JsonPropertyName("acodec")] public string? ACodec { get; set; }
    [JsonPropertyName("abr")] public double? Abr { get; set; }
    [JsonPropertyName("tbr")] public double? Tbr { get; set; }
    [JsonPropertyName("filesize")] public double? FileSize { get; set; }
    [JsonPropertyName("filesize_approx")] public double? FileSizeApprox { get; set; }
    [JsonPropertyName("format_note")] public string? FormatNote { get; set; }
    [JsonPropertyName("dynamic_range")] public string? DynamicRange { get; set; }
    [JsonPropertyName("resolution")] public string? Resolution { get; set; }
    [JsonPropertyName("protocol")] public string? Protocol { get; set; }

    [JsonIgnore] public bool HasVideo => !string.IsNullOrEmpty(VCodec) && VCodec != "none";
    [JsonIgnore] public bool HasAudio => !string.IsNullOrEmpty(ACodec) && ACodec != "none";
    [JsonIgnore] public double? Size => FileSize ?? FileSizeApprox;
    [JsonIgnore] public bool IsHdr => DynamicRange is not null && DynamicRange != "SDR";
}

/// <summary>A selectable download quality shown in the UI.</summary>
public sealed record QualityOption(
    string Label,
    string Detail,
    string Expression,
    double? Size,
    bool IsBest = false,
    string? VideoFormatId = null,
    bool IsVideoOnly = false)
{
    public string SizeText => Util.Format.Bytes(Size);
    public bool HasSize => Size is > 0;
}

public sealed class MediaInfo
{
    [JsonPropertyName("id")] public string? Id { get; set; }
    [JsonPropertyName("title")] public string? Title { get; set; }
    [JsonPropertyName("description")] public string? Description { get; set; }
    [JsonPropertyName("uploader")] public string? Uploader { get; set; }
    [JsonPropertyName("channel")] public string? Channel { get; set; }
    [JsonPropertyName("duration")] public double? Duration { get; set; }
    [JsonPropertyName("thumbnail")] public string? Thumbnail { get; set; }
    [JsonPropertyName("webpage_url")] public string? WebpageUrl { get; set; }
    [JsonPropertyName("original_url")] public string? OriginalUrl { get; set; }
    [JsonPropertyName("extractor")] public string? Extractor { get; set; }
    [JsonPropertyName("extractor_key")] public string? ExtractorKey { get; set; }
    [JsonPropertyName("view_count")] public double? ViewCount { get; set; }
    [JsonPropertyName("upload_date")] public string? UploadDate { get; set; }
    [JsonPropertyName("is_live")] public bool? IsLive { get; set; }
    [JsonPropertyName("formats")] public List<MediaFormat>? Formats { get; set; }

    [JsonIgnore] public string Author => Uploader ?? Channel ?? "Unknown";
    [JsonIgnore] public string SourceLabel => (Extractor ?? ExtractorKey ?? "web").ToLowerInvariant();
    [JsonIgnore] public string SafeUrl => WebpageUrl ?? OriginalUrl ?? string.Empty;
    [JsonIgnore] public string DurationText => Util.Format.Duration(Duration);
    [JsonIgnore] public string ViewsText => Util.Format.Count(ViewCount) + " views";
    [JsonIgnore] public string UploadedText => Util.Format.UploadDate(UploadDate);
    [JsonIgnore] public bool IsLiveStream => IsLive == true;

    /// <summary>
    /// Curated, de-duplicated video qualities, highest first. Video-only streams are
    /// preferred because yt-dlp will merge the best audio track into them.
    /// </summary>
    public IReadOnlyList<QualityOption> BuildVideoOptions()
    {
        var options = new List<QualityOption>
        {
            new("Best available", "Highest quality this source offers", "bv*+ba/b", null, IsBest: true)
        };

        var formats = Formats ?? [];
        var videoFormats = formats.Where(f => f.HasVideo && f.Height is > 0).ToList();
        if (videoFormats.Count == 0) return options;

        var groups = videoFormats
            .GroupBy(f => f.Height!.Value)
            .OrderByDescending(g => g.Key)
            .Select(g => new
            {
                Height = g.Key,
                VideoOnly = g.Where(f => !f.HasAudio)
                    .OrderByDescending(f => f.Fps ?? 0)
                    .ThenByDescending(f => f.Tbr ?? 0)
                    .FirstOrDefault(),
                Combined = g.Where(f => f.HasAudio)
                    .OrderByDescending(f => f.Fps ?? 0)
                    .ThenByDescending(f => f.Tbr ?? 0)
                    .FirstOrDefault()
            });

        foreach (var group in groups.Take(9))
        {
            var chosen = group.VideoOnly ?? group.Combined;
            if (chosen?.FormatId is null) continue;

            var expression = group.VideoOnly is not null
                ? $"{chosen.FormatId}+ba/{chosen.FormatId}"
                : chosen.FormatId;

            var fps = chosen.Fps is > 0 ? $"{(int)Math.Round(chosen.Fps.Value)}fps" : null;
            var hdr = chosen.IsHdr ? "HDR" : null;
            var size = chosen.Size is > 0 ? Util.Format.Bytes(chosen.Size) : null;
            var detail = string.Join(" • ", new[]
                {
                    fps, hdr, chosen.Ext?.ToUpperInvariant(), size
                }
                .Where(s => !string.IsNullOrWhiteSpace(s)));

            var label = fps is null ? $"{group.Height}p" : $"{group.Height}p{Math.Round(chosen.Fps!.Value)}";
            options.Add(new QualityOption(label, detail, expression, chosen.Size,
                VideoFormatId: chosen.FormatId,
                IsVideoOnly: group.VideoOnly is not null));
        }

        return options;
    }

    /// <summary>Audio bitrate tiers derived from the streams the source actually provides.</summary>
    public IReadOnlyList<QualityOption> BuildAudioOptions()
    {
        var options = new List<QualityOption>
        {
            new("Best available", "Highest bitrate stream this source offers", "ba/b", null, IsBest: true)
        };

        var formats = Formats ?? [];
        var audio = formats.Where(f => f.HasAudio && !f.HasVideo).ToList();
        if (audio.Count == 0) audio = formats.Where(f => f.HasAudio).ToList();
        if (audio.Count == 0) return options;

        foreach (var tier in new[] { 160, 128, 96, 64 })
        {
            var candidate = audio
                .Where(f => f.Abr is > 0 && f.Abr <= tier + 8)
                .OrderByDescending(f => f.Abr)
                .ThenByDescending(f => f.Tbr ?? 0)
                .FirstOrDefault();

            if (candidate?.FormatId is null) continue;

            var kbps = candidate.Abr is > 0 ? Math.Round(candidate.Abr!.Value) : (double?)null;
            var label = kbps is not null ? $"{kbps:0} kbps" : $"{tier} kbps";
            if (options.Any(o => o.Label == label)) continue;

            var size = candidate.Size is > 0 ? Util.Format.Bytes(candidate.Size) : null;
            var detail = string.Join(" • ", new[]
                {
                    candidate.Ext?.ToUpperInvariant(), size
                }
                .Where(s => !string.IsNullOrWhiteSpace(s)));

            options.Add(new QualityOption(label, detail, candidate.FormatId, candidate.Size));
        }

        return options;
    }
}
