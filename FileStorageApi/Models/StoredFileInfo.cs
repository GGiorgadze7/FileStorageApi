namespace FileStorageApi.Models;

public record StoredFileInfo(
    Guid Id,
    string OriginalName,
    string ContentType,
    long Size,
    DateTimeOffset UploadedAt,
    DateTimeOffset? ExpiresAt);
