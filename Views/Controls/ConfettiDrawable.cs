using System.Diagnostics;

namespace SudokuPouet.Views.Controls;

/// <summary>Pluie de confettis pour célébrer une victoire.</summary>
public sealed class ConfettiDrawable : IDrawable
{
    private sealed class Piece
    {
        public float X, Y, Vx, Vy, Size, Angle, Spin;
        public Color Color = Colors.White;
    }

    private readonly List<Piece> _pieces = new();
    private readonly Stopwatch _clock = new();
    private double _last;

    public bool IsRunning => _clock.IsRunning && _clock.Elapsed.TotalSeconds < 4.5;

    public void Start(float width, Color[] colors)
    {
        var rng = new Random();
        _pieces.Clear();
        for (int i = 0; i < 140; i++)
        {
            _pieces.Add(new Piece
            {
                X = (float)rng.NextDouble() * Math.Max(1, width),
                Y = -20 - (float)rng.NextDouble() * 400,
                Vx = (float)(rng.NextDouble() - 0.5) * 120,
                Vy = 140 + (float)rng.NextDouble() * 220,
                Size = 6 + (float)rng.NextDouble() * 8,
                Angle = (float)rng.NextDouble() * 360,
                Spin = (float)(rng.NextDouble() - 0.5) * 720,
                Color = colors[rng.Next(colors.Length)]
            });
        }
        _last = 0;
        _clock.Restart();
    }

    public void Stop()
    {
        _clock.Reset();
        _pieces.Clear();
    }

    public void Draw(ICanvas canvas, RectF rect)
    {
        if (!_clock.IsRunning) return;
        double now = _clock.Elapsed.TotalSeconds;
        float dt = (float)Math.Min(0.05, now - _last);
        _last = now;
        float fade = (float)Math.Clamp((4.5 - now) / 1.0, 0, 1);

        foreach (var p in _pieces)
        {
            p.Vy += 60 * dt;
            p.X += p.Vx * dt + (float)Math.Sin(now * 3 + p.Size) * 0.6f;
            p.Y += p.Vy * dt;
            p.Angle += p.Spin * dt;
            if (p.Y > rect.Height + 20) continue;

            canvas.SaveState();
            canvas.Translate(p.X, p.Y);
            canvas.Rotate(p.Angle);
            canvas.FillColor = p.Color.WithAlpha(fade);
            canvas.FillRoundedRectangle(-p.Size / 2, -p.Size / 4, p.Size, p.Size / 2, 1.5f);
            canvas.RestoreState();
        }
    }
}
