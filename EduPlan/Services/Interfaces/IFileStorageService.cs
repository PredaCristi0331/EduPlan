using Microsoft.AspNetCore.Http;

namespace EduPlan.Services.Interfaces;

public interface IFileStorageService
{
    Task<StoredFileResult> SaveMaterialAsync(IFormFile file);

    Task<bool> DeleteMaterialAsync(string? relativePath);

    string GetAbsolutePath(string relativePath);

    bool FileExists(string relativePath);

    string GetContentType(string fileName);
}

public sealed class StoredFileResult
{
    public string OriginalFileName { get; init; } = string.Empty;

    public string StoredFileName { get; init; } = string.Empty;

    public string RelativePath { get; init; } = string.Empty;

    public string Extension { get; init; } = string.Empty;

    public long Size { get; init; }

    public string ContentType { get; init; } =
        "application/octet-stream";
}