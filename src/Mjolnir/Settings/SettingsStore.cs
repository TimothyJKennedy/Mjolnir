using System.Text.Json;

namespace Mjolnir.Settings;

internal static class SettingsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    private static string SettingsDirectory =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Mjolnir");

    private static string SettingsPath => Path.Combine(SettingsDirectory, "settings.json");

    internal static ActivationSettings Load()
    {
        try
        {
            if (!File.Exists(SettingsPath))
            {
                return new ActivationSettings();
            }

            var json = File.ReadAllText(SettingsPath);
            return JsonSerializer.Deserialize<ActivationSettings>(json, JsonOptions) ?? new ActivationSettings();
        }
        catch
        {
            return new ActivationSettings();
        }
    }

    internal static void Save(ActivationSettings settings)
    {
        Directory.CreateDirectory(SettingsDirectory);
        var json = JsonSerializer.Serialize(settings, JsonOptions);
        File.WriteAllText(SettingsPath, json);
    }
}

internal static class ActivationSettingsProvider
{
    private static readonly object Lock = new();
    private static ActivationSettings _current = SettingsStore.Load();

    internal static event Action? SettingsChanged;

    internal static ActivationSettings Current
    {
        get
        {
            lock (Lock)
            {
                return _current.Clone();
            }
        }
    }

    internal static void Update(ActivationSettings settings)
    {
        lock (Lock)
        {
            _current = settings.Clone();
            SettingsStore.Save(_current);
        }

        SettingsChanged?.Invoke();
    }
}
