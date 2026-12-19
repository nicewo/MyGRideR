using System.Text;
using MYG.RideR.Application.Export;
using MYG.RideR.Core.Domain;

namespace MYG.RideR.Mobile.Services;

/// <summary>Writes trips to a GPX file in the cache folder and opens the system share sheet.</summary>
public static class GpxShare
{
    public static async Task ShareAsync(IReadOnlyList<Trip> trips, string fileName, string title, TimeProvider timeProvider)
    {
        var tracks = trips
            .OrderBy(t => t.StartedAt)
            .Select(t => new GpxTrack(GpxWriter.TrackName(t.StartedAt.ToLocalTime()), t.Route.Samples))
            .ToList();
        var path = Path.Combine(FileSystem.CacheDirectory, fileName);

        await Task.Run(() =>
        {
            using var stream = File.Create(path);
            using var writer = new StreamWriter(stream, new UTF8Encoding(false));
            GpxWriter.Write(writer, tracks, timeProvider.GetUtcNow());
        });

        await Share.Default.RequestAsync(new ShareFileRequest
        {
            Title = title,
            File = new ShareFile(path, "application/gpx+xml")
        });
    }

    public static Task ShowErrorAsync(Exception ex)
    {
        System.Diagnostics.Debug.WriteLine(ex);
        return Shell.Current?.CurrentPage is { } page
            ? page.DisplayAlertAsync("GPX", "Dışa aktarılamadı: " + ex.Message, "Tamam")
            : Task.CompletedTask;
    }
}
