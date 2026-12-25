using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MYG.RideR.Application.Abstractions;
using MYG.RideR.Application.Export;
using MYG.RideR.Application.Trips;
using MYG.RideR.Core.Domain;
using MYG.RideR.Mobile.Services;

namespace MYG.RideR.Mobile.ViewModels;

public sealed partial class TripDetailViewModel : ObservableObject
{
    private readonly ITripRepository _repository;
    private readonly TimeProvider _timeProvider;
    private Trip? _trip;

    [ObservableProperty] private string _title = "Sürüş";
    [ObservableProperty] private string _dateLine = string.Empty;
    [ObservableProperty] private bool _hasDateLine;
    [ObservableProperty] private bool _isLoading = true;
    [ObservableProperty] private bool _hasRoute;
    [ObservableProperty] private bool _showNoRoute;
    [ObservableProperty] private string _distance = "–";
    [ObservableProperty] private string _duration = "–";
    [ObservableProperty] private string _stopped = "–";
    [ObservableProperty] private string _averageSpeed = "–";
    [ObservableProperty] private string _maximumSpeed = "–";
    [ObservableProperty] private string _altitudeRange = "–";

    public TripDetail? Detail { get; private set; }

    public TripDetailViewModel(ITripRepository repository, TimeProvider timeProvider)
    {
        _repository = repository;
        _timeProvider = timeProvider;
    }

    public async Task<TripDetail?> LoadAsync(Guid id)
    {
        IsLoading = true;
        try
        {
            var now = _timeProvider.GetUtcNow();
            // Load + compute off the UI thread: a 1 h ride is ~3600 samples.
            var detail = await Task.Run<(Trip Trip, TripDetail Detail, string? Name)?>(async () =>
            {
                var trip = await _repository.GetAsync(id).ConfigureAwait(false);
                if (trip is null)
                    return null;

                var name = await _repository.GetNameAsync(id).ConfigureAwait(false);
                return (trip, TripDetail.From(trip, now), name);
            });

            if (detail is null)
            {
                Title = "Sürüş bulunamadı";
                return null;
            }

            var (trip, d, name) = detail.Value;
            _trip = trip;
            Detail = d;
            var s = d.Summary;
            var start = trip.StartedAt.ToLocalTime();
            Title = TripNaming.Title(name, start);
            DateLine = TripNaming.DateText(start);
            HasDateLine = name is not null;
            HasRoute = d.HasRoute;
            Distance = $"{s.DistanceKm:0.0} km";
            Duration = Format(s.Duration);
            Stopped = Format(s.StoppedDuration);
            AverageSpeed = $"{s.AverageSpeedKmh:0} km/h";
            MaximumSpeed = $"{s.MaximumSpeedKmh:0} km/h";
            AltitudeRange = d.AltitudeRangeMeters is { } r ? $"{r:0} m" : "–";
            return d;
        }
        finally
        {
            IsLoading = false;
            ShowNoRoute = !HasRoute;
        }
    }

    [RelayCommand]
    private async Task ShareGpxAsync()
    {
        if (_trip is null)
            return;

        try
        {
            await GpxShare.ShareAsync([_trip], GpxWriter.FileName(_trip.StartedAt.ToLocalTime()), "GPX paylaş", _timeProvider);
        }
        catch (Exception ex)
        {
            await GpxShare.ShowErrorAsync(ex);
        }
    }

    private static string Format(TimeSpan t) => $"{(int)t.TotalHours:00}:{t.Minutes:00}:{t.Seconds:00}";
}
