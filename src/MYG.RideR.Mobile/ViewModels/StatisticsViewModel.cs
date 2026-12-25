using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MYG.RideR.Application.Abstractions;
using MYG.RideR.Application.Trips;

namespace MYG.RideR.Mobile.ViewModels;

public sealed partial class StatisticsViewModel : ObservableObject
{
    private readonly ITripRepository _repository;
    private readonly TimeProvider _timeProvider;

    public string Title => "İstatistikler";

    [ObservableProperty]
    public partial bool IsEmpty { get; private set; }

    [ObservableProperty]
    public partial bool HasData { get; private set; }

    [ObservableProperty]
    public partial PeriodItem? ThisWeek { get; private set; }

    [ObservableProperty]
    public partial PeriodItem? ThisMonth { get; private set; }

    [ObservableProperty]
    public partial PeriodItem? Total { get; private set; }

    [ObservableProperty]
    public partial string TotalSpeedText { get; private set; } = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasLongest))]
    public partial RecordItem? Longest { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasFastest))]
    public partial RecordItem? Fastest { get; private set; }

    public bool HasLongest => Longest is not null;

    public bool HasFastest => Fastest is not null;

    public IReadOnlyList<WeekDistance> Weeks { get; private set; } = [];

    public StatisticsViewModel(ITripRepository repository, TimeProvider timeProvider)
    {
        _repository = repository;
        _timeProvider = timeProvider;
    }

    [RelayCommand]
    public async Task LoadAsync()
    {
        var headers = await _repository.ListHeadersAsync();
        var zone = _timeProvider.LocalTimeZone;
        var report = StatisticsCalculator.Calculate(headers, _timeProvider.GetUtcNow(), zone);

        ThisWeek = ToPeriod(report.ThisWeek);
        ThisMonth = ToPeriod(report.ThisMonth);
        Total = ToPeriod(report.Total);
        TotalSpeedText = $"Genel ortalama {report.Total.AverageSpeedKmh:0} km/h · azami {report.Total.MaximumSpeedKmh:0} km/h";
        Longest = ToRecord(report.Longest, h => $"{h.DistanceKm:0.0} km", zone);
        Fastest = ToRecord(report.Fastest, h => $"{h.MaximumSpeedKmh:0} km/h", zone);
        Weeks = report.Weeks;
        IsEmpty = headers.Count == 0;
        HasData = headers.Count > 0;
    }

    private static PeriodItem ToPeriod(TripStatistics s) =>
        new($"{s.TotalDistanceKm:0.0} km", $"{s.TripCount} sürüş", TripNaming.DurationText(s.TotalDuration));

    private static RecordItem? ToRecord(TripHeader? header, Func<TripHeader, string> value, TimeZoneInfo zone) =>
        header is null
            ? null
            : new RecordItem(header.Id, value(header), TripNaming.Title(header.Name, TimeZoneInfo.ConvertTime(header.StartedAt, zone)));
}

public sealed record PeriodItem(string Distance, string Count, string Duration);

public sealed record RecordItem(Guid Id, string Value, string Trip);
