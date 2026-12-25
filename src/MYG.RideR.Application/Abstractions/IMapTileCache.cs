namespace MYG.RideR.Application.Abstractions;

/// <summary>On-disk cache of map tiles that have been shown on screen.</summary>
public interface IMapTileCache
{
    long GetSizeBytes();

    void Clear();
}
