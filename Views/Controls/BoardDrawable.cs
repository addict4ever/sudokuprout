using System.Diagnostics;
using SudokuPouet.Core.Game;
using SudokuPouet.Core.Modes;
using SudokuPouet.Services;
using GFont = Microsoft.Maui.Graphics.Font;
using HAlign = Microsoft.Maui.Graphics.HorizontalAlignment;
using VAlign = Microsoft.Maui.Graphics.VerticalAlignment;

namespace SudokuPouet.Views.Controls;

public enum FxKind { Pop, Error, Hint, Explosion, Defused }

/// <summary>
/// Dessine toute la grille en une seule passe (bien plus fluide que 81 contrôles Entry) :
/// fond, surlignages, chiffres, notes, bombes, brouillard, traits fins/épais et animations.
/// </summary>
public sealed class BoardDrawable : IDrawable
{
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private readonly Dictionary<int, (FxKind Kind, double Start)> _fx = new();
    private double _winStart = -1;
    private RectF _board;
    private float _cell;

    public GameSession? Session { get; set; }
    public ThemePalette? Palette { get; set; }
    public bool HighlightPeers { get; set; } = true;
    public bool HighlightSameDigit { get; set; } = true;
    public bool Hidden { get; set; }

    private double Now => _clock.Elapsed.TotalSeconds;

    public bool IsAnimating =>
        _fx.Count > 0
        || (_winStart >= 0 && Now - _winStart < 2.0)
        || (Session?.ModeData.Bombs.Count ?? 0) > 0;

    public void Flash(int index, FxKind kind)
    {
        if (index < 0) return;
        _fx[index] = (kind, Now);
    }

    public void StartWinWave() => _winStart = Now;

    public void ResetEffects()
    {
        _fx.Clear();
        _winStart = -1;
    }

    public int HitTest(PointF p)
    {
        var s = Session;
        if (s == null || _cell <= 0 || !_board.Contains(p)) return -1;
        int n = s.Layout.Size;
        int col = Math.Clamp((int)((p.X - _board.X) / _cell), 0, n - 1);
        int row = Math.Clamp((int)((p.Y - _board.Y) / _cell), 0, n - 1);
        return s.Layout.Index(row, col);
    }

    private static double Duration(FxKind k) => k switch
    {
        FxKind.Pop => 0.22,
        FxKind.Error => 0.6,
        FxKind.Hint => 1.2,
        FxKind.Explosion => 0.9,
        FxKind.Defused => 0.8,
        _ => 0.5
    };

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        var s = Session;
        var P = Palette;
        if (s == null || P == null) return;

        // Nettoie les effets terminés
        double now = Now;
        foreach (var key in _fx.Where(kv => now - kv.Value.Start > Duration(kv.Value.Kind)).Select(kv => kv.Key).ToList())
            _fx.Remove(key);

        var L = s.Layout;
        int n = L.Size;
        float size = Math.Min(dirtyRect.Width, dirtyRect.Height) - 4;
        if (size <= 0) return;
        float ox = dirtyRect.X + (dirtyRect.Width - size) / 2f;
        float oy = dirtyRect.Y + (dirtyRect.Height - size) / 2f;
        float cell = size / n;
        _board = new RectF(ox, oy, size, size);
        _cell = cell;
        float radius = Math.Max(10f, cell * 0.3f);

        canvas.SaveState();
        var clip = new PathF();
        clip.AppendRoundedRectangle(_board.X, _board.Y, _board.Width, _board.Height, radius);
        canvas.ClipPath(clip);

        canvas.FillColor = P.BoardBackground;
        canvas.FillRectangle(_board);

        if (Hidden)
        {
            DrawPaused(canvas, P, cell, n);
            canvas.RestoreState();
            DrawFrame(canvas, P, radius, cell);
            return;
        }

        int? sel = s.Selected;
        int selValue = 0;
        if (sel is int si && s.Values[si] != 0 && s.Mode.GetVisibility(s, si) == CellVisibility.Visible)
            selValue = s.Values[si];

