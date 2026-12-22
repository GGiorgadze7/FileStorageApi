using FileStorageApi.Filters;
using FileStorageApi.Models;
using FileStorageApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace FileStorageApi.Controllers;

[ApiController]
public abstract class FileStorageControllerBase(IFileStorage storage, FileValidator validator) : ControllerBase
{
    [HttpPost("upload")]
    
    [Consumes("multipart/form-data")]
    [TypeFilter(typeof(UploadLimitFilter))]
    [ProducesResponseType(typeof(FileResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status413PayloadTooLarge)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status415UnsupportedMediaType)]
    public async Task<IActionResult> Upload(IFormFile? file, CancellationToken ct)
    {
        var validation = await validator.ValidateAsync(file, ct);
        if (validation.StatusCode is not null)
            return Problem(statusCode: validation.StatusCode, detail: validation.Error);

        await using var stream = file!.OpenReadStream();
        var info = await storage.SaveAsync(stream, validation.FileName, validation.ContentType, ct);

        var dto = ToDto(info);
        return Created(dto.DownloadUrl, dto);
    }

    [HttpGet("download/{id}")]
    
    [ProducesResponseType(typeof(FileStreamResult), StatusCodes.Status200OK, "application/octet-stream")]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> Download(Guid id, CancellationToken ct)
    {
        var found = await storage.OpenAsync(id, ct);
        if (found is null)
            return FileNotFoundProblem(id);

        var (info, content) = found.Value;

        Response.Headers.XContentTypeOptions = "nosniff";

        return File(content, info.ContentType, info.OriginalName);
    }

    [HttpGet("files")]
   
    public async Task<ActionResult<IEnumerable<FileResponseDto>>> GetFiles(CancellationToken ct)
    {
        var files = await storage.ListAsync(ct);
        return Ok(files.Select(ToDto));
    }

    [HttpDelete("files/{id}")]
    
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        return await storage.DeleteAsync(id, ct) ? NoContent() : FileNotFoundProblem(id);
    }

    private ObjectResult FileNotFoundProblem(Guid id) =>
        Problem(statusCode: StatusCodes.Status404NotFound, detail: $"ფაილი id-ით {id} ვერ მოიძებნა.");

    private FileResponseDto ToDto(StoredFileInfo info) => new()
    {
        Id = info.Id,
        OriginalName = info.OriginalName,
        Size = info.Size,
        ContentType = info.ContentType,
        UploadedAt = info.UploadedAt,
        ExpiresAt = info.ExpiresAt,
        DownloadUrl = Url.ActionLink(nameof(Download), values: new { id = info.Id })!
    };
}
