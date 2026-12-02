using System.Text.Json;

namespace PokeIdleMulti;

internal static class AppPaths
{
    /// <summary>Data folder. POKEIDLE_MULTI_DATA overrides it (used for testing without touching real profiles).</summary>
    public static readonly string Root =
        Environment.GetEnvironmentVariable("POKEIDLE_MULTI_DATA") is { Length: > 0 } custom
            ? Path.GetFullPath(custom)
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PokeIdleMulti");

    public static string SettingsFile => Path.Combine(Root, "settings.json");

    public static string SelfTestFile => Path.Combine(Root, "selftest.json");

    /// <summary>WebView2 user data folder for a slot (0-based). Each one is a fully separate browser profile.</summary>
    public static string Profile(int slot) => Path.Combine(Root, "Profiles", $"Slot{slot + 1}");
}

internal sealed class AppSettings
{
    /// <summary>
    /// PokeIdle's rules allow at most 4 accounts per person and 4 connected at once per network.
    /// Do not raise this.
    /// </summary>
    public const int MaxSlots = 4;

    public int SlotCount { get; set; } = MaxSlots;
    public double[] Zoom { get; set; } = new double[MaxSlots];
    public int[]? WindowBounds { get; set; }
    public bool Maximized { get; set; } = true;

    /// <summary>"System", "Light" or "Dark".</summary>
    public string Theme { get; set; } = "System";

    /// <summary>Grid position → slot index. Positions are row-major: top-left, top-right, bottom-left, bottom-right.</summary>
    public int[] Order { get; set; } = [0, 1, 2, 3];

    /// <summary>Splitter positions as fractions (0–1): left/right split, and the top/bottom split of each column.</summary>
    public double SplitX { get; set; } = 0.5;
    public double SplitLeft { get; set; } = 0.5;
    public double SplitRight { get; set; } = 0.5;

    public void ResetLayout()
    {
        Order = [0, 1, 2, 3];
        SplitX = SplitLeft = SplitRight = 0.5;
    }

    public static AppSettings Load()
    {
        AppSettings s;
        try
        {
            s = File.Exists(AppPaths.SettingsFile)
                ? JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(AppPaths.SettingsFile)) ?? new()
                : new();
        }
        catch
        {
            s = new();
        }
        s.Normalize();
        return s;
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(AppPaths.Root);
            File.WriteAllText(AppPaths.SettingsFile,
                JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch
        {
            // Settings are a convenience; never crash over them.
        }
    }

    private void Normalize()
    {
        SlotCount = Math.Clamp(SlotCount, 1, MaxSlots);
        var zoom = new double[MaxSlots];
        for (int i = 0; i < MaxSlots; i++)
        {
            double z = Zoom is not null && i < Zoom.Length ? Zoom[i] : 0;
            zoom[i] = z is >= 0.25 and <= 5 ? z : 1.0;
        }
        Zoom = zoom;
        if (WindowBounds is { Length: not 4 }) WindowBounds = null;
        if (!PokeIdleMulti.Theme.Modes.Contains(Theme)) Theme = "System";
        if (Order is null || Order.Length != MaxSlots || Order.OrderBy(x => x).Where((x, i) => x != i).Any())
            Order = [0, 1, 2, 3];
        SplitX = FixRatio(SplitX);
        SplitLeft = FixRatio(SplitLeft);
        SplitRight = FixRatio(SplitRight);
    }

    private static double FixRatio(double r) => r is >= 0.1 and <= 0.9 ? r : 0.5;
}