        bool showErrors = s.EffectiveShowErrors;
        var conflicts = s.Mode.AllowConflictHighlight && showErrors ? s.ComputeConflicts() : new HashSet<int>();
        var hint = s.ActiveHint;
        var hintCells = hint?.Highlight.ToHashSet() ?? new HashSet<int>();
        var flash = s.FlashCells.ToHashSet();
        var bombs = s.ModeData.Bombs.ToDictionary(b => b.Index);
        bool kids = s.Mode.IsKids;

        for (int i = 0; i < L.CellCount; i++)
        {
            int r = L.Row(i), c = L.Col(i);
            float x = ox + c * cell, y = oy + r * cell;
            var vis = s.Mode.GetVisibility(s, i);
            int value = s.Values[i];
            bool given = s.IsGiven(i);
            bool wrong = showErrors && s.IsWrong(i);
            bool conflict = conflicts.Contains(i) && vis == CellVisibility.Visible;

            // ---- fond
            Color bg = given ? P.CellGiven : P.BoardBackground;
            if (sel is int sp && HighlightPeers && L.ArePeers(sp, i)) bg = P.Peer;
            if (HighlightSameDigit && selValue != 0 && value == selValue && vis == CellVisibility.Visible) bg = P.SameDigit;
            if (wrong || conflict) bg = P.ErrorBackground;
            if (sel == i) bg = P.Selected;
            canvas.FillColor = bg;
            canvas.FillRectangle(x, y, cell, cell);

            if (kids && L.BoxOf(i) % 2 == 0 && sel != i)
            {
                canvas.FillColor = P.KidsDigits[L.BoxOf(i) % P.KidsDigits.Length].WithAlpha(0.08f);
                canvas.FillRectangle(x, y, cell, cell);
            }
            if (L.IsOnDiagonal(i) && sel != i)
            {
                canvas.FillColor = P.Primary.WithAlpha(0.08f);
                canvas.FillRectangle(x, y, cell, cell);
            }
            if (hintCells.Contains(i))
            {
                canvas.FillColor = P.Accent.WithAlpha(0.22f);
                canvas.FillRectangle(x, y, cell, cell);
            }
            if (flash.Contains(i))
            {
                float pulse = (float)(0.5 + 0.5 * Math.Sin(now * 8));
                canvas.FillColor = P.Danger.WithAlpha(0.15f + 0.25f * pulse);
                canvas.FillRectangle(x, y, cell, cell);
            }

            // ---- bombe
            if (bombs.TryGetValue(i, out var bomb))
                DrawBomb(canvas, P, bomb, x, y, cell, now);

            // ---- effets
            if (_fx.TryGetValue(i, out var fx))
            {
                double t = (now - fx.Start) / Duration(fx.Kind);
                float a = (float)Math.Clamp(1 - t, 0, 1);
                switch (fx.Kind)
                {
                    case FxKind.Error:
                        canvas.FillColor = P.Danger.WithAlpha(0.45f * a);
                        canvas.FillRectangle(x, y, cell, cell);
                        break;
                    case FxKind.Hint:
                        canvas.StrokeColor = P.Accent.WithAlpha(a);
                        canvas.StrokeSize = 3;
                        float g = (float)(cell * 0.1 * t);
                        canvas.DrawRoundedRectangle(x + 3 - g, y + 3 - g, cell - 6 + 2 * g, cell - 6 + 2 * g, cell * 0.2f);
                        break;
                    case FxKind.Defused:
                        canvas.StrokeColor = P.Success.WithAlpha(a);
                        canvas.StrokeSize = 3;
                        float rr = (float)(cell * (0.3 + 0.5 * t));
                        canvas.DrawEllipse(x + cell / 2 - rr, y + cell / 2 - rr, rr * 2, rr * 2);
                        break;
                    case FxKind.Explosion:
                        canvas.FillColor = P.Warning.WithAlpha(0.6f * a);
                        float er = (float)(cell * (0.5 + 2.2 * t));
                        canvas.FillEllipse(x + cell / 2 - er, y + cell / 2 - er, er * 2, er * 2);
                        break;
                }
            }

            // ---- victoire : vague lumineuse
            if (_winStart >= 0)
            {
                double t = now - _winStart - (r + c) * 0.05;
                if (t > 0 && t < 0.6)
                {
                    float a = (float)(1 - Math.Abs(t - 0.3) / 0.3);
                    canvas.FillColor = P.Primary.WithAlpha(0.35f * a);
                    canvas.FillRectangle(x, y, cell, cell);
                }
            }

            // ---- contenu
            if (vis == CellVisibility.Fogged)
            {
                canvas.FillColor = P.Fog.WithAlpha(0.94f);
                canvas.FillRectangle(x, y, cell, cell);
                canvas.FillColor = P.TextMuted.WithAlpha(0.12f);
                canvas.FillCircle(x + cell * 0.3f, y + cell * 0.35f, cell * 0.05f);
                canvas.FillCircle(x + cell * 0.65f, y + cell * 0.6f, cell * 0.04f);
                if (value == 0 && s.Notes[i] != 0) DrawNotes(canvas, P, s, i, x, y, cell, 0);
                continue;
            }

            if (vis == CellVisibility.HiddenGiven)
            {
                canvas.StrokeColor = P.TextMuted.WithAlpha(0.35f);
                canvas.StrokeSize = 1.5f;
                float m = cell * 0.36f;
                canvas.DrawRoundedRectangle(x + m, y + m, cell - 2 * m, cell - 2 * m, cell * 0.08f);
                continue;
            }

            if (value != 0)
            {
                Color color;
                if (given) color = P.GivenText;
                else if (wrong || conflict) color = P.ErrorText;
                else if (kids) color = P.KidsDigits[(value - 1) % P.KidsDigits.Length];
                else color = P.UserText;

                float scale = 1f;
                if (_fx.TryGetValue(i, out var pop) && pop.Kind == FxKind.Pop)
                {
                    double t = (now - pop.Start) / Duration(FxKind.Pop);
                    scale = (float)(1 + 0.28 * Math.Sin(Math.PI * Math.Clamp(t, 0, 1)));
                }

                canvas.Font = given ? GFont.DefaultBold : GFont.Default;
                canvas.FontColor = color;
                canvas.FontSize = cell * (kids ? 0.62f : 0.56f) * scale;
                canvas.DrawString(value.ToString(), x, y, cell, cell, HAlign.Center, VAlign.Center);
            }
            else if (s.Notes[i] != 0)
            {
                DrawNotes(canvas, P, s, i, x, y, cell, selValue);
            }
        }

