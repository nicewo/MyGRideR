using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MYG.RideR.Application.Navigation;
using MYG.RideR.Mobile.Interfaces;

namespace MYG.RideR.Mobile.ViewModels;

public sealed partial class RouteSearchViewModel : ObservableObject
{
    private readonly RoutePlanner _planner;
    private readonly ICrashLog _crashLog;
    private CancellationTokenSource _cancellation = new();

    public RouteSearchViewModel(RoutePlanner planner, ICrashLog crashLog)
    {
        _planner = planner;
        _crashLog = crashLog;
    }

    public string PrivacyNotice => RoutePlanner.PrivacyNotice;

    [ObservableProperty]
    public partial string Query { get; set; } = string.Empty;

    [ObservableProperty]
    public partial IReadOnlyList<PlaceResult> Results { get; private set; } = [];

    [ObservableProperty]
    public partial string Message { get; private set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsIdle))]
    public partial bool IsBusy { get; private set; }

    public bool IsIdle => !IsBusy;

    [RelayCommand]
    private Task SearchAsync() => RunAsync(async token =>
    {
        Results = [];
        var outcome = await _planner.SearchAsync(Query, token);
        token.ThrowIfCancellationRequested();
        Results = outcome.Results;
        Message = outcome.Message;
    });

    public Task SelectAsync(PlaceResult place) => RunAsync(async token =>
    {
        var outcome = await _planner.RouteToAsync(place, token);
        token.ThrowIfCancellationRequested();
        if (outcome.Success)
            await Shell.Current.GoToAsync("..");
        else
            Message = outcome.Error!;
    });

    /// <summary>Called when the page is left: a late answer must not change anything.</summary>
    public void Cancel()
    {
        _cancellation.Cancel();
        _cancellation = new CancellationTokenSource();
    }

    private async Task RunAsync(Func<CancellationToken, Task> action)
    {
        if (IsBusy)
            return;

        var token = _cancellation.Token;
        IsBusy = true;
        Message = string.Empty;
        try
        {
            await action(token);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
            _crashLog.Record(ex, "Route search");
            Message = "İşlem tamamlanamadı. Tekrar deneyin.";
        }
        finally
        {
            IsBusy = false;
        }
    }
}
