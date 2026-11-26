using SudokuPouet.Core.Game;
using SudokuPouet.Core.Models;
using SudokuPouet.Core.Modes;
using SudokuPouet.Services;
using SudokuPouet.Views.Controls;

namespace SudokuPouet.Views.Pages;

/// <summary>Tableau de bord : chiffres clés, records par difficulté, répartition par mode, historique filtrable.</summary>
public partial class StatsPage : ContentPage
{
    private readonly IStatsService _stats = ServiceHelper.Get<IStatsService>();
    private readonly IThemeService _theme = ServiceHelper.Get<IThemeService>();
    private readonly Picker _filter = new() { Title = "Filtrer par mode" };
    private readonly VerticalStackLayout _body = new() { Spacing = 12 };
    private bool _loading;

    public StatsPage()
    {
        InitializeComponent();
        Root.Children.Add(Ui.Header(this, "Statistiques", "Tes progrès en un coup d'œil"));

        _filter.Items.Add("Tous les modes");
        foreach (var m in GameModeCatalog.All) _filter.Items.Add($"{m.Icon} {m.Name}");
        _filter.SelectedIndex = 0;
        _filter.SelectedIndexChanged += async (_, _) => await LoadAsync();
        Root.Children.Add(Ui.Card(_filter, 6, 16));
        Root.Children.Add(_body);

        var clear = new Button { Text = "🗑  Effacer toutes les statistiques", Margin = new Thickness(0, 12, 0, 0) };
        if (Ui.FindStyle("DangerButton") is Style st) clear.Style = st;
        clear.Clicked += async (_, _) => await ClearAsync();
        Root.Children.Add(clear);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadAsync();
    }

    private string? SelectedModeId =>
        _filter.SelectedIndex <= 0 ? null : GameModeCatalog.All[_filter.SelectedIndex - 1].Id.ToString();

    private async Task LoadAsync()
    {
        if (_loading) return;
        _loading = true;
        try
        {
            await ErrorHandler.RunAsync(this, async () =>
            {
                var summary = await _stats.GetSummaryAsync(SelectedModeId);
                var history = await _stats.GetHistoryAsync(SelectedModeId, 50);
                Render(summary, history);
            }, "Les statistiques n'ont pas pu être chargées.", "Stats.Load");
        }
        finally
        {
            _loading = false;
        }
    }

