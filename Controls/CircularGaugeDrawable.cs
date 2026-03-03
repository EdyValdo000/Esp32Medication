using Microsoft.Maui.Graphics;

namespace Esp32Medication.Controls;

public class CircularGaugeDrawable : IDrawable
{
    public double Percent { get; set; }
    public Color BackgroundStroke { get; set; } = Colors.LightGray;
    public Color ForegroundStroke { get; set; } = Colors.Blue;
    public float StrokeWidth { get; set; } = 6f;

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        canvas.SaveState();

        var cx = dirtyRect.Center.X;
        var cy = dirtyRect.Center.Y;
        var size = Math.Min(dirtyRect.Width, dirtyRect.Height);
        var radius = (size - StrokeWidth) / 2f;

        var left = cx - radius;
        var top = cy - radius;
        var width = radius * 2;
        var height = radius * 2;

        // background circle (full 360)
        canvas.StrokeColor = BackgroundStroke;
        canvas.StrokeSize = StrokeWidth;
        canvas.StrokeLineCap = LineCap.Butt;
        canvas.DrawArc(left, top, width, height, -90, 360, false, true);

        // foreground arc
        var sweep = (float)(360.0 * (Percent / 100.0));
        if (sweep > 0.01f)
        {
            canvas.StrokeColor = ForegroundStroke;
            canvas.StrokeSize = StrokeWidth;
            canvas.StrokeLineCap = LineCap.Butt;
            canvas.DrawArc(left, top, width, height, -90, sweep, false, true);
        }

        canvas.RestoreState();
    }
}
