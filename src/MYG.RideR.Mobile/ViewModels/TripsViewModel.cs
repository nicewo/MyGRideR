using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MYG.RideR.Application.Abstractions;
using MYG.RideR.Application.Export;
using MYG.RideR.Application.Trips;
using MYG.RideR.Mobile.Services;

namespace MYG.RideR.Mobile.ViewModels;

public sealed partial class TripsViewModel : ObservableObject
{
    private readonly ITripRepository _repository;
    private readonly TimeProvider _timeProvider;

    public string Title => "Sürüşler";

    public ObservableCollection<TripListItem> Trips { get; } = [];

    public TripsViewModel(ITripRepository repository, TimeProvider timeProvider)
    {
        _repository = repository;
        _timeProvider = timeProvider;
    }

    [RelayCommand]
    public async Task LoadAsync()
    {
        var headers = await _repository.ListHeadersAsync();
        var now = _timeProvider.GetUtcNow();
        Trips.Clear();
        foreach (var h in headers)
        {
            var duration = h.Duration(now);
            Trips.Add(new TripListItem(
                h.Id,
                h.StartedAt.ToLocalTime().ToString("dd.MM.yyyy HH:mm"),
                $"{h.DistanceKm:0.0} km · {(int)duration.TotalHours:00}:{duration.Minutes:00}:{duration.Seconds:00} · max {h.MaximumSpeedKmh:0} km/h"));
        }
    }

    [RelayCommand]
    private async Task ExportAllAsync()
    {
        try
        {
            var trips = await Task.Run(() => _repository.ListAsync());
            if (trips.Count == 0)
                return;

            var fileName = "MYG-RideR-tum-" + GpxWriter.FileName(_timeProvider.GetLocalNow())["MYG-RideR-".Length..];
            await GpxShare.ShareAsync(trips, fileName, "Tüm sürüşler (GPX)", _timeProvider);
        }
        catch (Exception ex)
        {
            await GpxShare.ShowErrorAsync(ex);
        }
    }
}

public sealed record TripListItem(Guid Id, string Title, string Details);
