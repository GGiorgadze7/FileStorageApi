using System.Collections.Concurrent;
using FileStorageApi.Models;
using FileStorageApi.Options;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;

namespace FileStorageApi.Services;

public class CacheFileStorage(IMemoryCache cache, IOptions<FileStorageOptions> options) : IFileStorage
{
    private record CachedFile(StoredFileInfo Info, byte[] Content);

    private readonly TimeSpan _ttl = options.Value.CacheTtl;

    private readonly ConcurrentDictionary<Guid, byte> _ids = new();

    public async Task<StoredFileInfo> SaveAsync(Stream content, string originalName, string contentType, CancellationToken ct)
    {
        using var memory = new MemoryStream();
        await content.CopyToAsync(memory, ct);
        var bytes = memory.ToArray();

        var id = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        var info = new StoredFileInfo(id, originalName, contentType, bytes.Length, now, now + _ttl);

        var timer = new CancellationTokenSource(_ttl);
        var entryOptions = new MemoryCacheEntryOptions()
            .SetAbsoluteExpiration(_ttl)
            .AddExpirationToken(new CancellationChangeToken(timer.Token))
            .RegisterPostEvictionCallback((_, _, _, _) =>
            {
                _ids.TryRemove(id, out _);
                timer.Dispose();
            });

        _ids[id] = 0;
        cache.Set(id, new CachedFile(info, bytes), entryOptions);
        return info;
    }

    public Task<(StoredFileInfo Info, Stream Content)?> OpenAsync(Guid id, CancellationToken ct)
    {
        (StoredFileInfo, Stream)? result = null;
        if (cache.TryGetValue(id, out CachedFile? file))
            result = (file!.Info, new MemoryStream(file.Content, writable: false));

        return Task.FromResult(result);
    }

    public Task<IReadOnlyList<StoredFileInfo>> ListAsync(CancellationToken ct)
    {
        var result = new List<StoredFileInfo>();
        foreach (var id in _ids.Keys)
        {
            if (cache.TryGetValue(id, out CachedFile? file))
                result.Add(file!.Info);
        }
        return Task.FromResult<IReadOnlyList<StoredFileInfo>>(
            result.OrderByDescending(f => f.UploadedAt).ToList());
    }

    public Task<bool> DeleteAsync(Guid id, CancellationToken ct)
    {
        if (!cache.TryGetValue(id, out _))
            return Task.FromResult(false);

        cache.Remove(id);
        _ids.TryRemove(id, out _);
        return Task.FromResult(true);
    }
}
