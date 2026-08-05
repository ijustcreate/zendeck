using System.Text.Json;

namespace ZenDeck.Services;

public sealed class ZenDeckConfig
{
    public string Version { get; set; } = "1.0";
    public string ActiveTab { get; set; } = "FELIX";
    public string ActiveProfile { get; set; } = "Work";
    public bool SoundEnabled { get; set; } = true;
    public double MasterVolume { get; set; } = 0.45;
    public double TouchSensitivity { get; set; } = 1.35;
    public bool ConfirmDestructiveActions { get; set; } = true;
    public bool ReduceMotion { get; set; }
    public string Theme { get; set; } = "Dark Neon";
    public bool ShowZenCursor { get; set; } = true;
    public double ZenCursorSize { get; set; } = 30;
    public double RpgLightDirection { get; set; } = 45;
    public double PondDayMinutes { get; set; } = 30;
    public bool PianoShowLabels { get; set; } = true;
    public string LastDjTrackPath { get; set; } = "";
    public double LastDjTrackSeconds { get; set; }
    public List<FelixQuickKeyConfig> FelixQuickKeys { get; set; } =
    [
        new("WRITE", "notes", true),
        new("CODEX", "codex", true),
        new("RUN PROJECT", "run", true),
        new("UI SHOT", "shot", true),
        new("IMAGE", "pictures", true),
        new("IDEA VAULT", "notes", true),
        new("FOCUS 15", "focus", true)
    ];
    public TrackpadConfig Trackpad { get; set; } = new();
    public List<string> EnabledTabs { get; set; } =
        ["FELIX", "POND", "MEDITATE", "PIANO", "DJ", "LOOP", "RPG", "BUGS"];
}

public sealed record FelixQuickKeyConfig(string Label, string Action, bool Pinned)
{
    public int UsageCount { get; set; }
}

public sealed class TrackpadConfig
{
    public bool Enabled { get; set; } = true;
    public string Mode { get; set; } = "native-windows";
    public double Sensitivity { get; set; } = 1.35;
    public double Acceleration { get; set; } = 1.0;
    public double ScrollSensitivity { get; set; } = 1.0;
    public int TapThresholdMs { get; set; } = 180;
    public double DragThresholdPx { get; set; } = 8;
    public bool InvertScroll { get; set; }
    public bool ShowClickZones { get; set; } = true;
    public bool HapticsOrSound { get; set; } = true;
}

public static class ConfigStore
{
    private static readonly string DirectoryPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ZenDeck");
    private static readonly string FilePath = Path.Combine(DirectoryPath, "zendeck.config.json");

    public static ZenDeckConfig Load()
    {
        try
        {
            if (File.Exists(FilePath))
                return JsonSerializer.Deserialize<ZenDeckConfig>(File.ReadAllText(FilePath)) ?? new ZenDeckConfig();
        }
        catch { }
        return new ZenDeckConfig();
    }

    public static void Save(ZenDeckConfig config)
    {
        Directory.CreateDirectory(DirectoryPath);
        File.WriteAllText(FilePath, JsonSerializer.Serialize(config, new JsonSerializerOptions { WriteIndented = true }));
    }
}
