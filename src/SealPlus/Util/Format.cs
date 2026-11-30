namespace SealPlus.Util;

public static class Format
{
    public static string Bytes(double? bytes)
    {
        if (bytes is null or <= 0) return "—";
        string[] units = ["B", "KB", "MB", "GB", "TB"];
        var value = bytes.Value;
        var i = 0;
        while (value >= 1024 && i < units.Length - 1)
        {
            value /= 1024;
            i++;
        }
        return i <= 1 ? $"{value:0} {units[i]}" : $"{value:0.0} {units[i]}";
    }

    public static string Speed(double? bytesPerSecond)
    {
        if (bytesPerSecond is null or <= 0) return "";
        return Bytes(bytesPerSecond) + "/s";
    }

    public static string Duration(double? seconds)
    {
        if (seconds is null or <= 0) return "—";
        var t = TimeSpan.FromSeconds(seconds.Value);
        return t.TotalHours >= 1
            ? $"{(int)t.TotalHours}:{t.Minutes:00}:{t.Seconds:00}"
            : $"{t.Minutes}:{t.Seconds:00}";
    }

    public static string Eta(double? seconds)
    {
        if (seconds is null or <= 0) return "";
        var t = TimeSpan.FromSeconds(seconds.Value);
        return t.TotalHours >= 1 ? $"{(int)t.TotalHours}h {t.Minutes}m left" : $"{t.Minutes}m {t.Seconds}s left";
    }

    public static string Count(double? count)
    {
        if (count is null or <= 0) return "—";
        var v = count.Value;
        return v switch
        {
            >= 1_000_000_000 => $"{v / 1_000_000_000:0.0}B",
            >= 1_000_000 => $"{v / 1_000_000:0.0}M",
            >= 1_000 => $"{v / 1_000:0.0}K",
            _ => $"{v:0}"
        };
    }

    public static string UploadDate(string? ytDate)
    {
        if (string.IsNullOrWhiteSpace(ytDate) || ytDate.Length != 8) return "—";
        return DateTime.TryParseExact(ytDate, "yyyyMMdd", null,
            System.Globalization.DateTimeStyles.None, out var dt)
            ? dt.ToString("MMM d, yyyy")
            : ytDate;
    }

    /// <summary>Splits a raw command-line string into arguments, honouring quotes.</summary>
    public static List<string> SplitArgs(string? raw)
    {
        var result = new List<string>();
        if (string.IsNullOrWhiteSpace(raw)) return result;

        var current = new System.Text.StringBuilder();
        var inQuotes = false;
        var quoteChar = '"';

        foreach (var c in raw)
        {
            if (inQuotes)
            {
                if (c == quoteChar) inQuotes = false;
                else current.Append(c);
            }
            else if (c is '"' or '\'')
            {
                inQuotes = true;
                quoteChar = c;
            }
            else if (char.IsWhiteSpace(c))
            {
                if (current.Length > 0)
                {
                    result.Add(current.ToString());
                    current.Clear();
                }
            }
            else
            {
                current.Append(c);
            }
        }

        if (current.Length > 0) result.Add(current.ToString());
        return result;
    }
}
