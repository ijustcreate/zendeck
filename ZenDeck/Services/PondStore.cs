using System.Text.Json;

namespace ZenDeck.Services;

public sealed class PondSaveState
{
    public int Version { get; set; } = 1;
    public string ActiveSlotId { get; set; } = "pond-slot-1";
    public List<PondSaveSlot> Slots { get; set; } = [];
}

public sealed class PondSaveSlot
{
    public string SlotId { get; set; } = "";
    public string Name { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public DateTimeOffset LastOpenedAt { get; set; }
    public string ThemeId { get; set; } = "morning";
    public PondStats Pond { get; set; } = new();
    public List<PondFish> Fish { get; set; } = [];
    public List<PondFrog> Frogs { get; set; } = [];
    public List<PondPlant> Plants { get; set; } = [];
    public PondSettings Settings { get; set; } = new();
}

public sealed class PondStats
{
    public double Clarity { get; set; } = 0.86;
    public double Mood { get; set; } = 0.72;
    public double Bloom { get; set; } = 0.35;
    public double Food { get; set; } = 0.15;
    public int Visits { get; set; }
    public double TotalOpenSeconds { get; set; }
}

public sealed class PondFish
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public double X { get; set; }
    public double Y { get; set; }
    public double Vx { get; set; }
    public double Vy { get; set; }
    public double Angle { get; set; }
    public double Speed { get; set; } = 18;
    public double Size { get; set; } = 38;
    public double Hunger { get; set; } = 0.35;
    public double Digestion { get; set; }
    public double Depth { get; set; } = 0.45;
    public double AgeScale { get; set; } = 0.72;
    public string FavoriteFood { get; set; } = "flakes";
    public string Pattern { get; set; } = "kohaku";
    public int SkinAtlasSize { get; set; } = 32;
    public string SkinPixels { get; set; } = "";
    public string SkinMode { get; set; } = "repeat-segments";
    public bool SkinGlow { get; set; } = true;
    public double Mood { get; set; } = 0.7;
    public PondPoint? Target { get; set; }
}

public sealed class PondPlant
{
    public string Id { get; set; } = "";
    public string Type { get; set; } = "lilyPad";
    public double X { get; set; }
    public double Y { get; set; }
    public double Size { get; set; }
    public double Rotation { get; set; }
    public double Growth { get; set; } = 0.7;
    public double Bloom { get; set; } = 0.35;
}

public sealed class PondFrog
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "Frog";
    public double X { get; set; }
    public double Y { get; set; }
    public double Age { get; set; }
    public double Hunger { get; set; } = 0.35;
    public string Stage { get; set; } = "tadpole";
    public string? PadId { get; set; }
    public PondPoint? Target { get; set; }
}

public sealed class PondSettings
{
    public bool LowPowerMode { get; set; }
    public int FpsCap { get; set; } = 24;
    public string Particles { get; set; } = "normal";
    public bool SoundEnabled { get; set; }
    public bool ReducedMotion { get; set; }
    public bool ShowLabels { get; set; } = true;
    public string RippleSensitivity { get; set; } = "normal";
    public double TimeOfDay { get; set; } = 0.25;
}

public sealed class PondPoint
{
    public double X { get; set; }
    public double Y { get; set; }
}

