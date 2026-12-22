using System.Text.Json;
using FileStorageApi.Models;
using FileStorageApi.Options;
using Microsoft.Extensions.Options;

namespace FileStorageApi.Services;

public class DiskFileStorage : IFileStorage
{
    private readonly string _root;

    public DiskFileStorage(IOptions<FileStorageOptions> options, IWebHostEnvironment env)
    {
        _root = Path.GetFullPath(options.Value.DiskFolder, env.ContentRootPath);
        Directory.CreateDirectory(_root);
    }

    public async Task<StoredFileInfo> SaveAsync(Stream content, string originalName, string contentType, CancellationToken ct)
    {
        var id = Guid.NewGuid();
        var dataPath = GetSafePath($"{id}.bin");
        var infoPath = GetSafePath($"{id}.json");
        var tempPath = GetSafePath($"{id}.tmp");

        try
        {
            long size;
            await using (var file = new FileStream(dataPath, FileMode.CreateNew, FileAccess.Write))
            {
                await content.CopyToAsync(file, ct);
                size = file.Length;
            }

            var info = new StoredFileInfo(id, originalName, contentType, size, DateTimeOffset.UtcNow, ExpiresAt: null);

            await File.WriteAllTextAsync(tempPath, JsonSerializer.Serialize(info), ct);
            File.Move(tempPath, infoPath);
            return info;
        }
        catch
        {
            File.Delete(tempPath);
            File.Delete(dataPath);
            throw;
        }
    }

    public async Task<(StoredFileInfo Info, Stream Content)?> OpenAsync(Guid id, CancellationToken ct)
    {
        var info = await ReadInfoAsync(GetSafePath($"{id}.json"), ct);
        if (info is null)
            return null;

        try
        {
            var stream = new FileStream(GetSafePath($"{id}.bin"), FileMode.Open, FileAccess.Read,
                FileShare.Read | FileShare.Delete, bufferSize: 4096, useAsync: true);
            return (info, stream);
        }
        catch (FileNotFoundException)
        {
            return null;
        }
    }

    public async Task<IReadOnlyList<StoredFileInfo>> ListAsync(CancellationToken ct)
    {
        var result = new List<StoredFileInfo>();
        foreach (var path in Directory.EnumerateFiles(_root, "*.json"))
        {
            var info = await ReadInfoAsync(path, ct);
            if (info is not null)
                result.Add(info);
        }
        return result.OrderByDescending(f => f.UploadedAt).ToList();
    }

    public Task<bool> DeleteAsync(Guid id, CancellationToken ct)
    {
        var infoPath = GetSafePath($"{id}.json");
        if (!File.Exists(infoPath))
            return Task.FromResult(false);

        File.Delete(infoPath);
        File.Delete(GetSafePath($"{id}.bin"));
        return Task.FromResult(true);
    }

    private string GetSafePath(string fileName)
    {
        var fullPath = Path.GetFullPath(Path.Combine(_root, fileName));
        var rootWithSeparator = Path.TrimEndingDirectorySeparator(_root) + Path.DirectorySeparatorChar;

        if (!fullPath.StartsWith(rootWithSeparator, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("გზა საცავის საქაღალდის გარეთ გადის.");

        return fullPath;
    }

    private static async Task<StoredFileInfo?> ReadInfoAsync(string path, CancellationToken ct)
    {
        try
        {
            return JsonSerializer.Deserialize<StoredFileInfo>(await File.ReadAllTextAsync(path, ct));
        }
        catch (Exception ex) when (ex is FileNotFoundException or JsonException)
        {
            return null;
        }
    }
}
