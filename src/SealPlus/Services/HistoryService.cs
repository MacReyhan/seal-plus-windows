using System.Collections.ObjectModel;
using System.Text.Json;
using System.Text.Json.Serialization;
using SealPlus.Models;

namespace SealPlus.Services;

public sealed class HistoryService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    private readonly string _path = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SealPlus", "history.json");

    public ObservableCollection<HistoryEntry> Entries { get; } = new();

    public void Load()
    {
        try
        {
            if (!File.Exists(_path)) return;
            var json = File.ReadAllText(_path);
            var list = JsonSerializer.Deserialize<List<HistoryEntry>>(json, JsonOptions) ?? [];
            Entries.Clear();
            foreach (var entry in list.OrderByDescending(e => e.CompletedAt))
                Entries.Add(entry);
        }
        catch (Exception ex)
        {
            AppLog.Write("Failed to load history", ex);
        }
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            File.WriteAllText(_path, JsonSerializer.Serialize(Entries.ToList(), JsonOptions));
        }
        catch (Exception ex)
        {
            AppLog.Write("Failed to save history", ex);
        }
    }

    public void Add(HistoryEntry entry)
    {
        Entries.Insert(0, entry);
        while (Entries.Count > 500) Entries.RemoveAt(Entries.Count - 1);
        Save();
    }

    public void Remove(HistoryEntry entry)
    {
        Entries.Remove(entry);
        Save();
    }

    public void Clear()
    {
        Entries.Clear();
        Save();
    }
}
