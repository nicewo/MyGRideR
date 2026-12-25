using MYG.RideR.Application.Dashboard;

namespace MYG.RideR.Mobile.Controls;

public partial class SpeedGauge : ContentView
{
    public static readonly BindableProperty SpeedKmhProperty = BindableProperty.Create(
        nameof(SpeedKmh), typeof(int), typeof(SpeedGauge), 0,
        propertyChanged: (b, _, n) => ((SpeedGauge)b).OnSpeedChanged((int)n));

    public static readonly BindableProperty MaxValueProperty = BindableProperty.Create(
        nameof(MaxValue), typeof(int), typeof(SpeedGauge), 240,
        propertyChanged: (b, _, n) => ((SpeedGauge)b).OnMaxChanged((int)n));

    private readonly GaugeDrawable _drawable = new();

    public int MaxValue
    {
        get => (int)GetValue(MaxValueProperty);
        set => SetValue(MaxValueProperty, value);
    }

    private void OnMaxChanged(int max)
    {
        _drawable.MaxValue = max;
        Canvas.Invalidate();
    }

    public int SpeedKmh
    {
        get => (int)GetValue(SpeedKmhProperty);
        set => SetValue(SpeedKmhProperty, value);
    }

    public SpeedGauge()
    {
        InitializeComponent();
        Canvas.Drawable = _drawable;
    }

    /// <summary>Kadranı ve yazıları 340 birimlik tasarıma göre ölçekler.</summary>
    public void SetDiameter(double diameter)
    {
        var scale = diameter / DashboardLayout.PortraitGaugeDiameter;
        WidthRequest = HeightRequest = diameter;
        Dial.WidthRequest = Dial.HeightRequest = diameter;
        SpeedLabel.FontSize = 96 * scale;
        UnitLabel.FontSize = 18 * scale;
        // Küçülen kadranda sistem yazı büyütmesi rakamı taşırmasın.
        SpeedLabel.FontAutoScalingEnabled = UnitLabel.FontAutoScalingEnabled = scale >= 1;
        Canvas.Invalidate();
    }

    private void OnSpeedChanged(int speed)
    {
        SpeedLabel.Text = speed.ToString();
        _drawable.Speed = speed;
        Canvas.Invalidate();
    }
}
