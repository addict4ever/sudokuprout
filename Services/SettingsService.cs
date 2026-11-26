namespace SudokuPouet.Services;

public interface ISettingsService
{
    string ThemeId { get; set; }
    bool ShowErrors { get; set; }
    bool HighlightPeers { get; set; }
    bool HighlightSameDigit { get; set; }
    bool AutoRemoveNotes { get; set; }
    bool AutoAdvance { get; set; }
    bool Haptics { get; set; }
    bool ShowTimer { get; set; }
    bool HideCompletedDigits { get; set; }
    bool KeepScreenOn { get; set; }
    string LastMode { get; set; }
    string LastDifficulty { get; set; }
    bool TutorialSeen { get; set; }

    event Action<string>? Changed;
    void ResetToDefaults();
}

/// <summary>Réglages persistants (Preferences), avec notification de changement.</summary>
public sealed class SettingsService : ISettingsService
{
    private readonly IPreferences _prefs = Preferences.Default;

    public event Action<string>? Changed;

    public string ThemeId { get => Get(nameof(ThemeId), "auto"); set => Set(nameof(ThemeId), value); }
    public bool ShowErrors { get => Get(nameof(ShowErrors), true); set => Set(nameof(ShowErrors), value); }
    public bool HighlightPeers { get => Get(nameof(HighlightPeers), true); set => Set(nameof(HighlightPeers), value); }
    public bool HighlightSameDigit { get => Get(nameof(HighlightSameDigit), true); set => Set(nameof(HighlightSameDigit), value); }
    public bool AutoRemoveNotes { get => Get(nameof(AutoRemoveNotes), true); set => Set(nameof(AutoRemoveNotes), value); }
    public bool AutoAdvance { get => Get(nameof(AutoAdvance), false); set => Set(nameof(AutoAdvance), value); }
    public bool Haptics { get => Get(nameof(Haptics), true); set => Set(nameof(Haptics), value); }
    public bool ShowTimer { get => Get(nameof(ShowTimer), true); set => Set(nameof(ShowTimer), value); }
    public bool HideCompletedDigits { get => Get(nameof(HideCompletedDigits), true); set => Set(nameof(HideCompletedDigits), value); }
    public bool KeepScreenOn { get => Get(nameof(KeepScreenOn), true); set => Set(nameof(KeepScreenOn), value); }
    public string LastMode { get => Get(nameof(LastMode), "Classique"); set => Set(nameof(LastMode), value); }
    public string LastDifficulty { get => Get(nameof(LastDifficulty), "Moyen"); set => Set(nameof(LastDifficulty), value); }
    public bool TutorialSeen { get => Get(nameof(TutorialSeen), false); set => Set(nameof(TutorialSeen), value); }

    public void ResetToDefaults()
    {
        foreach (var key in new[]
                 {
                     nameof(ThemeId), nameof(ShowErrors), nameof(HighlightPeers), nameof(HighlightSameDigit),
                     nameof(AutoRemoveNotes), nameof(AutoAdvance), nameof(Haptics), nameof(ShowTimer),
                     nameof(HideCompletedDigits), nameof(KeepScreenOn)
                 })
            _prefs.Remove("settings." + key);
        Changed?.Invoke("*");
    }

    private T Get<T>(string key, T fallback)
    {
        try { return _prefs.Get("settings." + key, fallback); }
        catch (Exception ex)
        {
            AppLog.Error(ex, $"Lecture du réglage {key}");
            return fallback;
        }
    }

    private void Set<T>(string key, T value)
    {
        try
        {
            _prefs.Set("settings." + key, value);
            Changed?.Invoke(key);
        }
        catch (Exception ex)
        {
            AppLog.Error(ex, $"Écriture du réglage {key}");
        }
    }
}
