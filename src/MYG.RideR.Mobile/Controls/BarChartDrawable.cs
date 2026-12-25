namespace MYG.RideR.Mobile.Controls;

public sealed record ChartBar(string Label, double Value);

/// <summary>Minimal bar chart with a value above and a label below each bar; no extra packages.</summary>
public sealed class BarChartDrawable : IDrawable
{
    private const float PadTop = 16, PadBottom = 18, BarFill = 0.6f;

    public IReadOnlyList<ChartBar> Bars { get; set; } = [];
    public Color BarColor { get; set; } = Colors.White;
    public Color TextColor { get; set; } = Colors.Gray;
    public Color AxisColor { get; set; } = Colors.Gray;

    public void Draw(ICanvas canvas, RectF rect)
    {
        if (Bars.Count == 0)
            return;

        var bottom = rect.Bottom - PadBottom;
        var height = bottom - rect.Y - PadTop;
        var slot = rect.Width / Bars.Count;
        var max = Math.Max(Bars.Max(b => b.Value), 1);

        canvas.FontColor = TextColor;
        canvas.FontSize = 10;
        canvas.StrokeColor = AxisColor;
        canvas.StrokeSize = 1;
        canvas.DrawLine(rect.X, bottom, rect.Right, bottom);

        for (var i = 0; i < Bars.Count; i++)
        {
            var bar = Bars[i];
            var x = rect.X + i * slot;
            var h = (float)(bar.Value / max) * height;

            if (bar.Value > 0)
            {
                canvas.FillColor = BarColor;
                canvas.FillRectangle(x + slot * (1 - BarFill) / 2, bottom - h, slot * BarFill, h);
                canvas.DrawString($"{bar.Value:0}", x, bottom - h - 14, slot, 12, HorizontalAlignment.Center, VerticalAlignment.Center);
            }

            canvas.DrawString(bar.Label, x, bottom + 3, slot, 14, HorizontalAlignment.Center, VerticalAlignment.Top);
        }
    }
}
