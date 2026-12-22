using FileStorageApi.Models;

namespace FileStorageApi.Services;

public interface IFileStorage
{
    Task<StoredFileInfo> SaveAsync(Stream content, string originalName, string contentType, CancellationToken ct);

    Task<(StoredFileInfo Info, Stream Content)?> OpenAsync(Guid id, CancellationToken ct);

    Task<IReadOnlyList<StoredFileInfo>> ListAsync(CancellationToken ct);

    Task<bool> DeleteAsync(Guid id, CancellationToken ct);
}
