using System.Text.Json.Serialization;

namespace SealPlus.Models;

public sealed class HistoryEntry
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Title { get; set; } = "";
    public string Author { get; set; } = "";
    public string Url { get; set; } = "";
    public string? ThumbnailUrl { get; set; }
    public string FilePath { get; set; } = "";
    public string Kind { get; set; } = "Video";
    public string FormatLabel { get; set; } = "";
    public DateTimeOffset CompletedAt { get; set; } = DateTimeOffset.Now;

    [JsonIgnore]
    public string KindGlyph => Kind == "Audio" ? "\uE8D6" : "\uE714";

    [JsonIgnore]
    public bool FileExists => !string.IsNullOrWhiteSpace(FilePath) && File.Exists(FilePath);

    [JsonIgnore]
    public string Subtitle => $"{Kind} • {FormatLabel} • {CompletedAt.LocalDateTime:MMM d, yyyy HH:mm}";
}

