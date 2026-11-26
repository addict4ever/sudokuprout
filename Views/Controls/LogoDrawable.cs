using SudokuPouet.Services;
using GFont = Microsoft.Maui.Graphics.Font;
using HAlign = Microsoft.Maui.Graphics.HorizontalAlignment;
using VAlign = Microsoft.Maui.Graphics.VerticalAlignment;

namespace SudokuPouet.Views.Controls;

/// <summary>Petit logo : un bloc 3×3 aux couleurs du thème.</summary>
public sealed class LogoDrawable : IDrawable
{
    private static readonly int[] Digits = { 5, 3, 0, 6, 0, 9, 0, 1, 8 };

    public ThemePalette? Palette { get; set; }

    public void Draw(ICanvas canvas, RectF rect)
    {
        var P = Palette;
        if (P == null) return;
        float size = Math.Min(rect.Width, rect.Height);
        float x0 = rect.X + (rect.Width - size) / 2, y0 = rect.Y + (rect.Height - size) / 2;
        float r = size * 0.24f;

        canvas.FillColor = P.Primary;
        canvas.FillRoundedRectangle(x0, y0, size, size, r);

        float pad = size * 0.12f, cell = (size - 2 * pad) / 3;
        for (int i = 0; i < 9; i++)
        {
            float x = x0 + pad + (i % 3) * cell, y = y0 + pad + (i / 3) * cell;
            canvas.FillColor = (i == 4) ? P.Accent : P.OnPrimary.WithAlpha(i % 2 == 0 ? 0.95f : 0.82f);
            canvas.FillRoundedRectangle(x + 1.5f, y + 1.5f, cell - 3, cell - 3, cell * 0.22f);
            if (Digits[i] == 0) continue;
            canvas.Font = GFont.DefaultBold;
            canvas.FontSize = cell * 0.55f;
            canvas.FontColor = P.Primary;
            canvas.DrawString(Digits[i].ToString(), x, y, cell, cell, HAlign.Center, VAlign.Center);
        }
    }
}