public static class PondStore
{
    public const string StorageKey = "felix.asus.zenPond.v1";
    private static readonly string DirectoryPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ZenDeck");
    private static readonly string FilePath = Path.Combine(DirectoryPath, $"{StorageKey}.json");
    private static readonly string BackupDirectoryPath = Path.Combine(DirectoryPath, "PondBackups");
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public static PondSaveState Load()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                var state = JsonSerializer.Deserialize<PondSaveState>(File.ReadAllText(FilePath));
                if (state?.Version == 1 && state.Slots.Count > 0)
                {
                    NormalizeSlots(state);
                    ApplyOfflineProgress(GetActiveSlot(state));
                    Save(state);
                    return state;
                }
            }
        }
        catch
        {
            TryBackupCorruptSave();
        }

        var fresh = CreateDefaultState();
        Save(fresh);
        return fresh;
    }

    public static void Save(PondSaveState state)
    {
        Directory.CreateDirectory(DirectoryPath);
        BackupExistingSave();
        var tempPath = Path.Combine(DirectoryPath, $"{StorageKey}.tmp");
        File.WriteAllText(tempPath, JsonSerializer.Serialize(state, JsonOptions));
        if (File.Exists(FilePath))
            File.Replace(tempPath, FilePath, null);
        else
            File.Move(tempPath, FilePath);
    }

    public static PondSaveSlot GetActiveSlot(PondSaveState state) =>
        state.Slots.FirstOrDefault(slot => slot.SlotId == state.ActiveSlotId) ?? state.Slots[0];

    public static PondSaveState CreateDefaultState()
    {
        var slots = Enumerable.Range(0, 7)
            .Select(index => CreateDefaultSlot(index, SlotTheme(index), SlotName(index)))
            .ToList();
        return new PondSaveState { ActiveSlotId = slots[0].SlotId, Slots = slots };
    }

    public static PondSaveSlot CreateDefaultSlot(int index, string themeId, string name)
    {
        var now = DateTimeOffset.UtcNow;
        return new PondSaveSlot
        {
            SlotId = $"pond-slot-{index + 1}",
            Name = name,
            CreatedAt = now,
            UpdatedAt = now,
            LastOpenedAt = now,
            ThemeId = themeId,
            Fish =
            [
                MakeFish(0, 1326, 461),
                MakeFish(1, 1326, 461),
                MakeFish(2, 1326, 461)
            ],
            Plants =
            [
                new() { Id = $"plant-{index}-0", Type = "lilyPad", X = 0.16, Y = 0.38, Size = 62, Rotation = Random.Shared.NextDouble() * Math.Tau, Growth = 0.76 },
                new() { Id = $"plant-{index}-1", Type = "lilyPad", X = 0.84, Y = 0.68, Size = 70, Rotation = Random.Shared.NextDouble() * Math.Tau, Growth = 0.82 },
                new() { Id = $"plant-{index}-2", Type = "lotus", X = 0.72, Y = 0.62, Size = 46, Rotation = Random.Shared.NextDouble() * Math.Tau, Growth = 0.72 }
            ]
        };
    }

    private static PondFish MakeFish(int index, double width, double height)
    {
        string[] names = ["Momo", "Pixel", "Lotus", "Pebble", "Ghost", "Saffron", "Comet"];
        string[] patterns = ["kohaku", "sanke", "showa", "tancho", "ghost"];
        return new PondFish
        {
            Id = $"fish-{index}-{Guid.NewGuid():N}",
            Name = names[index % names.Length],
            X = width * (0.25 + 0.12 * index),
            Y = height * (0.35 + 0.12 * ((index + 1) % 3)),
            Angle = Random.Shared.NextDouble() * Math.Tau,
            Speed = 12 + Random.Shared.NextDouble() * 10,
            Size = 34 + Random.Shared.NextDouble() * 10,
            Hunger = 0.25 + Random.Shared.NextDouble() * 0.45,
            Depth = 0.2 + Random.Shared.NextDouble() * 0.65,
            AgeScale = 0.65 + Random.Shared.NextDouble() * 0.3,
            FavoriteFood = index % 3 == 0 ? "flakes" : index % 3 == 1 ? "pellets" : "greens",
            Pattern = patterns[index % patterns.Length]
        };
    }

    private static void NormalizeSlots(PondSaveState state)
    {
        for (var i = 0; i < state.Slots.Count && i < 7; i++)
        {
            if (string.IsNullOrWhiteSpace(state.Slots[i].Name))
                state.Slots[i].Name = SlotName(i);
            if (string.IsNullOrWhiteSpace(state.Slots[i].SlotId))
                state.Slots[i].SlotId = $"pond-slot-{i + 1}";
            state.Slots[i].Settings ??= new PondSettings();
            state.Slots[i].Pond ??= new PondStats();
            state.Slots[i].Fish ??= [];
            state.Slots[i].Frogs ??= [];
            state.Slots[i].Plants ??= [];
        }

        for (var i = state.Slots.Count; i < 7; i++)
            state.Slots.Add(CreateDefaultSlot(i, SlotTheme(i), SlotName(i)));

        if (state.Slots.Count > 7)
            state.Slots = state.Slots.Take(7).ToList();

        if (!state.Slots.Any(slot => slot.SlotId == state.ActiveSlotId))
            state.ActiveSlotId = state.Slots[0].SlotId;
    }

    private static string SlotName(int index)
    {
        string[] names = ["Pond One", "Pond Two", "Pond Three", "Pond Four", "Pond Five", "Pond Six", "Pond Seven"];
        return names[Math.Clamp(index, 0, names.Length - 1)];
    }

    private static string SlotTheme(int index)
    {
        string[] themes = ["morning", "rain", "night", "noon", "dusk", "morning", "rain"];
        return themes[index % themes.Length];
    }

    private static void ApplyOfflineProgress(PondSaveSlot slot)
    {
        var now = DateTimeOffset.UtcNow;
        var elapsedHours = Math.Min(Math.Max(0, (now - slot.LastOpenedAt).TotalHours), 72);
        if (elapsedHours <= 0.01)
        {
            slot.LastOpenedAt = now;
            slot.UpdatedAt = now;
            return;
        }

        var overfedPenalty = slot.Pond.Food > 0.8 ? elapsedHours * 0.0015 : 0;
        slot.Pond.Food = Clamp01(slot.Pond.Food - elapsedHours * 0.02);
        slot.Pond.Clarity = Clamp01(slot.Pond.Clarity + elapsedHours * 0.001 - overfedPenalty);
        slot.Pond.Bloom = Clamp01(slot.Pond.Bloom + elapsedHours * 0.003);
        slot.Pond.Mood = Clamp01(slot.Pond.Mood + (0.58 - slot.Pond.Mood) * Math.Min(0.35, elapsedHours / 72) + 0.015);
        slot.Pond.Visits++;
        foreach (var plant in slot.Plants)
            plant.Growth = Clamp01(plant.Growth + elapsedHours * 0.002);
        slot.LastOpenedAt = now;
        slot.UpdatedAt = now;
    }

    private static double Clamp01(double value) => Math.Clamp(value, 0, 1);

    private static void TryBackupCorruptSave()
    {
        try
        {
            if (!File.Exists(FilePath)) return;
            File.Copy(FilePath, Path.Combine(DirectoryPath, $"{StorageKey}.corrupt-{DateTimeOffset.UtcNow:yyyyMMddHHmmss}.json"), true);
        }
        catch { }
    }

    private static void BackupExistingSave()
    {
        try
        {
            if (!File.Exists(FilePath)) return;
            Directory.CreateDirectory(BackupDirectoryPath);
            var backupPath = Path.Combine(BackupDirectoryPath, $"{StorageKey}.{DateTimeOffset.UtcNow:yyyyMMdd-HHmmss-fff}.json");
            File.Copy(FilePath, backupPath, false);

            var backups = Directory.GetFiles(BackupDirectoryPath, $"{StorageKey}.*.json")
                .OrderByDescending(File.GetCreationTimeUtc)
                .Skip(40);
            foreach (var backup in backups)
                File.Delete(backup);
        }
        catch { }
    }
}
