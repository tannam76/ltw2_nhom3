using CourseManagement.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using static CourseManagement.DTOs.File.FileUploadDbDto;

namespace CourseManagement.Controllers;

[Route("api/[controller]")]
[ApiController]
public class FilesController(IFileService fileService) : ControllerBase
{
    [Authorize]
    [HttpPost("upload")]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<FileResponseDto>> Upload(
        [FromForm] UploadFileDto dto,
        CancellationToken cancellationToken)
    {
        var result = await fileService.UploadFileAsync(dto.File, cancellationToken);
        return Ok(new
        {
            result.Id,
            result.FileName,
            result.Size,
            result.UploadedAt,
            viewUrl = $"/api/files/{result.Id}/view",
            downloadUrl = $"/api/files/{result.Id}/download"
        });
    }

    [Authorize]
    [HttpPost("upload-batch")]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<IReadOnlyList<FileResponseDto>>> UploadBatch(
        [FromForm] UploadFilesDto dto,
        CancellationToken cancellationToken)
    {
        var results = await fileService.UploadFilesAsync(dto.Files, cancellationToken);
        return Ok(results);
    }

    [HttpGet("{id:int}/download")]
    public async Task<IActionResult> Download(int id, CancellationToken cancellationToken)
    {
        var fileDto = await fileService.GetFileForDownloadAsync(id, cancellationToken);
        if (fileDto is null)
            return NotFound(new { message = $"Không tìm thấy file với Id = {id}." });

        return File(fileDto.Content, fileDto.ContentType, fileDto.FileName);
    }

    [HttpGet("{id:int}/view")]
    public async Task<IActionResult> ViewFile(int id, CancellationToken cancellationToken)
    {
        var fileDto = await fileService.GetFileForDownloadAsync(id, cancellationToken);
        if (fileDto is null)
            return NotFound(new { message = $"Không tìm thấy file với Id = {id}." });

        return File(fileDto.Content, fileDto.ContentType);
    }
}