        DrawGridLines(canvas, P, s, cell);

        // contour de la case sélectionnée
        if (sel is int selected)
        {
            float x = ox + L.Col(selected) * cell, y = oy + L.Row(selected) * cell;
            canvas.StrokeColor = P.Primary;
            canvas.StrokeSize = Math.Max(2f, cell * 0.06f);
            canvas.DrawRoundedRectangle(x + 2, y + 2, cell - 4, cell - 4, cell * 0.16f);
        }

        canvas.RestoreState();
        DrawFrame(canvas, P, radius, cell);
    }

    private void DrawNotes(ICanvas canvas, ThemePalette P, GameSession s, int i, float x, float y, float cell, int selValue)
    {
        var L = s.Layout;
        int cols = L.BoxCols, rows = L.BoxRows;
        float pad = cell * 0.06f;
        float w = (cell - 2 * pad) / cols, h = (cell - 2 * pad) / rows;
        canvas.Font = GFont.Default;
        canvas.FontSize = cell * (L.Size == 9 ? 0.25f : 0.22f);
        for (int d = 1; d <= L.Size; d++)
        {
            if ((s.Notes[i] & (1 << d)) == 0) continue;
            int col = (d - 1) % cols, row = (d - 1) / cols;
            float nx = x + pad + col * w, ny = y + pad + row * h;
            if (d == selValue)
            {
                canvas.FillColor = P.Primary.WithAlpha(0.22f);
                float rr = Math.Min(w, h) * 0.46f;
                canvas.FillCircle(nx + w / 2, ny + h / 2, rr);
                canvas.FontColor = P.Primary;
            }
            else
            {
                canvas.FontColor = P.NoteText;
            }
            canvas.DrawString(d.ToString(), nx, ny, w, h, HAlign.Center, VAlign.Center);
        }
    }

    private static void DrawBomb(ICanvas canvas, ThemePalette P, BombState bomb, float x, float y, float cell, double now)
    {
        double urgency = bomb.FuseTotal <= 0 ? 1 : 1 - bomb.Fuse / (double)bomb.FuseTotal;
        float pulse = (float)(0.5 + 0.5 * Math.Sin(now * (4 + 10 * urgency)));
        canvas.FillColor = P.Warning.WithAlpha(0.18f + 0.3f * pulse * (float)(0.4 + urgency));
        canvas.FillRectangle(x, y, cell, cell);

        // anneau de mèche
        float inset = cell * 0.08f;
        float frac = bomb.FuseTotal <= 0 ? 0 : bomb.Fuse / (float)bomb.FuseTotal;
        canvas.StrokeColor = P.Danger;
        canvas.StrokeSize = Math.Max(2f, cell * 0.07f);
        canvas.StrokeLineCap = LineCap.Round;
        if (frac > 0.001f)
            canvas.DrawArc(x + inset, y + inset, cell - 2 * inset, cell - 2 * inset, 90, 90 + 360 * frac, false, false);

        canvas.Font = GFont.Default;
        canvas.FontSize = cell * 0.34f;
        canvas.FontColor = P.Danger;
        canvas.DrawString("💣", x, y + cell * 0.04f, cell, cell * 0.6f, HAlign.Center, VAlign.Center);
        canvas.Font = GFont.DefaultBold;
        canvas.FontSize = cell * 0.24f;
        canvas.DrawString(bomb.Fuse.ToString(), x, y + cell * 0.55f, cell, cell * 0.38f, HAlign.Center, VAlign.Center);
    }

    private void DrawGridLines(ICanvas canvas, ThemePalette P, GameSession s, float cell)
    {
        var L = s.Layout;
        int n = L.Size;
        float x0 = _board.X, y0 = _board.Y, size = _board.Width;

        canvas.StrokeLineCap = LineCap.Butt;
        canvas.StrokeColor = P.LineThin;
        canvas.StrokeSize = 1f;
        for (int k = 1; k < n; k++)
        {
            if (k % L.BoxCols != 0) canvas.DrawLine(x0 + k * cell, y0, x0 + k * cell, y0 + size);
            if (k % L.BoxRows != 0) canvas.DrawLine(x0, y0 + k * cell, x0 + size, y0 + k * cell);
        }

        canvas.StrokeColor = P.LineThick;
        canvas.StrokeSize = Math.Max(2f, cell * 0.055f);
        for (int k = 1; k < n; k++)
        {
            if (k % L.BoxCols == 0) canvas.DrawLine(x0 + k * cell, y0, x0 + k * cell, y0 + size);
            if (k % L.BoxRows == 0) canvas.DrawLine(x0, y0 + k * cell, x0 + size, y0 + k * cell);
        }

        if (L.Diagonal)
        {
            canvas.StrokeColor = P.Primary.WithAlpha(0.25f);
            canvas.StrokeSize = 1.5f;
            canvas.StrokeDashPattern = new float[] { 4, 4 };
            canvas.DrawLine(x0, y0, x0 + size, y0 + size);
            canvas.DrawLine(x0 + size, y0, x0, y0 + size);
            canvas.StrokeDashPattern = null;
        }
    }

    private void DrawFrame(ICanvas canvas, ThemePalette P, float radius, float cell)
    {
        float t = Math.Max(2.5f, cell * 0.07f);
        canvas.StrokeColor = P.LineThick;
        canvas.StrokeSize = t;
        canvas.DrawRoundedRectangle(_board.X + t / 2, _board.Y + t / 2, _board.Width - t, _board.Height - t, radius);
    }

    private void DrawPaused(ICanvas canvas, ThemePalette P, float cell, int n)
    {
        canvas.FillColor = P.SurfaceAlt;
        canvas.FillRectangle(_board);
        canvas.FillColor = P.LineThin.WithAlpha(0.6f);
        for (int r = 0; r < n; r++)
            for (int c = 0; c < n; c++)
                if ((r + c) % 2 == 0)
                    canvas.FillRoundedRectangle(_board.X + c * cell + cell * 0.2f, _board.Y + r * cell + cell * 0.2f, cell * 0.6f, cell * 0.6f, cell * 0.15f);
    }
}
