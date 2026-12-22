using FileStorageApi.Options;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.Options;

namespace FileStorageApi.Services;

public record FileValidationResult(int? StatusCode, string? Error, string FileName, string ContentType);

public class FileValidator(IOptions<FileStorageOptions> options)
{
    private const int MaxNameLength = 255;

    private static readonly Dictionary<string, byte[]> Signatures = new(StringComparer.OrdinalIgnoreCase)
    {
        [".jpg"] = [0xFF, 0xD8, 0xFF],
        [".jpeg"] = [0xFF, 0xD8, 0xFF],
        [".png"] = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A],
        [".pdf"] = "%PDF-"u8.ToArray()
    };

    private static readonly FileExtensionContentTypeProvider ContentTypes = new();

    private readonly FileStorageOptions _options = options.Value;

    public async Task<FileValidationResult> ValidateAsync(IFormFile? file, CancellationToken ct)
    {
        if (file is null)
            return Fail(StatusCodes.Status400BadRequest, "ფაილი არ არის გადმოცემული. ველს უნდა ერქვას \"file\".");

        var name = file.FileName[(file.FileName.LastIndexOfAny(['/', '\\']) + 1)..].Trim();
        if (name.Length is 0 or > MaxNameLength)
            return Fail(StatusCodes.Status400BadRequest, "ფაილის სახელი ცარიელია ან ძალიან გრძელი.");

        if (file.Length == 0)
            return Fail(StatusCodes.Status400BadRequest, "ფაილი ცარიელია.");

        if (file.Length > _options.MaxFileSizeBytes)
            return Fail(StatusCodes.Status413PayloadTooLarge, $"ფაილი ძალიან დიდია. მაქსიმუმი: {_options.MaxFileSizeBytes} ბაიტი.");

        var extension = Path.GetExtension(name);
        if (!_options.AllowedExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase))
            return Fail(StatusCodes.Status415UnsupportedMediaType,
                $"ფორმატი დაუშვებელია. დაშვებულია: {string.Join(", ", _options.AllowedExtensions)}.");

        if (Signatures.TryGetValue(extension, out var signature) && !await StartsWithAsync(file, signature, ct))
            return Fail(StatusCodes.Status415UnsupportedMediaType, $"ფაილის შიგთავსი {extension} ფორმატს არ შეესაბამება.");

        if (!ContentTypes.TryGetContentType(name, out var contentType))
            contentType = "application/octet-stream";

        return new FileValidationResult(null, null, name, contentType);
    }

    private static FileValidationResult Fail(int statusCode, string error) => new(statusCode, error, "", "");

    private static async Task<bool> StartsWithAsync(IFormFile file, byte[] signature, CancellationToken ct)
    {
        var header = new byte[signature.Length];
        await using var stream = file.OpenReadStream();
        var read = await stream.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false, ct);
        return read == signature.Length && header.SequenceEqual(signature);
    }
}
