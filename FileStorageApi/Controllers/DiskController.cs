using FileStorageApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace FileStorageApi.Controllers;

[Route("api/disk")]
public class DiskController(DiskFileStorage storage, FileValidator validator)
    : FileStorageControllerBase(storage, validator);
