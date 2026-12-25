using System.Security.Cryptography;
using System.Text;
using MYG.RideR.Application.Abstractions;

namespace MYG.RideR.Infrastructure.Maps;

public sealed record CachedTile(byte[] Data, DateTimeOffset ExpiresAt);

/// <summary>
/// One file per tile: magic, expiry, length, payload. The file's last write time is its last use;
/// past the size limit the least recently used files go first. IO errors are treated as cache misses.
/// </summary>
public sealed class DiskTileCache : IMapTileCache
{
    public const long DefaultMaxBytes = 300L * 1024 * 1024;

    private const int Magic = 0x3154594D; // "MYT1"
    private const int HeaderSize = sizeof(int) + sizeof(long) + sizeof(int);
    private const string Extension = ".tile";
    private const string TempExtension = ".tmp";

    private readonly string _directory;
    private readonly long _maxBytes;
    private readonly TimeProvider _time;
    private readonly object _gate = new();
    private long? _size;

    public DiskTileCache(string directory, long maxBytes = DefaultMaxBytes, TimeProvider? time = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);

        _directory = directory;
        _maxBytes = maxBytes;
        _time = time ?? TimeProvider.System;
    }

    public CachedTile? TryRead(string key)
    {
        var path = PathFor(key);
        lock (_gate)
        {
            try
            {
                if (!File.Exists(path))
                    return null;

                var bytes = File.ReadAllBytes(path);
                if (bytes.Length <= HeaderSize
                    || BitConverter.ToInt32(bytes, 0) != Magic
                    || BitConverter.ToInt32(bytes, sizeof(int) + sizeof(long)) != bytes.Length - HeaderSize)
                {
                    Delete(path);
                    return null;
                }

                var ticks = BitConverter.ToInt64(bytes, sizeof(int));
                if (ticks < 0 || ticks > DateTimeOffset.MaxValue.Ticks)
                {
                    Delete(path);
                    return null;
                }

                File.SetLastWriteTimeUtc(path, _time.GetUtcNow().UtcDateTime);
                return new CachedTile(bytes[HeaderSize..], new DateTimeOffset(ticks, TimeSpan.Zero));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return null;
            }
        }
    }

    public void Write(string key, byte[] data, DateTimeOffset expiresAt)
    {
        if (data.Length == 0)
            return;

        var path = PathFor(key);
        lock (_gate)
        {
            var temp = path + TempExtension;
            try
            {
                Directory.CreateDirectory(_directory);
                _size ??= Measure();

                using (var writer = new BinaryWriter(File.Create(temp)))
                {
                    writer.Write(Magic);
                    writer.Write(expiresAt.UtcTicks);
                    writer.Write(data.Length);
                    writer.Write(data);
                }

                var previous = File.Exists(path) ? new FileInfo(path).Length : 0;
                File.Move(temp, path, overwrite: true);
                File.SetLastWriteTimeUtc(path, _time.GetUtcNow().UtcDateTime);
                _size += HeaderSize + data.Length - previous;

                if (_size > _maxBytes)
                    Trim();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Disk full or directory removed by the system: the tile is simply not cached.
                Delete(temp);
                _size = null;
            }
        }
    }

    public long GetSizeBytes()
    {
        lock (_gate)
        {
            try
            {
                _size = Measure();
                return _size.Value;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return 0;
            }
        }
    }

    public void Clear()
    {
        lock (_gate)
        {
            try
            {
                foreach (var file in Files())
                    Delete(file.FullName);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Whatever is left shows up in the reported size.
            }

            _size = null;
        }
    }

    // Trims a bit below the limit so that not every following write has to scan the directory.
    private void Trim()
    {
        var files = Files().OrderBy(f => f.LastWriteTimeUtc).ToList();
        var size = files.Sum(f => f.Length);
        var target = _maxBytes - _maxBytes / 10;

        foreach (var file in files)
        {
            if (size <= target)
                break;

            var length = file.Length;
            if (Delete(file.FullName))
                size -= length;
        }

        _size = size;
    }

    private long Measure() => Files().Sum(f => f.Length);

    // Only the cache's own files (including temp files left by a killed process).
    private IEnumerable<FileInfo> Files()
    {
        var directory = new DirectoryInfo(_directory);
        return directory.Exists
            ? directory.EnumerateFiles().Where(f => f.Extension is Extension or TempExtension)
            : [];
    }

    private static bool Delete(string path)
    {
        try
        {
            File.Delete(path);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private string PathFor(string key) =>
        Path.Combine(_directory, Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(key))) + Extension);
}
