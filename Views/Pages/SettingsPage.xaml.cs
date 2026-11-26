using SudokuPouet.Services;
using SudokuPouet.Views.Controls;

namespace SudokuPouet.Views.Pages;

/// <summary>Réglages : thèmes en aperçu, options de jeu, gestion des données et du journal.</summary>
public partial class SettingsPage : ContentPage
{
    private readonly ISettingsService _settings = ServiceHelper.Get<ISettingsService>();
    private readonly IThemeService _theme = ServiceHelper.Get<IThemeService>();
    private readonly IStatsService _stats = ServiceHelper.Get<IStatsService>();
    private readonly IAchievementService _achievements = ServiceHelper.Get<IAchievementService>();
    private readonly IGameRepository _repo = ServiceHelper.Get<IGameRepository>();
    private readonly FlexLayout _themes = new() { Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap, JustifyContent = Microsoft.Maui.Layouts.FlexJustify.Start };

    public SettingsPage()
    {
        InitializeComponent();
        Build();
    }

    private void Build()
    {
        Root.Children.Clear();
        Root.Children.Add(Ui.Header(this, "Réglages"));

        // ---- Thèmes
        Root.Children.Add(Ui.Overline("Thème"));
        Root.Children.Add(_themes);
        BuildThemeSwatches();

        // ---- Jeu
        Root.Children.Add(Ui.Overline("Aides de jeu"));
        var game = new VerticalStackLayout { Spacing = 2 };
        game.Children.Add(Ui.SwitchRow("Afficher les erreurs", "Colore en rouge un chiffre faux (certains modes l'imposent).", _settings.ShowErrors, v => _settings.ShowErrors = v));
        game.Children.Add(Ui.SwitchRow("Surligner ligne, colonne et bloc", "Autour de la case sélectionnée.", _settings.HighlightPeers, v => _settings.HighlightPeers = v));
        game.Children.Add(Ui.SwitchRow("Surligner les chiffres identiques", "Repère d'un coup d'œil tous les 7, tous les 3…", _settings.HighlightSameDigit, v => _settings.HighlightSameDigit = v));
        game.Children.Add(Ui.SwitchRow("Nettoyer les notes automatiquement", "Placer un chiffre l'efface des notes voisines.", _settings.AutoRemoveNotes, v => _settings.AutoRemoveNotes = v));
        game.Children.Add(Ui.SwitchRow("Avancer à la case vide suivante", "Après une bonne réponse.", _settings.AutoAdvance, v => _settings.AutoAdvance = v));
        game.Children.Add(Ui.SwitchRow("Griser les chiffres terminés", "Sur le pavé numérique.", _settings.HideCompletedDigits, v => _settings.HideCompletedDigits = v));
        game.Children.Add(Ui.SwitchRow("Afficher le chronomètre", "Le temps reste compté pour les stats.", _settings.ShowTimer, v => _settings.ShowTimer = v));
        Root.Children.Add(Ui.Card(game, 16));

        Root.Children.Add(Ui.Overline("Appareil"));
        var device = new VerticalStackLayout { Spacing = 2 };
        device.Children.Add(Ui.SwitchRow("Vibrations", "Petit retour haptique au toucher et sur les erreurs.", _settings.Haptics, v => _settings.Haptics = v));
        device.Children.Add(Ui.SwitchRow("Garder l'écran allumé", "Pendant une partie.", _settings.KeepScreenOn, v => _settings.KeepScreenOn = v));
        Root.Children.Add(Ui.Card(device, 16));

        // ---- Données
        Root.Children.Add(Ui.Overline("Données"));
        var data = new VerticalStackLayout { Spacing = 10 };
        data.Children.Add(ActionButton("📤  Partager le journal d'erreurs", ShareLogAsync));
        data.Children.Add(ActionButton("🔄  Rétablir les réglages par défaut", ResetSettingsAsync));
        data.Children.Add(ActionButton("🏆  Réinitialiser les succès", ResetAchievementsAsync));
        data.Children.Add(ActionButton("🗑  Tout effacer (stats, succès, sauvegarde)", ResetAllAsync, danger: true));
        Root.Children.Add(Ui.Card(data, 16));

        Root.Children.Add(Ui.Text($"Sudoku Pouet {AppInfo.Current.VersionString} · fait avec ❤", 12, colorKey: "TextMutedColor", align: TextAlignment.Center));
    }

