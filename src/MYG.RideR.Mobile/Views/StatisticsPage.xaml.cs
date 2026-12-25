using MYG.RideR.Mobile.Controls;
using MYG.RideR.Mobile.ViewModels;

namespace MYG.RideR.Mobile.Views;

public partial class StatisticsPage : ContentPage
{
    private readonly StatisticsViewModel _viewModel;
    private readonly BarChartDrawable _weekChart = new();

    public StatisticsPage(StatisticsViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;

        _weekChart.BarColor = ThemeColor("NeonBlue", _weekChart.BarColor);
        _weekChart.TextColor = ThemeColor("TextMuted", _weekChart.TextColor);
        _weekChart.AxisColor = ThemeColor("StrokeSubtle", _weekChart.AxisColor);
        WeekChart.Drawable = _weekChart;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        try
        {
            await _viewModel.LoadAsync();
            _weekChart.Bars = _viewModel.Weeks
                .Select(w => new ChartBar(w.WeekStart.ToString("dd.MM"), w.DistanceKm))
                .ToList();
            WeekChart.Invalidate();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
        }
    }

    private static Color ThemeColor(string key, Color fallback) =>
        Microsoft.Maui.Controls.Application.Current?.Resources.TryGetValue(key, out var value) == true && value is Color color
            ? color
            : fallback;

    private async void OnLongestTapped(object? sender, TappedEventArgs e) => await OpenTripAsync(_viewModel.Longest);

    private async void OnFastestTapped(object? sender, TappedEventArgs e) => await OpenTripAsync(_viewModel.Fastest);

    private static async Task OpenTripAsync(RecordItem? record)
    {
        if (record is null)
            return;

        try
        {
            await Shell.Current.GoToAsync($"tripdetail?id={record.Id}");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
        }
    }
}
