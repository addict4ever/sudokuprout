using SudokuPouet.Core.Engine;
using SudokuPouet.Core.Game;
using SudokuPouet.Core.Models;
using SudokuPouet.Core.Modes;
using SudokuPouet.Services;
using SudokuPouet.Views.Controls;

namespace SudokuPouet.Views.Pages;

/// <summary>Tutoriel illustré avec une vraie grille interactive, et la fiche de chaque mode (générée depuis le catalogue).</summary>
public partial class TutorialPage : ContentPage
{
    private const string DemoPuzzle =
        "53..7....6..195....98....6.8...6...34..8.3..17...2...6.6....28....419..5....8..79";

    private readonly IThemeService _theme = ServiceHelper.Get<IThemeService>();

    public TutorialPage()
    {
        InitializeComponent();
        Root.Children.Add(Ui.Header(this, "Tutoriel", "Les règles en 1 minute"));

        Root.Children.Add(Section("🎯 Le but",
            "Remplis chaque case pour que chaque ligne, chaque colonne et chaque bloc (les carrés aux bords épais) " +
            "contienne tous les chiffres une seule fois. Les chiffres en gras sont donnés au départ."));

        Root.Children.Add(BuildDemo());

        Root.Children.Add(Section("👆 Jouer",
            "1. Touche une case : sa ligne, sa colonne et son bloc s'éclairent.\n" +
            "2. Touche un chiffre du pavé pour le placer. Retouche-le pour l'effacer.\n" +
            "3. Les petits nombres sur le pavé indiquent combien il en reste à placer.\n" +
            "4. Tu peux glisser le doigt sur la grille pour changer de case rapidement."));

        Root.Children.Add(Section("🧰 Les outils",
            "↶ Annuler / ↷ Rétablir : reviens sur tes coups, sans limite.\n" +
            "⌫ Effacer : vide la case sélectionnée.\n" +
            "✏️ Notes : écris des candidats en petit. Ils s'effacent seuls quand tu places le chiffre ailleurs.\n" +
            "💡 Indice : explique la prochaine déduction (singleton nu, singleton caché…) et la joue pour toi.\n" +
            "⋯ Plus : notes automatiques, vérification, partage, thème, abandon."));

        Root.Children.Add(Section("🧠 Deux techniques à connaître",
            "Singleton nu : une case où un seul chiffre est possible.\n" +
            "Singleton caché : dans une ligne, une colonne ou un bloc, un chiffre ne peut aller qu'à un seul endroit.\n" +
            "Toutes les grilles Débutant, Facile et Moyen se résolvent avec ces deux techniques seulement !"));

        Root.Children.Add(Ui.Overline($"Les {GameModeCatalog.All.Count} modes de jeu"));
        foreach (var mode in GameModeCatalog.All) Root.Children.Add(ModeCard(mode));

        Root.Children.Add(Section("💾 Bon à savoir",
            "Ta partie est sauvegardée automatiquement à chaque coup et quand tu quittes l'application. " +
            "La pause masque la grille pour éviter de tricher 😉. Le score dépend de la difficulté, du mode, " +
            "du temps, des erreurs et des indices."));
    }

    private static View Section(string title, string body) => Ui.Card(new VerticalStackLayout
    {
        Spacing = 8,
        Children = { Ui.Text(title, 17, true), Ui.Text(body, 14) }
    });

    private View BuildDemo()
    {
        var parsed = PuzzleParser.Parse(DemoPuzzle);
        if (!parsed.Success || parsed.Puzzle == null) return Ui.Text("(exemple indisponible)");

        var session = GameSession.CreateNew(GameModeCatalog.Get(GameModeId.Zen), Difficulty.Facile, parsed.Puzzle);
        var layout = session.Layout;
        session.NotesMode = true;
        session.Select(layout.Index(0, 2));
        foreach (var d in new[] { 1, 2, 4 }) session.EnterDigit(d);
        session.NotesMode = false;
        session.Select(layout.Index(4, 4));
        session.EnterDigit(session.Solution[layout.Index(4, 4)]);

        var board = new BoardView { WidthRequest = 300, HeightRequest = 300, HorizontalOptions = LayoutOptions.Center };
        board.Board.Session = session;
        board.Board.Palette = _theme.Current;
        board.CellTouched += i => session.Select(i);
        session.Changed += board.Invalidate;

        return Ui.Card(new VerticalStackLayout
        {
            Spacing = 10,
            Children =
            {
                board,
                Ui.Text("Essaie : touche une case de cette grille d'exemple. En haut à gauche, des notes ✏️ (1, 2, 4).", 12,
                        colorKey: "TextMutedColor", align: TextAlignment.Center)
            }
        }, 12);
    }

    private static View ModeCard(IGameMode mode)
    {
        var header = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star) },
            ColumnSpacing = 12
        };
        var iconBox = new Border
        {
            WidthRequest = 42,
            HeightRequest = 42,
            StrokeThickness = 0,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 12 },
            BackgroundColor = Ui.Hex(mode.AccentHex).WithAlpha(0.18f),
            Content = new Label { Text = mode.Icon, FontSize = 20, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center }
        };
        header.Add(iconBox, 0, 0);
        header.Add(new VerticalStackLayout
        {
            VerticalOptions = LayoutOptions.Center,
            Children = { Ui.Text(mode.Name, 16, true), Ui.Text(mode.Tagline, 12, colorKey: "TextMutedColor") }
        }, 1, 0);

        var chips = new FlexLayout { Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap };
        foreach (var c in mode.RuleChips(Difficulty.Moyen))
        {
            var chip = Ui.Chip(c);
            chip.Margin = new Thickness(0, 0, 6, 6);
            chips.Children.Add(chip);
        }

        return Ui.Card(new VerticalStackLayout
        {
            Spacing = 10,
            Children = { header, chips, Ui.Text(mode.Description, 13) }
        }, 14);
    }
}
