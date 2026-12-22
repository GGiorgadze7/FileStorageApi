namespace FileStorageApi.Models;

public class FileResponseDto
{
    public Guid Id { get; set; }

    public string OriginalName { get; set; } = "";

    public long Size { get; set; }

    public string ContentType { get; set; } = "";

    public DateTimeOffset UploadedAt { get; set; }

    public DateTimeOffset? ExpiresAt { get; set; }

    public string DownloadUrl { get; set; } = "";
}
