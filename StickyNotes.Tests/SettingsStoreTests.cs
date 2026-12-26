using Xunit;

namespace StickyNotes.Tests;

public class SettingsStoreTests : IDisposable
{
    private readonly string _tempDirectory;

    public SettingsStoreTests()
    {
        _tempDirectory = Path.Combine(Path.GetTempPath(), "StickyNotesTests", Guid.NewGuid().ToString("N"));
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDirectory))
        {
            Directory.Delete(_tempDirectory, recursive: true);
        }
    }

    [Fact]
    public void SaveAndLoad_RoundTripsSize()
    {
        string path = Path.Combine(_tempDirectory, "settings.json");
        var settings = new NoteSettings { Width = 640, Height = 480 };

        SettingsStore.Save(settings, path);
        NoteSettings loaded = SettingsStore.Load(path);

        Assert.Equal(640, loaded.Width);
        Assert.Equal(480, loaded.Height);
    }

    [Fact]
    public void Load_MissingFile_ReturnsDefaults()
    {
        string path = Path.Combine(_tempDirectory, "missing.json");

        NoteSettings loaded = SettingsStore.Load(path);

        Assert.Equal(NoteSettings.DefaultWidth, loaded.Width);
        Assert.Equal(NoteSettings.DefaultHeight, loaded.Height);
    }

    [Fact]
    public void Load_CorruptFile_ReturnsDefaults()
    {
        Directory.CreateDirectory(_tempDirectory);
        string path = Path.Combine(_tempDirectory, "settings.json");
        File.WriteAllText(path, "{ not valid json !!");

        NoteSettings loaded = SettingsStore.Load(path);

        Assert.Equal(NoteSettings.DefaultWidth, loaded.Width);
        Assert.Equal(NoteSettings.DefaultHeight, loaded.Height);
    }

    [Fact]
    public void Save_ClampsOutOfRangeValues()
    {
        string path = Path.Combine(_tempDirectory, "settings.json");
        var settings = new NoteSettings { Width = 1, Height = 999_999 };

        SettingsStore.Save(settings, path);
        NoteSettings loaded = SettingsStore.Load(path);

        Assert.Equal(NoteSettings.MinWidth, loaded.Width);
        Assert.Equal(NoteSettings.MaxDimension, loaded.Height);
    }
}
