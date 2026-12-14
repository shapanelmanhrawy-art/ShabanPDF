using System.Text.Json;
namespace Shaban.Core;

public sealed class Settings
{
    public string? LastFile { get; set; }
    public int LastPage { get; set; }
    public double Zoom { get; set; } = 1;
    public bool TwoPages { get; set; }

    public static Settings Load(string path)
    {
        try { return JsonSerializer.Deserialize<Settings>(File.ReadAllText(path)) ?? new(); }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException) { return new(); }
    }

    /// <summary>Writes to a temp file first so a crash cannot leave a half-written settings file.</summary>
    public void Save(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        File.WriteAllText(path + ".tmp", JsonSerializer.Serialize(this));
        File.Move(path + ".tmp", path, true);
    }
}
