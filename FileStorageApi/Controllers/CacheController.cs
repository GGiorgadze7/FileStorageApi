using FileStorageApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace FileStorageApi.Controllers;

[Route("api/cache")]
public class CacheController(CacheFileStorage storage, FileValidator validator)
    : FileStorageControllerBase(storage, validator);
