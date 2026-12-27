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
    private readonly TripDeleter _deleter;

    public string Title => "Sürüşler";

    public ObservableCollection<TripListGroup> Groups { get; } = [];

    public TripsViewModel(ITripRepository repository, TimeProvider timeProvider, TripDeleter deleter)
    {
        _deleter = deleter;
        _repository = repository;
        _timeProvider = timeProvider;
    }

    [RelayCommand]
    public async Task LoadAsync()
    {
        var headers = await _repository.ListHeadersAsync();
        var now = _timeProvider.GetUtcNow();
        var zone = _timeProvider.LocalTimeZone;
        Groups.Clear();
        foreach (var group in TripGrouping.Group(headers, now, zone))
            Groups.Add(new TripListGroup(group.Title, group.Trips.Select(h => ToItem(h, now, zone))));
    }

    private static TripListItem ToItem(TripHeader h, DateTimeOffset now, TimeZoneInfo zone)
    {
        var start = TimeZoneInfo.ConvertTime(h.StartedAt, zone);
        var stats = TripNaming.Stats(h.DistanceKm, h.Duration(now), h.StoppedDuration, h.MaximumSpeedKmh);
        return new TripListItem(
            h.Id,
            TripNaming.Title(h.Name, start),
            TripNaming.Details(h.Name, start, stats),
            h.Name,
            TripNaming.DeleteConfirmation(h.Name, start, h.DistanceKm));
    }

    public bool IsActive(Guid id) => _deleter.IsActive(id);

    public async Task RenameAsync(Guid id, string? name)
    {
        await _repository.RenameAsync(id, name);
        await LoadAsync();
    }

    /// <returns>False when the trip is still being recorded.</returns>
    public async Task<bool> DeleteAsync(Guid id)
    {
        if (!await _deleter.TryDeleteAsync(id))
            return false;

        await LoadAsync();
        return true;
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

public sealed record TripListItem(Guid Id, string Title, string Details, string? Name, string DeleteConfirmation);

public sealed class TripListGroup(string title, IEnumerable<TripListItem> items) : List<TripListItem>(items)
{
    public string Title { get; } = title;
}
