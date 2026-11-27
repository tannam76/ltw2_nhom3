using CourseManagement.Models;
using CourseManagement.Repositories;
using static CourseManagement.DTOs.File.FileUploadDbDto;

namespace CourseManagement.Services;

public class FileService(IFileRepository fileRepository) : IFileService
{
    private const long MaxFileSizeBytes = 25 * 1024 * 1024;
    private const long MaxBatchSizeBytes = 50 * 1024 * 1024;

    private static readonly IReadOnlyDictionary<string, string[]> AllowedFileTypes =
        new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            [".pdf"] = ["application/pdf"],
            [".png"] = ["image/png"],
            [".jpg"] = ["image/jpeg"],
            [".jpeg"] = ["image/jpeg"],
            [".webp"] = ["image/webp"],
            [".mp4"] = ["video/mp4"],
            [".webm"] = ["video/webm"],
            [".zip"] = ["application/zip", "application/x-zip-compressed"],
            [".txt"] = ["text/plain"]
        };

    public async Task<FileResponseDto> UploadFileAsync(
        IFormFile file,
        CancellationToken cancellationToken = default)
    {
        var storedFile = await ToStoredFileAsync(file, cancellationToken);
        var createdFile = await fileRepository.AddAsync(storedFile, cancellationToken);
        return ToResponse(createdFile);
    }

    public async Task<IReadOnlyList<FileResponseDto>> UploadFilesAsync(
        IReadOnlyCollection<IFormFile> files,
        CancellationToken cancellationToken = default)
    {
        if (files.Count == 0)
            throw new ArgumentException("Chọn ít nhất một file.", nameof(files));

        long totalSize = 0;
        foreach (var file in files)
        {
            ValidateFileMetadata(file);
            totalSize = checked(totalSize + file.Length);
            if (totalSize > MaxBatchSizeBytes)
                throw new ArgumentException($"Tổng dung lượng không được vượt quá {MaxBatchSizeBytes / (1024 * 1024)} MB.", nameof(files));
        }

        var storedFiles = new List<StoredFile>(files.Count);
        foreach (var file in files)
        {
            storedFiles.Add(await ToStoredFileAsync(file, cancellationToken));
        }

        var createdFiles = await fileRepository.AddRangeAsync(storedFiles, cancellationToken);
        return createdFiles.Select(ToResponse).ToList();
    }

    public async Task<FileDownloadDto?> GetFileForDownloadAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var file = await fileRepository.GetByIdAsync(id, cancellationToken);
        if (file is null) return null;

        return new FileDownloadDto
        {
            Content = file.Content,
            ContentType = file.ContentType,
            FileName = file.FileName
        };
    }

    private static string ValidateFileMetadata(IFormFile? file)
    {
        if (file is null || file.Length == 0)
            throw new ArgumentException("File không hợp lệ hoặc rỗng.");

        if (file.Length > MaxFileSizeBytes)
            throw new ArgumentException($"File '{file.FileName}' vượt quá giới hạn {MaxFileSizeBytes / (1024 * 1024)} MB.");

        var extension = Path.GetExtension(file.FileName);
        if (string.IsNullOrWhiteSpace(extension) ||
            !AllowedFileTypes.TryGetValue(extension, out var allowedMimes))
        {
            throw new ArgumentException($"Định dạng file '{extension}' không được hỗ trợ.");
        }

        var normalizedMime = file.ContentType?.Split(';')[0].Trim() ?? string.Empty;
        if (!allowedMimes.Contains(normalizedMime, StringComparer.OrdinalIgnoreCase))
            throw new ArgumentException($"Kiểu MIME '{normalizedMime}' không khớp với phần mở rộng '{extension}'.");

        return allowedMimes[0];
    }

    private static async Task<StoredFile> ToStoredFileAsync(
        IFormFile file,
        CancellationToken cancellationToken)
    {
        var contentType = ValidateFileMetadata(file);

        await using var memoryStream = new MemoryStream();
        await using var inputStream = file.OpenReadStream();

        var buffer = new byte[81920];
        int bytesRead;
        while ((bytesRead = await inputStream.ReadAsync(buffer, cancellationToken)) > 0)
        {
            if (memoryStream.Length + bytesRead > MaxFileSizeBytes)
                throw new ArgumentException($"File '{file.FileName}' vượt quá giới hạn {MaxFileSizeBytes / (1024 * 1024)} MB.");

            await memoryStream.WriteAsync(buffer.AsMemory(0, bytesRead), cancellationToken);
        }

        ValidateFileSignature(file.FileName, contentType, memoryStream.GetBuffer().AsSpan(0, (int)memoryStream.Length));

        var safeName = Path.GetFileName(file.FileName.Replace('\\', '/'));
        return new StoredFile
        {
            FileName = safeName,
            ContentType = contentType,
            Content = memoryStream.ToArray(),
            Length = memoryStream.Length,
            UploadedAt = DateTime.UtcNow
        };
    }

    private static void ValidateFileSignature(string fileName, string contentType, ReadOnlySpan<byte> content)
    {
        var isValid = contentType switch
        {
            "application/pdf" => content.StartsWith("%PDF-"u8),
            "image/png" => content.StartsWith(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }),
            "image/jpeg" => content.StartsWith(new byte[] { 0xFF, 0xD8, 0xFF }),
            "image/webp" => content.Length >= 12 && content[..4].SequenceEqual("RIFF"u8) && content.Slice(8, 4).SequenceEqual("WEBP"u8),
            "application/zip" => content.StartsWith(new byte[] { 0x50, 0x4B }),
            "video/mp4" => content.Length >= 8 && content.Slice(4, 4).SequenceEqual("ftyp"u8),
            "video/webm" => content.StartsWith(new byte[] { 0x1A, 0x45, 0xDF, 0xA3 }),
            "text/plain" => true,
            _ => false
        };

        if (!isValid)
            throw new ArgumentException($"Nội dung file '{fileName}' không khớp với định dạng khai báo.");
    }

    private static FileResponseDto ToResponse(StoredFile file) => new()
    {
        Id = file.Id,
        FileName = file.FileName,
        Size = file.Length,
        UploadedAt = file.UploadedAt
    };
}
