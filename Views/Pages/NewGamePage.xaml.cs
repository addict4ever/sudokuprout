using SudokuPouet.Core.Game;
using SudokuPouet.Core.Models;
using SudokuPouet.Core.Modes;
using SudokuPouet.Services;
using SudokuPouet.Views.Controls;

namespace SudokuPouet.Views.Pages;

/// <summary>Choix du mode (cartes) et de la difficulté (pastilles), avec la description des règles.</summary>
public partial class NewGamePage : ContentPage
{
    private readonly ISettingsService _settings = ServiceHelper.Get<ISettingsService>();
    private readonly IThemeService _theme = ServiceHelper.Get<IThemeService>();
    private readonly Dictionary<GameModeId, Border> _modeCards = new();
    private readonly Dictionary<Difficulty, (Border Box, Label Pips, Label Name)> _diffChips = new();
    private IGameMode _mode;
    private Difficulty _difficulty;
    private bool _starting;

    public NewGamePage()
    {
        InitializeComponent();
        _mode = GameModeCatalog.Find(_settings.LastMode);
        if (_mode.IsDaily) _mode = GameModeCatalog.Get(GameModeId.Classique);
        _difficulty = DifficultyExtensions.Parse(_settings.LastDifficulty);

        BuildModeCards();
        BuildDifficultyChips();
        Refresh();
        _theme.ThemeChanged += Refresh;
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _theme.ThemeChanged -= Refresh;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _theme.ThemeChanged -= Refresh;
        _theme.ThemeChanged += Refresh;
    }

    private void BuildModeCards()
    {
        var modes = GameModeCatalog.All.Where(m => !m.IsDaily).ToList();
        for (int i = 0; i < modes.Count; i++)
        {
            var mode = modes[i];
            var iconBox = new Border
            {
                WidthRequest = 40,
                HeightRequest = 40,
                StrokeThickness = 0,
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 12 },
                BackgroundColor = Ui.Hex(mode.AccentHex).WithAlpha(0.18f),
                Content = new Label { Text = mode.Icon, FontSize = 20, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center }
            };
            var name = Ui.Text(mode.Name, 15, true);
            name.LineBreakMode = LineBreakMode.TailTruncation;
            var tagline = Ui.Text(mode.Tagline, 12, colorKey: "TextMutedColor");
            tagline.MaxLines = 2;

            var content = new VerticalStackLayout { Spacing = 6, Children = { iconBox, name, tagline } };
            var card = Ui.Card(content, 12, 18);
            card.MinimumHeightRequest = 118;
            Ui.OnTap(card, () => SelectMode(mode), $"Mode {mode.Name}");
            _modeCards[mode.Id] = card;

            if (i % 2 == 0) ModesGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            ModesGrid.Add(card, i % 2, i / 2);
        }
    }

    private void BuildDifficultyChips()
    {
        foreach (var d in DifficultyExtensions.All)
        {
            var pips = new Label { Text = d.Pips(), FontSize = 9, HorizontalTextAlignment = TextAlignment.Center, CharacterSpacing = 1 };
            var name = new Label { Text = d.DisplayName(), FontSize = 12, FontFamily = "OpenSansSemibold", HorizontalTextAlignment = TextAlignment.Center, LineBreakMode = LineBreakMode.NoWrap };
            var box = new Border
            {
                Padding = new Thickness(2, 10),
                StrokeThickness = 1,
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 14 },
                Content = new VerticalStackLayout { Spacing = 4, Children = { pips, name } }
            };
            var diff = d;
            Ui.OnTap(box, () => SelectDifficulty(diff), $"Difficulté {d}");
            _diffChips[d] = (box, pips, name);
            DifficultyGrid.Add(box, (int)d, 0);
        }
    }

    private void SelectMode(IGameMode mode)
    {
        _mode = mode;
        Refresh();
    }

    private void SelectDifficulty(Difficulty d)
    {
        if (!_mode.UsesDifficulty) return;
        _difficulty = d;
        Refresh();
    }

    private void Refresh()
    {
        var P = _theme.Current;

        foreach (var (id, card) in _modeCards)
        {
            bool selected = id == _mode.Id;
            card.Stroke = new SolidColorBrush(selected ? P.Primary : P.Border);
            card.StrokeThickness = selected ? 2.5 : 1;
            card.BackgroundColor = selected ? P.PrimarySoft : P.Surface;
        }

        foreach (var (d, chip) in _diffChips)
        {
            bool selected = d == _difficulty;
            chip.Box.BackgroundColor = selected ? P.Primary : P.Surface;
            chip.Box.Stroke = new SolidColorBrush(selected ? P.Primary : P.Border);
            chip.Pips.TextColor = selected ? P.OnPrimary : P.Accent;
            chip.Name.TextColor = selected ? P.OnPrimary : P.Text;
            chip.Box.Opacity = _mode.UsesDifficulty ? 1 : 0.35;
        }

        var effective = _mode.ResolveDifficulty(_difficulty);
        DifficultyTitle.Text = _mode.UsesDifficulty ? "DIFFICULTÉ" : $"DIFFICULTÉ IMPOSÉE : {effective.DisplayName().ToUpperInvariant()}";

        DetailIcon.Text = _mode.Icon;
        DetailIconBox.BackgroundColor = Ui.Hex(_mode.AccentHex).WithAlpha(0.18f);
        DetailName.Text = _mode.Name;
        DetailTagline.Text = _mode.Tagline;
        DetailText.Text = _mode.Description;

        DetailChips.Children.Clear();
        foreach (var chip in _mode.RuleChips(effective))
        {
            var c = Ui.Chip(chip);
            c.Margin = new Thickness(0, 0, 6, 6);
            DetailChips.Children.Add(c);
        }

        StartButton.Text = $"Jouer · {_mode.Icon} {_mode.Name}";
    }

    private async void OnStartClicked(object? sender, EventArgs e) => await StartAsync(_mode, _difficulty);

    private async void OnRandomClicked(object? sender, EventArgs e)
    {
        var rng = new Random();
        var modes = GameModeCatalog.All.Where(m => !m.IsDaily).ToList();
        _mode = modes[rng.Next(modes.Count)];
        _difficulty = DifficultyExtensions.All[rng.Next(DifficultyExtensions.All.Length)];
        Refresh();
        if (_modeCards.TryGetValue(_mode.Id, out var card))
        {
            try
            {
                await card.ScaleTo(1.06, 120, Easing.CubicOut);
                await card.ScaleTo(1.0, 160, Easing.BounceOut);
            }
            catch { /* animation : sans importance */ }
        }
    }

    private async Task StartAsync(IGameMode mode, Difficulty difficulty)
    {
        if (_starting) return;
        _starting = true;
        try
        {
            await ErrorHandler.RunAsync(this, async () =>
            {
                if (!await HomePage.ConfirmReplaceSaveAsync(this)) return;
                _settings.LastMode = mode.Id.ToString();
                _settings.LastDifficulty = difficulty.ToString();
                var page = new GamePage(new GameLaunchRequest { Mode = mode.Id, Difficulty = difficulty });
                await Navigation.PushAsync(page);
                Navigation.RemovePage(this); // retour du jeu → accueil directement
            }, "Impossible de démarrer la partie.", "NouvellePartie.Start");
        }
        finally
        {
            _starting = false;
        }
    }

    private async void OnBackClicked(object? sender, EventArgs e) => await Navigation.PopAsync();
}
