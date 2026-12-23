using System.Globalization;
using System.IO;
using System.Text.Json;

namespace TruckSimSaveStudio.Desktop;

/// <summary>Look and language of the application. A missing or damaged file gives the defaults.</summary>
public sealed class Settings
{
    private static readonly string File_ = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TruckSimSaveStudio", "settings.json");

    public static Settings Current { get; } = Load();

    public bool Dark { get; set; } // the cream theme is the default
    [System.Text.Json.Serialization.JsonIgnore] public bool Light { get => !Dark; set => Dark = !value; }
    public string Language { get; set; } = "";
    public bool SidebarCollapsed { get; set; }
    public string LastSave { get; set; } = ""; // folder of the last opened save

    public void ApplyLanguage()
    {
        if (Language is "en" or "ro")
            CultureInfo.CurrentUICulture = CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.GetCultureInfo(Language);
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(File_)!);
            File.WriteAllText(File_, JsonSerializer.Serialize(this));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // losing a preference must not stop the editor
        }
    }

    private static Settings Load()
    {
        try
        {
            return JsonSerializer.Deserialize<Settings>(File.ReadAllText(File_)) ?? new Settings();
        }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException)
        {
            return new Settings();
        }
    }
}
