namespace SudokuPouet.Services;

/// <summary>Palette complète : couleurs de l'interface + couleurs dédiées à la grille.</summary>
public sealed class ThemePalette
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string Emoji { get; init; }
    public bool IsDark { get; init; }

    // Interface
    public required Color Background { get; init; }
    public required Color BackgroundAlt { get; init; }
    public required Color Surface { get; init; }
    public required Color SurfaceAlt { get; init; }
    public required Color Border { get; init; }
    public required Color Primary { get; init; }
    public required Color OnPrimary { get; init; }
    public required Color PrimarySoft { get; init; }
    public required Color Accent { get; init; }
    public required Color Text { get; init; }
    public required Color TextMuted { get; init; }
    public required Color Success { get; init; }
    public required Color Danger { get; init; }
    public required Color Warning { get; init; }

    // Grille
    public required Color BoardBackground { get; init; }
    public required Color CellGiven { get; init; }
    public required Color LineThin { get; init; }
    public required Color LineThick { get; init; }
    public required Color Peer { get; init; }
    public required Color SameDigit { get; init; }
    public required Color Selected { get; init; }
    public required Color ErrorBackground { get; init; }
    public required Color ErrorText { get; init; }
    public required Color GivenText { get; init; }
    public required Color UserText { get; init; }
    public required Color NoteText { get; init; }
    public required Color Fog { get; init; }

    public Color[] KidsDigits { get; init; } =
    {
        Color.FromArgb("#FF5C8A"), Color.FromArgb("#FF9F1C"), Color.FromArgb("#2EC4B6"),
        Color.FromArgb("#5E60CE"), Color.FromArgb("#43AA8B"), Color.FromArgb("#F15BB5"),
        Color.FromArgb("#00BBF9"), Color.FromArgb("#9B5DE5"), Color.FromArgb("#F9C80E")
    };
}

public interface IThemeService
{
    ThemePalette Current { get; }
    IReadOnlyList<ThemePalette> Themes { get; }
    void Apply(string themeId);
    void ApplyFromSettings();
    event Action? ThemeChanged;
}

/// <summary>
/// Thèmes appliqués EN DIRECT : chaque couleur est publiée dans les ressources de l'application
/// et l'interface l'utilise via DynamicResource (l'ancienne version modifiait une ressource statique, sans effet).
/// </summary>
public sealed class ThemeService : IThemeService
{
    private readonly ISettingsService _settings;
    private string _requestedId = "auto";

    public ThemePalette Current { get; private set; }
    public IReadOnlyList<ThemePalette> Themes { get; }
    public event Action? ThemeChanged;

    public ThemeService(ISettingsService settings)
    {
        _settings = settings;
        Themes = BuildThemes();
        Current = Themes[0];
    }

    public void ApplyFromSettings() => Apply(_settings.ThemeId);

    public void Apply(string themeId)
    {
        _requestedId = string.IsNullOrWhiteSpace(themeId) ? "auto" : themeId;
        var palette = Resolve(_requestedId);
        Current = palette;

        var app = Application.Current;
        if (app == null) return;

        void Publish()
        {
            var r = app.Resources;
            r["BgColor"] = palette.Background;
            r["BgAltColor"] = palette.BackgroundAlt;
            r["SurfaceColor"] = palette.Surface;
            r["SurfaceAltColor"] = palette.SurfaceAlt;
            r["BorderColor"] = palette.Border;
            r["PrimaryColor"] = palette.Primary;
            r["OnPrimaryColor"] = palette.OnPrimary;
            r["PrimarySoftColor"] = palette.PrimarySoft;
            r["AccentColor"] = palette.Accent;
            r["TextColor"] = palette.Text;
            r["TextMutedColor"] = palette.TextMuted;
            r["SuccessColor"] = palette.Success;
            r["DangerColor"] = palette.Danger;
            r["WarningColor"] = palette.Warning;
            r["BgBrush"] = new LinearGradientBrush(
                new GradientStopCollection
                {
                    new GradientStop(palette.Background, 0f),
                    new GradientStop(palette.BackgroundAlt, 1f)
                },
                new Point(0, 0), new Point(0, 1));

            app.UserAppTheme = palette.IsDark ? AppTheme.Dark : AppTheme.Light;
            ThemeChanged?.Invoke();
        }

        if (MainThread.IsMainThread) Publish();
        else MainThread.BeginInvokeOnMainThread(Publish);
    }

