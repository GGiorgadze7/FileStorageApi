using System.Text.Encodings.Web;
using System.Text.Unicode;
using FileStorageApi.Options;
using FileStorageApi.Services;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOptions<FileStorageOptions>()
    .BindConfiguration(FileStorageOptions.SectionName)
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddOptions<FormOptions>()
    .Configure<IOptions<FileStorageOptions>>((form, storage) =>
        form.MultipartBodyLengthLimit = storage.Value.MaxRequestBodyBytes);

builder.Services.AddMemoryCache();
builder.Services.AddSingleton<FileValidator>();
builder.Services.AddSingleton<DiskFileStorage>();
builder.Services.AddSingleton<CacheFileStorage>();

builder.Services.AddControllers()
    .AddJsonOptions(o =>
        o.JsonSerializerOptions.Encoder = JavaScriptEncoder.Create(UnicodeRanges.All));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(o =>
{
    o.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "File Storage API",
        Version = "v1",
        
    });
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapControllers();

app.Run();
