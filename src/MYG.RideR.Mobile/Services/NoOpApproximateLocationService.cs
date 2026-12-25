using MYG.RideR.Application.Abstractions;

namespace MYG.RideR.Mobile.Services;

public sealed class NoOpApproximateLocationService : IApproximateLocationService
{
    public event Action<ApproximateLocation>? ApproximateLocationChanged
    {
        add { }
        remove { }
    }

    public bool Start() => false;

    public void Stop() { }
}