    private ThemePalette Resolve(string id)
    {
        switch (id)
        {
            case "auto":
                var system = Application.Current?.PlatformAppTheme ?? AppTheme.Light;
                return Get(system == AppTheme.Dark ? "sombre" : "clair");
            case "auto_heure":
                int hour = DateTime.Now.Hour;
                return Get(hour >= 19 || hour < 7 ? "sombre" : "clair");
            default:
                return Get(id);
        }
    }

    private ThemePalette Get(string id) => Themes.FirstOrDefault(t => t.Id == id) ?? Themes[0];

    private static Color C(string hex) => Color.FromArgb(hex);

    private static IReadOnlyList<ThemePalette> BuildThemes() => new List<ThemePalette>
    {
        new()
        {
            Id = "clair", Name = "Papier", Emoji = "☀️",
            Background = C("#F6F3EE"), BackgroundAlt = C("#ECE6DC"), Surface = C("#FFFFFF"), SurfaceAlt = C("#F1EEE8"),
            Border = C("#E2DDD3"), Primary = C("#2F6FED"), OnPrimary = C("#FFFFFF"), PrimarySoft = C("#E3ECFE"),
            Accent = C("#F2A541"), Text = C("#1B2A41"), TextMuted = C("#6B7A90"),
            Success = C("#2FA66A"), Danger = C("#D64545"), Warning = C("#E8933A"),
            BoardBackground = C("#FFFFFF"), CellGiven = C("#F4F1EB"), LineThin = C("#D9DCE3"), LineThick = C("#1B2A41"),
            Peer = C("#EEF3FC"), SameDigit = C("#D6E4FF"), Selected = C("#BBD3FF"),
            ErrorBackground = C("#FDE3E1"), ErrorText = C("#D64545"), GivenText = C("#1B2A41"),
            UserText = C("#2F6FED"), NoteText = C("#7A8699"), Fog = C("#D8DCE4")
        },
        new()
        {
            Id = "sombre", Name = "Nuit", Emoji = "🌙", IsDark = true,
            Background = C("#0F1420"), BackgroundAlt = C("#151C2C"), Surface = C("#1A2235"), SurfaceAlt = C("#222B40"),
            Border = C("#2B3550"), Primary = C("#6EA8FF"), OnPrimary = C("#0B1220"), PrimarySoft = C("#1F3358"),
            Accent = C("#FFB86B"), Text = C("#E6ECF7"), TextMuted = C("#8E9AB3"),
            Success = C("#4CD38A"), Danger = C("#FF6B7A"), Warning = C("#FFB86B"),
            BoardBackground = C("#182033"), CellGiven = C("#1F2840"), LineThin = C("#2C3753"), LineThick = C("#8FA3C7"),
            Peer = C("#1F2D4A"), SameDigit = C("#29426E"), Selected = C("#34588F"),
            ErrorBackground = C("#4A2230"), ErrorText = C("#FF7A85"), GivenText = C("#E6ECF7"),
            UserText = C("#7DB3FF"), NoteText = C("#8492AD"), Fog = C("#2A3247")
        },
        new()
        {
            Id = "sepia", Name = "Journal", Emoji = "📰",
            Background = C("#EFE6D2"), BackgroundAlt = C("#E5D8BD"), Surface = C("#F8F1E0"), SurfaceAlt = C("#EEE3CB"),
            Border = C("#D9C9A8"), Primary = C("#9C4A1A"), OnPrimary = C("#FFF8EC"), PrimarySoft = C("#F0D9C2"),
            Accent = C("#3F6E5A"), Text = C("#3A2E22"), TextMuted = C("#7D6A55"),
            Success = C("#3F7D4F"), Danger = C("#B23A2B"), Warning = C("#C27A1A"),
            BoardBackground = C("#FBF5E6"), CellGiven = C("#F1E6CC"), LineThin = C("#D8C8A6"), LineThick = C("#4A3B2A"),
            Peer = C("#F4EAD3"), SameDigit = C("#EBD5AE"), Selected = C("#E2C391"),
            ErrorBackground = C("#F3D2C8"), ErrorText = C("#B23A2B"), GivenText = C("#2E241A"),
            UserText = C("#9C4A1A"), NoteText = C("#8A7760"), Fog = C("#DCCDAE")
        },
        new()
        {
            Id = "foret", Name = "Forêt", Emoji = "🌲",
            Background = C("#EAF2EC"), BackgroundAlt = C("#DCE9E0"), Surface = C("#FFFFFF"), SurfaceAlt = C("#EEF5F0"),
            Border = C("#CFE0D5"), Primary = C("#2E7D5B"), OnPrimary = C("#FFFFFF"), PrimarySoft = C("#D5EDE1"),
            Accent = C("#E9A23B"), Text = C("#173627"), TextMuted = C("#5E7A6B"),
            Success = C("#2E9D62"), Danger = C("#C8473F"), Warning = C("#D98A1F"),
            BoardBackground = C("#FFFFFF"), CellGiven = C("#EFF5F1"), LineThin = C("#D3E2D9"), LineThick = C("#1F4D3A"),
            Peer = C("#EDF6F0"), SameDigit = C("#CDEBDB"), Selected = C("#A9DCC2"),
            ErrorBackground = C("#F8DEDB"), ErrorText = C("#C8473F"), GivenText = C("#173627"),
            UserText = C("#2E7D5B"), NoteText = C("#6E8A7B"), Fog = C("#D3DED7")
        },
        new()
        {
            Id = "kawaii", Name = "Kawaii", Emoji = "🌸",
            Background = C("#FFF0F6"), BackgroundAlt = C("#FFE1EE"), Surface = C("#FFFFFF"), SurfaceAlt = C("#FFF5FA"),
            Border = C("#FFD0E4"), Primary = C("#FF5FA2"), OnPrimary = C("#FFFFFF"), PrimarySoft = C("#FFE0EE"),
            Accent = C("#7CC8FF"), Text = C("#5B2245"), TextMuted = C("#A2668B"),
            Success = C("#3CC79A"), Danger = C("#F0506E"), Warning = C("#FFA94D"),
            BoardBackground = C("#FFFFFF"), CellGiven = C("#FFF3F9"), LineThin = C("#FFD6E8"), LineThick = C("#C2558A"),
            Peer = C("#FFF0F7"), SameDigit = C("#FFDCEC"), Selected = C("#FFC2DC"),
            ErrorBackground = C("#FFE0E4"), ErrorText = C("#F0506E"), GivenText = C("#7A2E58"),
            UserText = C("#FF4F93"), NoteText = C("#C08AAA"), Fog = C("#F6DCE8")
        },
        new()
        {
            Id = "cyber", Name = "Cyber", Emoji = "🕹️", IsDark = true,
            Background = C("#07080F"), BackgroundAlt = C("#0E0B1E"), Surface = C("#11132A"), SurfaceAlt = C("#181B38"),
            Border = C("#272B57"), Primary = C("#00E5FF"), OnPrimary = C("#04131A"), PrimarySoft = C("#06323D"),
            Accent = C("#FF2E97"), Text = C("#E0FBFF"), TextMuted = C("#7F8BB8"),
            Success = C("#39FF9F"), Danger = C("#FF3B6B"), Warning = C("#FFD23F"),
            BoardBackground = C("#0D1024"), CellGiven = C("#141836"), LineThin = C("#1E2547"), LineThick = C("#00E5FF"),
            Peer = C("#121A3A"), SameDigit = C("#1A2E55"), Selected = C("#003F4D"),
            ErrorBackground = C("#3D0F26"), ErrorText = C("#FF3B6B"), GivenText = C("#E0FBFF"),
            UserText = C("#FF5CB0"), NoteText = C("#6F7CB0"), Fog = C("#1A1E3C")
        }
    };
}
