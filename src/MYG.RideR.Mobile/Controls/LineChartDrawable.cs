using MYG.RideR.Application.Trips;

namespace MYG.RideR.Mobile.Controls;

/// <summary>Minimal line chart for already-decimated series (≤ ~600 points); no extra packages.</summary>
public sealed class LineChartDrawable : IDrawable
{
    private const float PadLeft = 40, PadRight = 8, PadTop = 8, PadBottom = 18;

    public IReadOnlyList<ChartPoint> Points { get; set; } = [];
    public Color LineColor { get; set; } = Color.FromArgb("#00BFFF");
    public string XUnit { get; set; } = "";
    public string YUnit { get; set; } = "";
    public string EmptyText { get; set; } = "Veri yok";

    public void Draw(ICanvas canvas, RectF rect)
    {
        var muted = Color.FromArgb("#6F7D8A");
        canvas.FontColor = muted;
        canvas.FontSize = 10;

        if (Points.Count < 2)
        {
            canvas.DrawString(EmptyText, rect, HorizontalAlignment.Center, VerticalAlignment.Center);
            return;
        }

        double minX = Points[0].X, maxX = Points[^1].X, minY = double.MaxValue, maxY = double.MinValue;
        foreach (var p in Points)
        {
            minX = Math.Min(minX, p.X);
            maxX = Math.Max(maxX, p.X);
            minY = Math.Min(minY, p.Y);
            maxY = Math.Max(maxY, p.Y);
        }
        if (maxY - minY < 1) { minY -= 0.5; maxY += 0.5; }
        if (maxX - minX <= 0) maxX = minX + 1;

        var plot = new RectF(rect.X + PadLeft, rect.Y + PadTop, rect.Width - PadLeft - PadRight, rect.Height - PadTop - PadBottom);
        float Px(double x) => plot.X + (float)((x - minX) / (maxX - minX)) * plot.Width;
        float Py(double y) => plot.Bottom - (float)((y - minY) / (maxY - minY)) * plot.Height;

        canvas.StrokeColor = Color.FromArgb("#1E2A36");
        canvas.StrokeSize = 1;
        canvas.DrawLine(plot.X, plot.Bottom, plot.Right, plot.Bottom);
        canvas.DrawLine(plot.X, plot.Y, plot.Right, plot.Y);

        canvas.DrawString($"{maxY:0} {YUnit}", rect.X, plot.Y - 6, PadLeft - 4, 12, HorizontalAlignment.Right, VerticalAlignment.Center);
        canvas.DrawString($"{minY:0}", rect.X, plot.Bottom - 6, PadLeft - 4, 12, HorizontalAlignment.Right, VerticalAlignment.Center);
        canvas.DrawString($"{minX:0.#}", plot.X, plot.Bottom + 2, 60, 14, HorizontalAlignment.Left, VerticalAlignment.Top);
        canvas.DrawString($"{maxX:0.#} {XUnit}", plot.Right - 80, plot.Bottom + 2, 80, 14, HorizontalAlignment.Right, VerticalAlignment.Top);

        var path = new PathF();
        path.MoveTo(Px(Points[0].X), Py(Points[0].Y));
        for (var i = 1; i < Points.Count; i++)
            path.LineTo(Px(Points[i].X), Py(Points[i].Y));

        canvas.StrokeColor = LineColor;
        canvas.StrokeSize = 2;
        canvas.StrokeLineJoin = LineJoin.Round;
        canvas.DrawPath(path);
    }
}
