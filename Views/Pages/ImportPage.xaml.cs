using SudokuPouet.Core.Engine;
using SudokuPouet.Core.Game;
using SudokuPouet.Core.Models;
using SudokuPouet.Core.Modes;
using SudokuPouet.Services;
using SudokuPouet.Views.Controls;

namespace SudokuPouet.Views.Pages;

/// <summary>
/// Import d'une grille (coller, fichier, exemple). La grille est réellement analysée :
/// doublons, nombre d'indices, nombre de solutions, estimation de la difficulté.
/// </summary>
public partial class ImportPage : ContentPage
{
    private const string Example =
        "..3.2.6..\n9..3.5..1\n..18.64..\n..81.29..\n7.......8\n..67.82..\n..26.95..\n8..2.3..9\n..5.1.3..";

    private readonly Editor _editor = new()
    {
        Placeholder = "Colle ta grille ici : 81 caractères (ou 36 / 16), « . » ou « 0 » pour les cases vides.",
        HeightRequest = 190,
        FontFamily = "OpenSansRegular",
        FontSize = 15,
        AutoSize = EditorAutoSizeOption.Disabled
    };
    private readonly Switch _diagonal = new();
    private readonly Label _status = Ui.Text("", 14, true);
    private readonly Picker _modePicker = new() { Title = "Mode de jeu" };
    private readonly Button _play = new() { Text = "▶  Jouer cette grille", IsEnabled = false };
    private readonly BoardView _preview = new() { WidthRequest = 240, HeightRequest = 240, HorizontalOptions = LayoutOptions.Center, IsVisible = false };
    private readonly IThemeService _theme = ServiceHelper.Get<IThemeService>();
    private List<IGameMode> _compatibleModes = new();
    private ParseResult? _result;

