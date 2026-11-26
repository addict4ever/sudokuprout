using SudokuPouet.Services;

namespace SudokuPouet.Views.Controls;

/// <summary>
/// Petite « bibliothèque » de composants visuels réutilisables (cartes, puces, tuiles…).
/// Toutes les couleurs passent par des DynamicResource : elles suivent le thème en direct.
/// </summary>
public static class Ui
{
    public static Label Text(string text, double size = 15, bool bold = false, string colorKey = "TextColor",
                             TextAlignment align = TextAlignment.Start)
    {
        var label = new Label
        {
            Text = text,
            FontSize = size,
            FontFamily = bold ? "OpenSansSemibold" : "OpenSansRegular",
            HorizontalTextAlignment = align,
            LineBreakMode = LineBreakMode.WordWrap
        };
        label.SetDynamicResource(Label.TextColorProperty, colorKey);
        return label;
    }

    public static Border Card(View content, double padding = 16, double radius = 20, string bgKey = "SurfaceColor")
    {
        var border = new Border
        {
            Content = content,
            Padding = padding,
            StrokeThickness = 1,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = radius },
            Shadow = new Shadow { Brush = new SolidColorBrush(Colors.Black), Opacity = 0.06f, Radius = 14, Offset = new Point(0, 4) }
        };
        border.SetDynamicResource(VisualElement.BackgroundColorProperty, bgKey);
        border.SetDynamicResource(Border.StrokeProperty, "BorderColor");
        return border;
    }

    public static Border Chip(string text, string bgKey = "SurfaceAltColor", string fgKey = "TextColor", double fontSize = 12)
    {
        var label = Text(text, fontSize, true, fgKey);
        label.LineBreakMode = LineBreakMode.NoWrap;
        var chip = new Border
        {
            Content = label,
            Padding = new Thickness(10, 5),
            StrokeThickness = 0,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 12 }
        };
        chip.SetDynamicResource(VisualElement.BackgroundColorProperty, bgKey);
        return chip;
    }

    /// <summary>Ajoute un tap avec petite animation de pression et gestion d'erreur.</summary>
    public static void OnTap(View view, Func<Task> action, string context = "Action")
    {
        var tap = new TapGestureRecognizer();
        tap.Tapped += async (_, _) =>
        {
            try
            {
                await view.ScaleTo(0.96, 60, Easing.CubicOut);
                await view.ScaleTo(1.0, 90, Easing.CubicOut);
            }
            catch { /* animation interrompue : sans importance */ }
            await ErrorHandler.RunAsync(null, action, "Cette action n'a pas pu aboutir.", context);
        };
        view.GestureRecognizers.Add(tap);
    }

    public static void OnTap(View view, Action action, string context = "Action") =>
        OnTap(view, () => { action(); return Task.CompletedTask; }, context);

    /// <summary>Tuile carrée du menu (icône + libellé).</summary>
    public static Border Tile(string icon, string title, Func<Task> action)
    {
        var stack = new VerticalStackLayout
        {
            Spacing = 6,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
            Children =
            {
                Text(icon, 26, align: TextAlignment.Center),
                Text(title, 13, true, align: TextAlignment.Center)
            }
        };
        var card = Card(stack, 12, 20);
        card.HeightRequest = 92;
        OnTap(card, action, $"Tuile {title}");
        return card;
    }

    /// <summary>Ligne de réglage avec un interrupteur.</summary>
    public static View SwitchRow(string title, string subtitle, bool value, Action<bool> onChanged)
    {
        var sw = new Switch { IsToggled = value, VerticalOptions = LayoutOptions.Center };
        sw.Toggled += (_, e) => onChanged(e.Value);
        var texts = new VerticalStackLayout { Spacing = 2, VerticalOptions = LayoutOptions.Center };
        texts.Children.Add(Text(title, 15, true));
        if (!string.IsNullOrEmpty(subtitle)) texts.Children.Add(Text(subtitle, 12, colorKey: "TextMutedColor"));
        var grid = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) },
            ColumnSpacing = 12,
            Padding = new Thickness(0, 6)
        };
        grid.Add(texts, 0, 0);
        grid.Add(sw, 1, 0);
        return grid;
    }

    /// <summary>En-tête de page standard : bouton retour + titre (+ sous-titre).</summary>
    public static View Header(Page page, string title, string? subtitle = null)
    {
        var back = new Button { Text = "‹", FontSize = 26 };
        if (FindStyle("IconButton") is Style st) back.Style = st;
        back.Clicked += async (_, _) =>
        {
            try { await page.Navigation.PopAsync(); }
            catch (Exception ex) { AppLog.Error(ex, "Retour"); }
        };
        var titles = new VerticalStackLayout { VerticalOptions = LayoutOptions.Center, Spacing = 0 };
        titles.Children.Add(Text(title, 24, true));
        if (!string.IsNullOrEmpty(subtitle)) titles.Children.Add(Text(subtitle, 13, colorKey: "TextMutedColor"));
        var grid = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star) },
            ColumnSpacing = 12,
            Margin = new Thickness(0, 0, 0, 6)
        };
        grid.Add(back, 0, 0);
        grid.Add(titles, 1, 0);
        return grid;
    }

    public static Style? FindStyle(string key)
    {
        var resources = Application.Current?.Resources;
        if (resources != null && resources.TryGetValue(key, out object? value) && value is Style style) return style;
        return null;
    }

    public static Label Overline(string text)
    {
        var l = Text(text.ToUpperInvariant(), 12, true, "TextMutedColor");
        l.CharacterSpacing = 1.5;
        l.Margin = new Thickness(4, 10, 0, 0);
        return l;
    }

    /// <summary>Petite tuile chiffre clé + légende.</summary>
    public static Border StatTile(string value, string caption, string icon = "")
    {
        var stack = new VerticalStackLayout { Spacing = 2 };
        if (!string.IsNullOrEmpty(icon)) stack.Children.Add(Text(icon, 18));
        stack.Children.Add(Text(value, 22, true));
        stack.Children.Add(Text(caption, 12, colorKey: "TextMutedColor"));
        return Card(stack, 14, 18);
    }

    public static string FormatTime(int seconds)
    {
        if (seconds < 0) seconds = 0;
        var t = TimeSpan.FromSeconds(seconds);
        return t.TotalHours >= 1 ? t.ToString(@"h\:mm\:ss") : t.ToString(@"mm\:ss");
    }

    public static Color Hex(string hex)
    {
        try { return Color.FromArgb(hex); }
        catch { return Colors.SlateGray; }
    }
}
