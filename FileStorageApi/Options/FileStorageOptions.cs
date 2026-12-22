using System.ComponentModel.DataAnnotations;

namespace FileStorageApi.Options;

public class FileStorageOptions
{
    public const string SectionName = "FileStorage";

    [Range(1, 1024 * 1024 * 1024)]
    public long MaxFileSizeBytes { get; set; }

    [Required, MinLength(1)]
    public string[] AllowedExtensions { get; set; } = [];

    [Required]
    public string DiskFolder { get; set; } = "";

    [Range(typeof(TimeSpan), "00:00:01", "1.00:00:00")]
    public TimeSpan CacheTtl { get; set; }

    public long MaxRequestBodyBytes => MaxFileSizeBytes * 5;
}