    public ImportPage()
    {
        InitializeComponent();
        Root.Children.Add(Ui.Header(this, "Importer une grille", "Depuis un journal, un ami, un site…"));

        var buttons = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star) },
            ColumnSpacing = 8
        };
        buttons.Add(SmallButton("📋 Coller", PasteAsync), 0, 0);
        buttons.Add(SmallButton("📂 Fichier", PickFileAsync), 1, 0);
        buttons.Add(SmallButton("✨ Exemple", () => { _editor.Text = Example; return Task.CompletedTask; }), 2, 0);

        var diagRow = Ui.SwitchRow("Sudoku X (diagonales)", "Les deux diagonales doivent aussi contenir 1 à 9.", false, _ => Validate());
        _diagonal = (Switch)((Grid)diagRow).Children.OfType<Switch>().First();

        _editor.TextChanged += (_, _) => Validate();
        Root.Children.Add(Ui.Card(new VerticalStackLayout { Spacing = 10, Children = { _editor, buttons, diagRow } }, 14));

        Root.Children.Add(Ui.Card(new VerticalStackLayout { Spacing = 10, Children = { _status, _preview, _modePicker } }, 14));

        _play.Clicked += async (_, _) => await PlayAsync();
        if (Ui.FindStyle("PrimaryButton") is Style st) _play.Style = st;
        Root.Children.Add(_play);

        _modePicker.IsVisible = false;
        Validate();
    }

    private Button SmallButton(string text, Func<Task> action)
    {
        var b = new Button { Text = text, FontSize = 14, Padding = new Thickness(4, 10) };
        if (Ui.FindStyle("GhostButton") is Style st) b.Style = st;
        b.Clicked += async (_, _) => await ErrorHandler.RunAsync(this, action, "L'opération a échoué.", $"Import: {text}");
        return b;
    }

    private void Validate()
    {
        var text = _editor.Text;
        if (string.IsNullOrWhiteSpace(text))
        {
            SetStatus("En attente d'une grille…", "TextMutedColor");
            _result = null;
            _play.IsEnabled = false;
            _preview.IsVisible = false;
            _modePicker.IsVisible = false;
            return;
        }

        try
        {
            _result = PuzzleParser.Parse(text, _diagonal.IsToggled);
        }
        catch (Exception ex)
        {
            AppLog.Error(ex, "Analyse d'une grille importée");
            _result = ParseResult.Fail("Analyse impossible : " + ex.Message);
        }

        if (!_result.Success || _result.Puzzle == null)
        {
            SetStatus("❌ " + _result.Message, "DangerColor");
            _play.IsEnabled = false;
            _preview.IsVisible = false;
            _modePicker.IsVisible = false;
            return;
        }

        SetStatus($"✅ {_result.Message}\nDifficulté estimée : {_result.EstimatedDifficulty.DisplayName()}", "SuccessColor");
        var preview = GameSession.CreateNew(GameModeCatalog.Get(GameModeId.Zen), _result.EstimatedDifficulty, _result.Puzzle);
        _preview.Board.Session = preview;
        _preview.Board.Palette = _theme.Current;
        _preview.IsVisible = true;
        _preview.Invalidate();

        int size = _result.Puzzle.Layout.Size;
        _compatibleModes = GameModeCatalog.All
            .Where(m => !m.IsDaily && (size == 9 ? m.GetLayout(Difficulty.Moyen).Size == 9 : (m.IsKids || m.GetLayout(Difficulty.Moyen).Size == size)))
            .ToList();
        int previous = _modePicker.SelectedIndex;
        _modePicker.Items.Clear();
        foreach (var m in _compatibleModes) _modePicker.Items.Add($"{m.Icon} {m.Name}");
        _modePicker.SelectedIndex = previous >= 0 && previous < _compatibleModes.Count ? previous : 0;
        _modePicker.IsVisible = true;
        _play.IsEnabled = true;
    }

    private void SetStatus(string text, string colorKey)
    {
        _status.Text = text;
        _status.SetDynamicResource(Label.TextColorProperty, colorKey);
    }

    private async Task PasteAsync()
    {
        if (!Clipboard.Default.HasText)
        {
            await DisplayAlert("Presse-papiers vide", "Copie d'abord une grille (texte) puis réessaie.", "OK");
            return;
        }
        _editor.Text = await Clipboard.Default.GetTextAsync() ?? "";
    }

    private async Task PickFileAsync()
    {
        var types = new FilePickerFileType(new Dictionary<DevicePlatform, IEnumerable<string>>
        {
            { DevicePlatform.Android, new[] { "text/plain" } },
            { DevicePlatform.iOS, new[] { "public.plain-text" } },
            { DevicePlatform.MacCatalyst, new[] { "public.plain-text" } },
            { DevicePlatform.WinUI, new[] { ".txt" } }
        });
        var file = await FilePicker.Default.PickAsync(new PickOptions { PickerTitle = "Choisis un fichier texte contenant la grille", FileTypes = types });
        if (file == null) return;

        // OpenReadAsync fonctionne aussi avec les fichiers « content:// » d'Android (FullPath peut échouer)
        await using var stream = await file.OpenReadAsync();
        using var reader = new StreamReader(stream);
        var content = await reader.ReadToEndAsync();
        if (content.Length > 10_000)
        {
            await DisplayAlert("Fichier trop gros", "Une grille tient en quelques lignes : ce fichier ne semble pas en être une.", "OK");
            return;
        }
        _editor.Text = content;
    }

    private async Task PlayAsync()
    {
        if (_result?.Puzzle == null || _modePicker.SelectedIndex < 0 || _modePicker.SelectedIndex >= _compatibleModes.Count) return;
        if (!await HomePage.ConfirmReplaceSaveAsync(this)) return;

        var mode = _compatibleModes[_modePicker.SelectedIndex];
        var request = new GameLaunchRequest
        {
            Mode = mode.Id,
            Difficulty = _result.EstimatedDifficulty,
            CustomPuzzle = _result.Puzzle
        };
        await Navigation.PushAsync(new GamePage(request));
        Navigation.RemovePage(this);
    }
}
