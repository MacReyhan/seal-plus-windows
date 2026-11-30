using System.Collections.Concurrent;
using System.IO;
using Microsoft.UI.Xaml.Media.Imaging;

namespace SealPlus.Services;

/// <summary>
/// Loads remote thumbnails into memory. Using HttpClient + a memory stream is more
/// reliable than handing a URL straight to BitmapImage, and results are cached.
/// </summary>
public static class ImageLoader
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(20) };
    private static readonly ConcurrentDictionary<string, BitmapImage> Cache = new();

    public static async Task<BitmapImage?> LoadAsync(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return null;
        if (Cache.TryGetValue(url, out var cached)) return cached;

        try
        {
            // Stay on the UI thread: BitmapImage has thread affinity and must be
            // created where the XAML tree lives.
            var bytes = await Http.GetByteArrayAsync(url);
            if (bytes.Length == 0) return null;

            using var stream = new MemoryStream(bytes);
            var bitmap = new BitmapImage();
            await bitmap.SetSourceAsync(stream.AsRandomAccessStream());

            Cache[url] = bitmap;
            return bitmap;
        }
        catch (Exception ex)
        {
            AppLog.Write($"Thumbnail load failed: {url}", ex);
            return null;
        }
    }

    public static void Clear() => Cache.Clear();
}
