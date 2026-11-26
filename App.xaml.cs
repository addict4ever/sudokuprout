using SudokuPouet.Services;

namespace SudokuPouet;

public partial class App : Application
{
    private readonly IThemeService _theme;
    private readonly ISettingsService _settings;

    public App(IThemeService theme, ISettingsService settings)
    {
        InitializeComponent();
        _theme = theme;
        _settings = settings;

        _theme.ApplyFromSettings();

        // Thème « auto » : suit le mode clair/sombre du téléphone en direct
        RequestedThemeChanged += (_, _) =>
        {
            if (_settings.ThemeId == "auto") _theme.ApplyFromSettings();
        };
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        var window = new Window(new AppShell()) { Title = "Sudoku Pouet" };

        window.Stopped += (_, _) => AppEvents.RaiseSleeping();
        window.Resumed += (_, _) =>
        {
            if (_settings.ThemeId == "auto_heure") _theme.ApplyFromSettings();
            AppEvents.RaiseResumed();
        };
        return window;
    }
}
