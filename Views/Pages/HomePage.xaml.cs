using SudokuPouet.Core.Game;
using SudokuPouet.Core.Models;
using SudokuPouet.Core.Modes;
using SudokuPouet.Services;
using SudokuPouet.Views.Controls;

namespace SudokuPouet.Views.Pages;

public partial class HomePage : ContentPage
{
    private readonly IGameRepository _repo = ServiceHelper.Get<IGameRepository>();
    private readonly IStatsService _stats = ServiceHelper.Get<IStatsService>();
    private readonly ISettingsService _settings = ServiceHelper.Get<ISettingsService>();
    private readonly IThemeService _theme = ServiceHelper.Get<IThemeService>();
    private readonly LogoDrawable _logo = new();
    private bool _busy;
    private bool _welcomeShown;

    public HomePage()
    {
        InitializeComponent();
        LogoView.Drawable = _logo;
        _logo.Palette = _theme.Current;
        _theme.ThemeChanged += OnThemeChanged;

        Ui.OnTap(ContinueCard, OnContinueAsync, "Reprendre");
        Ui.OnTap(DailyCard, OnDailyAsync, "Défi du jour");
        BuildTiles();
    }

    private void OnThemeChanged()
    {
        _logo.Palette = _theme.Current;
        LogoView.Invalidate();
    }

    private void BuildTiles()
    {
        var tiles = new (string Icon, string Title, Func<Task> Action)[]
        {
            ("🎲", "Aléatoire", OnRandomAsync),
            ("📊", "Statistiques", () => Navigation.PushAsync(new StatsPage())),
            ("🏆", "Succès", () => Navigation.PushAsync(new AchievementsPage())),
            ("📘", "Tutoriel", () => Navigation.PushAsync(new TutorialPage())),
            ("📥", "Importer", () => Navigation.PushAsync(new ImportPage())),
            ("⚙️", "Réglages", () => Navigation.PushAsync(new SettingsPage())),
        };
        for (int i = 0; i < tiles.Length; i++)
        {
            var t = tiles[i];
            TilesGrid.Add(Ui.Tile(t.Icon, t.Title, () => GuardAsync(t.Action)), i % 3, i / 3);
        }
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await ErrorHandler.RunAsync(this, RefreshAsync, "Impossible de charger l'accueil.", "Accueil.Refresh");

        if (!_welcomeShown && !_settings.TutorialSeen)
        {
            _welcomeShown = true;
            _settings.TutorialSeen = true;
            bool open = await DisplayAlert("Bienvenue ! 👋",
                "Sudoku Pouet propose 12 modes de jeu. Veux-tu voir le tutoriel rapide ?", "Oui", "Plus tard");
            if (open) await Navigation.PushAsync(new TutorialPage());
        }
    }

    private async Task RefreshAsync()
    {
        int hour = DateTime.Now.Hour;
        GreetingLabel.Text = hour < 5 ? "Une petite grille nocturne ? 🌙"
            : hour < 12 ? "Bonjour ! Prêt à réfléchir ? ☀️"
            : hour < 18 ? "Bon après-midi ! 🧠"
            : "Bonsoir ! Une grille avant de dormir ? 🌆";

        // Partie en cours
        var info = await _repo.GetInfoAsync();
        if (info != null)
        {
            var mode = GameModeCatalog.Find(info.ModeId);
            ContinueTitle.Text = $"{mode.Icon} {mode.Name}";
            string diff = mode.UsesDifficulty ? DifficultyExtensions.Parse(info.Difficulty).DisplayName() + " · " : "";
            ContinueDetails.Text = $"{diff}{info.BoardSize}×{info.BoardSize} · {Ui.FormatTime(info.ElapsedSeconds)} · {info.Progress} %";
            ContinueProgress.Progress = Math.Clamp(info.Progress / 100.0, 0, 1);
            ContinueCard.IsVisible = true;
        }
        else
        {
            ContinueCard.IsVisible = false;
        }

        // Défi du jour
        var daily = DailyChallenge.Today();
        bool done = await _stats.HasCompletedDailyAsync(daily.Key);
        var summary = await _stats.GetSummaryAsync();
        DailyIcon.Text = done ? "✅" : "📅";
        DailyDetails.Text = done
            ? "Réussi aujourd'hui ! Reviens demain."
            : $"{daily.Date:dddd d MMMM} · {daily.Difficulty.DisplayName()}";
        StreakLabel.Text = $"🔥 {summary.CurrentDailyStreak}";

        FooterLabel.Text = summary.Played == 0
            ? "Aucune partie jouée pour l'instant. À toi de jouer !"
            : $"{summary.Won} victoire(s) · meilleur score {summary.BestScore:N0} · {summary.TotalStars} ★";
    }

    private async Task GuardAsync(Func<Task> action)
    {
        if (_busy) return;
        _busy = true;
        try { await action(); }
        finally { _busy = false; }
    }

    private async Task OnContinueAsync()
    {
        await GuardAsync(async () =>
        {
            var snapshot = await _repo.LoadAsync();
            if (snapshot == null)
            {
                await DisplayAlert("Sauvegarde introuvable", "La partie sauvegardée est illisible ou a déjà été terminée.", "OK");
                await RefreshAsync();
                return;
            }
            await Navigation.PushAsync(new GamePage(new GameLaunchRequest { Resume = snapshot }));
        });
    }

    private async void OnNewGameClicked(object? sender, EventArgs e) =>
        await GuardAsync(() => Navigation.PushAsync(new NewGamePage()));

    private async Task OnDailyAsync()
    {
        await GuardAsync(async () =>
        {
            var daily = DailyChallenge.Today();
            if (await _stats.HasCompletedDailyAsync(daily.Key))
            {
                bool again = await DisplayAlert("Défi déjà réussi ✅",
                    "Tu as déjà terminé la grille du jour. La rejouer pour le plaisir ? (ta série ne change pas)", "Rejouer", "Annuler");
                if (!again) return;
            }
            if (!await ConfirmReplaceSaveAsync()) return;
            await Navigation.PushAsync(new GamePage(new GameLaunchRequest { Mode = GameModeId.Quotidien }));
        });
    }

    private async Task OnRandomAsync()
    {
        var rng = new Random();
        var modes = GameModeCatalog.All.Where(m => !m.IsDaily).ToList();
        var mode = modes[rng.Next(modes.Count)];
        var difficulty = DifficultyExtensions.All[rng.Next(DifficultyExtensions.All.Length)];

        bool go = await DisplayAlert("🎲 Tirage au sort",
            $"Mode : {mode.Icon} {mode.Name}\nDifficulté : {difficulty.DisplayName()}\n\n{mode.Tagline}", "C'est parti !", "Annuler");
        if (!go || !await ConfirmReplaceSaveAsync()) return;
        await Navigation.PushAsync(new GamePage(new GameLaunchRequest { Mode = mode.Id, Difficulty = difficulty }));
    }

    /// <summary>Prévient avant d'écraser la partie en cours (un seul emplacement de sauvegarde).</summary>
    public static async Task<bool> ConfirmReplaceSaveAsync(Page page)
    {
        var info = await ServiceHelper.Get<IGameRepository>().GetInfoAsync();
        if (info == null) return true;
        var mode = GameModeCatalog.Find(info.ModeId);
        return await page.DisplayAlert("Partie en cours",
            $"Ta partie {mode.Name} ({info.Progress} %) sera remplacée. Continuer ?", "Oui, nouvelle partie", "Annuler");
    }

    private Task<bool> ConfirmReplaceSaveAsync() => ConfirmReplaceSaveAsync(this);
}
