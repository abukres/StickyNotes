using System.Text.Json;

namespace StickyNotes;

/// <summary>
/// Settings shared by all notes; currently only the size that new notes open with.
/// </summary>
internal sealed class NoteSettings
{
    public const int DefaultWidth = 383;
    public const int DefaultHeight = 500;
    public const int MinWidth = 220;
    public const int MinHeight = 200;
    public const int MaxDimension = 20000;

    public int Width { get; set; } = DefaultWidth;

    public int Height { get; set; } = DefaultHeight;

    public void Normalize()
    {
        Width = Math.Clamp(Width, MinWidth, MaxDimension);
        Height = Math.Clamp(Height, MinHeight, MaxDimension);
    }
}

/// <summary>
/// Loads and saves <see cref="NoteSettings"/> as JSON in the user's application data folder.
/// </summary>
internal static class SettingsStore
{
    private static readonly JsonSerializerOptions SerializerOptions = new() { WriteIndented = true };

    public static string DefaultPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "StickyNotes",
        "settings.json");

    public static NoteSettings Load(string? path = null)
    {
        path ??= DefaultPath;
        try
        {
            if (File.Exists(path))
            {
                NoteSettings? settings = JsonSerializer.Deserialize<NoteSettings>(File.ReadAllText(path));
                if (settings != null)
                {
                    settings.Normalize();
                    return settings;
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or NotSupportedException)
        {
            // Unreadable or corrupt settings fall back to the defaults.
        }

        var defaults = new NoteSettings();
        defaults.Normalize();
        return defaults;
    }

    public static void Save(NoteSettings settings, string? path = null)
    {
        path ??= DefaultPath;
        try
        {
            settings.Normalize();
            string? directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllText(path, JsonSerializer.Serialize(settings, SerializerOptions));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or JsonException)
        {
            // Saving the size is best effort; a failure must not crash a note.
        }
    }
}