    private void Render(StatsSummary s, List<GameRecordEntity> history)
    {
        _body.Children.Clear();

        if (s.Played == 0)
        {
            _body.Children.Add(Ui.Card(new VerticalStackLayout
            {
                Spacing = 8,
                Children =
                {
                    Ui.Text("📭", 40, align: TextAlignment.Center),
                    Ui.Text("Aucune partie enregistrée", 17, true, align: TextAlignment.Center),
                    Ui.Text("Termine une grille pour voir tes statistiques ici.", 14, colorKey: "TextMutedColor", align: TextAlignment.Center)
                }
            }, 24));
            return;
        }

        // ---- chiffres clés
        var tiles = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star) },
            ColumnSpacing = 10,
            RowSpacing = 10
        };
        var items = new (string Icon, string Value, string Caption)[]
        {
            ("🎮", s.Played.ToString(), "Parties jouées"),
            ("🏆", s.Won.ToString(), $"Victoires · {s.WinRate:0} %"),
            ("🔥", $"{s.CurrentDailyStreak} j", $"Série du jour (record {s.BestDailyStreak})"),
            ("⚡", s.CurrentWinStreak.ToString(), "Victoires d'affilée"),
            ("⭐", s.BestScore.ToString("N0"), "Meilleur score"),
            ("💎", s.PerfectWins.ToString(), "Parties parfaites"),
            ("⏱️", FormatLong(s.TotalSeconds), "Temps de jeu total"),
            ("★", s.TotalStars.ToString(), "Étoiles gagnées"),
        };
        for (int i = 0; i < items.Length; i++)
        {
            if (i % 2 == 0) tiles.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            tiles.Add(Ui.StatTile(items[i].Value, items[i].Caption, items[i].Icon), i % 2, i / 2);
        }
        _body.Children.Add(tiles);

        // ---- records par difficulté
        _body.Children.Add(Ui.Overline("Meilleurs temps (9×9)"));
        var records = new VerticalStackLayout { Spacing = 10 };
        foreach (var d in DifficultyExtensions.All)
        {
            var row = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) } };
            var name = Ui.Text($"{d.DisplayName()}  ", 15, true);
            var pips = new Label { Text = d.Pips(), FontSize = 10, TextColor = _theme.Current.Accent, VerticalOptions = LayoutOptions.Center };
            row.Add(new HorizontalStackLayout { Spacing = 4, Children = { name, pips } }, 0, 0);
            row.Add(Ui.Text(s.BestTimes.TryGetValue(d, out var t) ? Ui.FormatTime(t) : "—", 15, true, "PrimaryColor"), 1, 0);
            records.Children.Add(row);
        }
        if (s.AverageWinSeconds is int avg)
            records.Children.Add(Ui.Text($"Temps moyen d'une victoire : {Ui.FormatTime(avg)}", 13, colorKey: "TextMutedColor"));
        _body.Children.Add(Ui.Card(records));

        // ---- répartition par mode
        if (SelectedModeId == null)
        {
            _body.Children.Add(Ui.Overline("Par mode"));
            var bars = new VerticalStackLayout { Spacing = 10 };
            int max = Math.Max(1, s.PerMode.Max(m => m.Played));
            foreach (var m in s.PerMode.Where(m => m.Played > 0).OrderByDescending(m => m.Played))
            {
                var mode = GameModeCatalog.Find(m.ModeId);
                bars.Children.Add(Bar($"{mode.Icon} {mode.Name}", m.Played, m.Won, max, Ui.Hex(mode.AccentHex)));
            }
            _body.Children.Add(Ui.Card(bars));
        }

        // ---- historique
        _body.Children.Add(Ui.Overline("Historique récent"));
        var list = new VerticalStackLayout { Spacing = 0 };
        for (int i = 0; i < history.Count; i++)
        {
            list.Children.Add(HistoryRow(history[i]));
            if (i < history.Count - 1)
                list.Children.Add(new BoxView { HeightRequest = 1, Color = _theme.Current.Border, Margin = new Thickness(0, 4) });
        }
        _body.Children.Add(Ui.Card(list, 14));
    }

    private View Bar(string label, int played, int won, int max, Color color)
    {
        var P = _theme.Current;
        var track = new Grid { HeightRequest = 10 };
        track.Add(new BoxView { Color = P.SurfaceAlt, CornerRadius = 5 });
        var playedBar = new BoxView { Color = color.WithAlpha(0.35f), CornerRadius = 5, HorizontalOptions = LayoutOptions.Start };
        var wonBar = new BoxView { Color = color, CornerRadius = 5, HorizontalOptions = LayoutOptions.Start };
        track.Add(playedBar);
        track.Add(wonBar);
        track.SizeChanged += (_, _) =>
        {
            if (track.Width <= 0) return;
            playedBar.WidthRequest = track.Width * played / max;
            wonBar.WidthRequest = track.Width * won / max;
        };

        var header = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) } };
        header.Add(Ui.Text(label, 14, true), 0, 0);
        header.Add(Ui.Text($"{won} / {played}", 13, colorKey: "TextMutedColor"), 1, 0);
        return new VerticalStackLayout { Spacing = 6, Children = { header, track } };
    }

    private View HistoryRow(GameRecordEntity r)
    {
        var mode = GameModeCatalog.Find(r.ModeId);
        var status = r.Status switch
        {
            nameof(GameStatus.Won) => ("✅", "SuccessColor"),
            nameof(GameStatus.Lost) => ("❌", "DangerColor"),
            _ => ("🏳️", "TextMutedColor")
        };
        string diff = mode.UsesDifficulty || r.ModeId == nameof(GameModeId.Quotidien)
            ? DifficultyExtensions.Parse(r.Difficulty).DisplayName()
            : "";

        var grid = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto)
            },
            ColumnSpacing = 12,
            Padding = new Thickness(0, 6)
        };
        grid.Add(Ui.Text(mode.Icon, 22), 0, 0);
        var middle = new VerticalStackLayout { Spacing = 1 };
        middle.Children.Add(Ui.Text($"{mode.Name}  {(r.Stars > 0 ? ScoreCalculator.StarsText(r.Stars) : "")}", 14, true));
        middle.Children.Add(Ui.Text($"{diff}{(diff.Length > 0 ? " · " : "")}{Ui.FormatTime(r.TimeSeconds)} · {r.Errors} err. · {r.PlayedAt:dd/MM HH:mm}", 12, colorKey: "TextMutedColor"));
        grid.Add(middle, 1, 0);
        var right = new VerticalStackLayout { Spacing = 1, HorizontalOptions = LayoutOptions.End };
        right.Children.Add(Ui.Text(status.Item1, 16, align: TextAlignment.End));
        if (r.Score > 0) right.Children.Add(Ui.Text(r.Score.ToString("N0"), 12, true, "PrimaryColor", TextAlignment.End));
        grid.Add(right, 2, 0);
        return grid;
    }

    private static string FormatLong(long seconds)
    {
        var t = TimeSpan.FromSeconds(seconds);
        return t.TotalHours >= 1 ? $"{(int)t.TotalHours} h {t.Minutes:00}" : $"{t.Minutes} min";
    }

    private async Task ClearAsync()
    {
        bool ok = await DisplayAlert("Tout effacer ?", "Toutes les parties enregistrées seront supprimées définitivement. Les succès débloqués sont conservés.", "Effacer", "Annuler");
        if (!ok) return;
        await ErrorHandler.RunAsync(this, async () =>
        {
            await _stats.ClearAsync();
            await LoadAsync();
            await DisplayAlert("C'est fait ✔", "Les statistiques ont été effacées.", "OK");
        }, "Impossible d'effacer les statistiques.", "Stats.Clear");
    }
}
