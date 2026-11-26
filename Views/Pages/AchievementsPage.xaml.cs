using SudokuPouet.Services;
using SudokuPouet.Views.Controls;

namespace SudokuPouet.Views.Pages;

/// <summary>Galerie des succès : débloqués en couleur, verrouillés en grisé.</summary>
public partial class AchievementsPage : ContentPage
{
    private readonly IAchievementService _achievements = ServiceHelper.Get<IAchievementService>();
    private readonly IThemeService _theme = ServiceHelper.Get<IThemeService>();

    public AchievementsPage()
    {
        InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await ErrorHandler.RunAsync(this, LoadAsync, "Les succès n'ont pas pu être chargés.", "Succes.Load");
    }

    private async Task LoadAsync()
    {
        var unlocked = await _achievements.GetUnlockedAsync();
        var all = _achievements.All;
        var P = _theme.Current;

        Root.Children.Clear();
        Root.Children.Add(Ui.Header(this, "Succès", $"{unlocked.Count} / {all.Count} débloqués"));

        var progress = new ProgressBar { Progress = all.Count == 0 ? 0 : unlocked.Count / (double)all.Count, ProgressColor = P.Accent, HeightRequest = 8 };
        Root.Children.Add(progress);

        var grid = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star) },
            ColumnSpacing = 10,
            RowSpacing = 10,
            Margin = new Thickness(0, 8, 0, 0)
        };

        var ordered = all.OrderByDescending(a => unlocked.ContainsKey(a.Key)).ToList();
        for (int i = 0; i < ordered.Count; i++)
        {
            var a = ordered[i];
            bool isUnlocked = unlocked.TryGetValue(a.Key, out var date);

            var iconBox = new Border
            {
                WidthRequest = 48,
                HeightRequest = 48,
                StrokeThickness = 0,
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 24 },
                BackgroundColor = isUnlocked ? P.Accent.WithAlpha(0.22f) : P.SurfaceAlt,
                Content = new Label
                {
                    Text = isUnlocked ? a.Icon : "🔒",
                    FontSize = 22,
                    HorizontalOptions = LayoutOptions.Center,
                    VerticalOptions = LayoutOptions.Center
                }
            };
            var stack = new VerticalStackLayout
            {
                Spacing = 4,
                Children =
                {
                    iconBox,
                    Ui.Text(a.Title, 15, true),
                    Ui.Text(a.Description, 12, colorKey: "TextMutedColor"),
                }
            };
            if (isUnlocked) stack.Children.Add(Ui.Text($"✓ {date:dd/MM/yyyy}", 11, true, "SuccessColor"));

            var card = Ui.Card(stack, 14, 18);
            card.Opacity = isUnlocked ? 1 : 0.6;
            if (isUnlocked) card.Stroke = new SolidColorBrush(P.Accent.WithAlpha(0.6f));

            if (i % 2 == 0) grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            grid.Add(card, i % 2, i / 2);
        }
        Root.Children.Add(grid);
    }
}
