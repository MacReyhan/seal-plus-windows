using System.Text.Json.Serialization;

namespace SealPlus.Models;

public enum CookieMode { None, Browser, File }

public sealed class AppSettings
{
    public string DownloadDirectory { get; set; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos), "Seal Plus");

    public int MaxConcurrent { get; set; } = 2;

    // Video defaults
    public string VideoContainer { get; set; } = "mp4";       // mp4 | mkv
    public bool EmbedMetadata { get; set; } = true;
    public bool EmbedThumbnail { get; set; } = true;
    public bool EmbedSubtitles { get; set; } = false;

    // Audio defaults
    public string AudioFormat { get; set; } = "mp3";          // mp3 | m4a | opus | flac | wav
    public string AudioQuality { get; set; } = "0";           // 0 = best (VBR), 0-9

    // Network / auth
    public CookieMode CookieMode { get; set; } = CookieMode.None;
    public string CookieBrowser { get; set; } = "edge";
    public string CookieFile { get; set; } = "";

    public string ExtraArgs { get; set; } = "";

    // Advanced overrides (blank = auto-detect)
    public string YtDlpPathOverride { get; set; } = "";
    public string FfmpegPathOverride { get; set; } = "";

    public bool OpenFolderWhenDone { get; set; } = false;

    [JsonIgnore]
    public IReadOnlyList<string> VideoContainers { get; } = ["mp4", "mkv"];

    [JsonIgnore]
    public IReadOnlyList<string> AudioFormats { get; } = ["mp3", "m4a", "opus", "flac", "wav"];

    [JsonIgnore]
    public IReadOnlyList<string> Browsers { get; } = ["edge", "chrome", "firefox", "brave", "opera", "vivaldi"];
}
