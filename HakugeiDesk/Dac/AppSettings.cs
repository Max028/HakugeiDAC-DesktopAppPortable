using System.IO;
using System.Text.Json;

namespace HakugeiDesk.Dac;

/// <summary>Persisted app settings. Portable: lives next to the exe when that folder is writable. The EQ itself lives in the DAC.</summary>
public sealed class AppSettings
{
    /// <summary>UI language code (one of Languages); empty follows the Windows display language.</summary>
    public string Language { get; set; } = "";
    /// <summary>"" follows Windows' app mode, otherwise "light" or "dark".</summary>
    public string Theme { get; set; } = "";

    /// <summary>Order matches the arguments of L.T.</summary>
    public static readonly string[] Languages = { "it", "en", "zh", "ja", "fr", "de", "es", "pt" };

    static string FilePath => Path.Combine(DataFolder, "settings.json");

    public static readonly string DataFolder = ResolveDataFolder();

    public static AppSettings Load()
    {
        try
        {
            // ReadAllText drops a byte order mark, which a hand edit in Notepad may add.
            var s = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath)) ?? new AppSettings();
            if (!Languages.Contains(s.Language)) s.Language = "";
            if (s.Theme is not ("" or "light" or "dark")) s.Theme = "";
            return s;
        }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException)
        {
            return new AppSettings();
        }
    }

    public void Save()
    {
        Directory.CreateDirectory(DataFolder);
        var temp = FilePath + ".tmp";
        File.WriteAllBytes(temp, JsonSerializer.SerializeToUtf8Bytes(this, new JsonSerializerOptions { WriteIndented = true }));
        File.Move(temp, FilePath, overwrite: true);
    }

    static string ResolveDataFolder()
    {
        var portable = Path.Combine(AppContext.BaseDirectory, "HakugeiData");
        try
        {
            Directory.CreateDirectory(portable);
            var probe = Path.Combine(portable, ".write-test");
            File.WriteAllText(probe, "");
            File.Delete(probe);
            return portable;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HakugeiDesk");
        }
    }
}
