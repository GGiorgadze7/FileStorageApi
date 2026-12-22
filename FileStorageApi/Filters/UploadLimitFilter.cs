using FileStorageApi.Options;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Options;

namespace FileStorageApi.Filters;

public class UploadLimitFilter(IOptions<FileStorageOptions> options) : IAsyncResourceFilter
{
    public async Task OnResourceExecutionAsync(ResourceExecutingContext context, ResourceExecutionDelegate next)
    {
        var http = context.HttpContext;

        var sizeFeature = http.Features.Get<IHttpMaxRequestBodySizeFeature>();
        if (sizeFeature is { IsReadOnly: false })
            sizeFeature.MaxRequestBodySize = options.Value.MaxRequestBodyBytes;

        if (http.Request.HasFormContentType)
        {
            try
            {
                await http.Request.ReadFormAsync(http.RequestAborted);
            }
            catch (BadHttpRequestException ex) when (ex.StatusCode == StatusCodes.Status413PayloadTooLarge)
            {
                context.Result = Error(ex.StatusCode, "მოთხოვნა ძალიან დიდია.");
                return;
            }
            catch (Exception ex) when (ex is InvalidDataException or IOException && !http.RequestAborted.IsCancellationRequested)
            {
                context.Result = Error(StatusCodes.Status400BadRequest, "multipart/form-data მოთხოვნა არასწორია.");
                return;
            }
        }

        await next();
    }

    private static ObjectResult Error(int statusCode, string detail) =>
        new(new ProblemDetails { Status = statusCode, Detail = detail }) { StatusCode = statusCode };
}
