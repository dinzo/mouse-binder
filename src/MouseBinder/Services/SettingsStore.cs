using System.Text.Json;
using System.Text.Json.Serialization;
using MouseBinder.Models;

namespace MouseBinder.Services;

internal sealed class SettingsStore
{
    private readonly JsonSerializerOptions _serializerOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    internal SettingsStore()
    {
        SettingsDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "MouseBinder");
        SettingsPath = Path.Combine(SettingsDirectory, "settings.json");
    }

    internal string SettingsDirectory { get; }

    internal string SettingsPath { get; }

    internal (BindingSettings Settings, bool IsFirstRun, string? Warning) Load()
    {
        if (!File.Exists(SettingsPath))
        {
            return (new BindingSettings(), true, null);
        }

        try
        {
            var json = File.ReadAllText(SettingsPath);
            var settings = JsonSerializer.Deserialize<BindingSettings>(json, _serializerOptions)
                           ?? new BindingSettings();
            settings.Target ??= KeyboardShortcut.DefaultTarget;
            settings.Target.VirtualKeys ??= [];
            settings.Target.VirtualKeys = settings.Target.VirtualKeys
                .Distinct()
                .Take(3)
                .ToList();

            // The previous build offered plain F13 as its dedicated preset.
            // Upgrade that preset to the newly requested Shift+F13 chord.
            if (settings.Target.VirtualKeys.Count == 1 &&
                settings.Target.VirtualKeys[0] == (ushort)Keys.F13)
            {
                settings.Target = KeyboardShortcut.DefaultTarget;
            }

            return (settings, false, null);
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or JsonException)
        {
            return (
                new BindingSettings(),
                true,
                $"The saved settings could not be read, so defaults were loaded: {exception.Message}");
        }
    }

    internal void Save(BindingSettings settings)
    {
        Directory.CreateDirectory(SettingsDirectory);
        var temporaryPath = SettingsPath + ".tmp";
        var json = JsonSerializer.Serialize(settings, _serializerOptions);
        File.WriteAllText(temporaryPath, json);
        File.Move(temporaryPath, SettingsPath, overwrite: true);
    }
}
