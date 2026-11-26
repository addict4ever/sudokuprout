namespace SudokuPouet.Views.Controls;

/// <summary>Vue de la grille : un GraphicsView + gestion du toucher (tap et glisser pour sélectionner).</summary>
public sealed class BoardView : GraphicsView
{
    private int _lastIndex = -1;

    public BoardDrawable Board { get; } = new();

    /// <summary>Déclenché quand le joueur touche (ou glisse sur) une case.</summary>
    public event Action<int>? CellTouched;

    public BoardView()
    {
        Drawable = Board;
        BackgroundColor = Colors.Transparent;
        StartInteraction += OnStart;
        DragInteraction += OnDrag;
        EndInteraction += (_, _) => _lastIndex = -1;
    }

    private void OnStart(object? sender, TouchEventArgs e)
    {
        if (e.Touches.Length == 0) return;
        int index = Board.HitTest(e.Touches[0]);
        if (index < 0) return;
        _lastIndex = index;
        CellTouched?.Invoke(index);
    }

    private void OnDrag(object? sender, TouchEventArgs e)
    {
        if (e.Touches.Length == 0) return;
        int index = Board.HitTest(e.Touches[0]);
        if (index < 0 || index == _lastIndex) return;
        _lastIndex = index;
        CellTouched?.Invoke(index);
    }
}