    private void BuildThemeSwatches()
    {
        _themes.Children.Clear();
        AddSwatch("auto", "🌗", "Auto", new[] { _theme.Themes[0], _theme.Themes[1] });
        AddSwatch("auto_heure", "🕖", "Jour/Nuit", new[] { _theme.Themes[0], _theme.Themes[1] });
        foreach (var t in _theme.Themes) AddSwatch(t.Id, t.Emoji, t.Name, new[] { t });
    }

    private void AddSwatch(string id, string emoji, string name, ThemePalette[] palettes)
    {
        bool selected = _settings.ThemeId == id;
        var P = _theme.Current;

        var preview = new Grid { HeightRequest = 34, ColumnSpacing = 3 };
        var colors = palettes.Length == 1
            ? new[] { palettes[0].Background, palettes[0].Primary, palettes[0].Accent }
            : new[] { palettes[0].Background, palettes[1].Background, palettes[1].Primary };
        for (int i = 0; i < colors.Length; i++)
        {
            preview.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            preview.Add(new BoxView { Color = colors[i], CornerRadius = 8 }, i, 0);
        }

        var stack = new VerticalStackLayout
        {
            Spacing = 6,
            Children = { preview, Ui.Text($"{emoji} {name}", 13, true, align: TextAlignment.Center) }
        };
        var card = Ui.Card(stack, 10, 16);
        card.WidthRequest = 104;
        card.Margin = new Thickness(0, 0, 8, 8);
        if (selected)
        {
            card.Stroke = new SolidColorBrush(P.Primary);
            card.StrokeThickness = 2.5;
        }
        Ui.OnTap(card, () =>
        {
            _settings.ThemeId = id;
            _theme.Apply(id);
            BuildThemeSwatches();
        }, $"Thème {id}");
        _themes.Children.Add(card);
    }

    private Button ActionButton(string text, Func<Task> action, bool danger = false)
    {
        var button = new Button { Text = text, HorizontalOptions = LayoutOptions.Fill };
        if (Ui.FindStyle(danger ? "DangerButton" : "GhostButton") is Style st) button.Style = st;
        button.Clicked += async (_, _) => await ErrorHandler.RunAsync(this, action, "L'opération a échoué.", $"Réglages: {text}");
        return button;
    }

    private async Task ShareLogAsync()
    {
        if (!File.Exists(AppLog.FilePath))
        {
            await DisplayAlert("Journal vide", "Aucune erreur n'a été enregistrée. Tout va bien ! 🎉", "OK");
            return;
        }
        await Share.Default.RequestAsync(new ShareFileRequest
        {
            Title = "Journal Sudoku Pouet",
            File = new ShareFile(AppLog.FilePath)
        });
    }

    private async Task ResetSettingsAsync()
    {
        if (!await DisplayAlert("Rétablir ?", "Tous les réglages reprendront leur valeur par défaut.", "Rétablir", "Annuler")) return;
        _settings.ResetToDefaults();
        _theme.ApplyFromSettings();
        Build();
    }

    private async Task ResetAchievementsAsync()
    {
        if (!await DisplayAlert("Réinitialiser les succès ?", "Tous les badges seront verrouillés à nouveau.", "Réinitialiser", "Annuler")) return;
        await _achievements.ResetAsync();
        await DisplayAlert("C'est fait ✔", "Les succès ont été réinitialisés.", "OK");
    }

    private async Task ResetAllAsync()
    {
        if (!await DisplayAlert("Tout effacer ?", "Statistiques, succès et partie en cours seront supprimés définitivement.", "Tout effacer", "Annuler")) return;
        await _stats.ClearAsync();
        await _achievements.ResetAsync();
        await _repo.DeleteAsync();
        AppLog.Clear();
        await DisplayAlert("C'est fait ✔", "Toutes les données ont été effacées.", "OK");
    }
}
