using EduPlan.Services.Interfaces;
using Microsoft.AspNetCore.Http;

namespace EduPlan.Services;

public class FileStorageService : IFileStorageService
{
    private readonly IWebHostEnvironment _environment;
    private readonly IConfiguration _configuration;

    private static readonly HashSet<string>
        AllowedExtensions =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ".pdf",
            ".doc",
            ".docx",
            ".xls",
            ".xlsx"
        };

    private const long DefaultMaxFileSize =
        12L * 1024L * 1024L;

    public FileStorageService(
        IWebHostEnvironment environment,
        IConfiguration configuration)
    {
        _environment = environment;
        _configuration = configuration;
    }

    public async Task<StoredFileResult> SaveMaterialAsync(
        IFormFile file)
    {
        if (file is null || file.Length == 0)
        {
            throw new ArgumentException(
                "The file is empty or missing.");
        }

        var maxFileSize =
            _configuration.GetValue<long?>(
                "FileUpload:MaxFileSizeBytes")
            ?? DefaultMaxFileSize;

        if (file.Length > maxFileSize)
        {
            var maxMegabytes = Math.Floor(
                maxFileSize / 1024d / 1024d);

            throw new InvalidOperationException(
                $"The file cannot be larger than " +
                $"{maxMegabytes:0} MB.");
        }

        var originalFileName = Path.GetFileName(
            file.FileName);

        if (string.IsNullOrWhiteSpace(originalFileName))
        {
            throw new InvalidOperationException(
                "The file name is invalid.");
        }

        var extension = Path
            .GetExtension(originalFileName)
            .ToLowerInvariant();

        if (!AllowedExtensions.Contains(extension))
        {
            throw new InvalidOperationException(
                "This file type is not allowed. " +
                "Allowed types: PDF, DOC, DOCX, XLS and XLSX.");
        }

        ValidateContentType(file, extension);

        await ValidateFileSignatureAsync(
            file,
            extension);

        var uploadDirectory = Path.Combine(
            _environment.ContentRootPath,
            "Uploads",
            "Materials");

        Directory.CreateDirectory(uploadDirectory);

        var storedFileName =
            $"{Guid.NewGuid():N}{extension}";

        var absolutePath = Path.Combine(
            uploadDirectory,
            storedFileName);

        await using var fileStream = new FileStream(
            absolutePath,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None,
            bufferSize: 81920,
            useAsync: true);

        await file.CopyToAsync(fileStream);

        var relativePath = Path.Combine(
                "Uploads",
                "Materials",
                storedFileName)
            .Replace("\\", "/");

        return new StoredFileResult
        {
            OriginalFileName = originalFileName,
            StoredFileName = storedFileName,
            RelativePath = relativePath,
            Extension = extension,
            Size = file.Length,
            ContentType = GetContentType(extension)
        };
    }

    public async Task<bool> DeleteMaterialAsync(
        string? relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath))
        {
            return false;
        }

        var absolutePath = GetAbsolutePath(relativePath);

        if (!File.Exists(absolutePath))
        {
            return false;
        }

        await Task.Run(() =>
        {
            File.Delete(absolutePath);
        });

        return true;
    }

    public string GetAbsolutePath(string relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath))
        {
            throw new ArgumentException(
                "The file path is required.");
        }

        var normalizedRelativePath = relativePath
            .Replace(
                '/',
                Path.DirectorySeparatorChar)
            .TrimStart(
                Path.DirectorySeparatorChar,
                Path.AltDirectorySeparatorChar);

        var uploadRoot = Path.GetFullPath(
            Path.Combine(
                _environment.ContentRootPath,
                "Uploads",
                "Materials"));

        var requestedPath = Path.GetFullPath(
            Path.Combine(
                _environment.ContentRootPath,
                normalizedRelativePath));

        var relativeToUploadRoot = Path.GetRelativePath(
            uploadRoot,
            requestedPath);

        var isOutsideUploadDirectory =
            relativeToUploadRoot == ".." ||
            relativeToUploadRoot.StartsWith(
                ".." + Path.DirectorySeparatorChar,
                StringComparison.Ordinal) ||
            Path.IsPathRooted(relativeToUploadRoot);

        if (isOutsideUploadDirectory)
        {
            throw new UnauthorizedAccessException(
                "Access to this file path is not allowed.");
        }

        return requestedPath;
    }

    public bool FileExists(string relativePath)
    {
        var absolutePath = GetAbsolutePath(relativePath);

        return File.Exists(absolutePath);
    }

    public string GetContentType(string fileName)
    {
        var extension = Path
            .GetExtension(fileName)
            .ToLowerInvariant();

        return extension switch
        {
            ".pdf" => "application/pdf",

            ".doc" => "application/msword",

            ".docx" =>
                "application/vnd.openxmlformats-" +
                "officedocument.wordprocessingml.document",

            ".xls" => "application/vnd.ms-excel",

            ".xlsx" =>
                "application/vnd.openxmlformats-" +
                "officedocument.spreadsheetml.sheet",

            _ => "application/octet-stream"
        };
    }

    private static void ValidateContentType(
        IFormFile file,
        string extension)
    {
        if (string.IsNullOrWhiteSpace(file.ContentType))
        {
            return;
        }

        var contentType = file.ContentType
            .Split(';')[0]
            .Trim()
            .ToLowerInvariant();

        if (contentType == "application/octet-stream")
        {
            return;
        }

        var allowedContentTypes = extension switch
        {
            ".pdf" => new[]
            {
                "application/pdf"
            },

            ".doc" => new[]
            {
                "application/msword"
            },

            ".docx" => new[]
            {
                "application/vnd.openxmlformats-" +
                "officedocument.wordprocessingml.document"
            },

            ".xls" => new[]
            {
                "application/vnd.ms-excel"
            },

            ".xlsx" => new[]
            {
                "application/vnd.openxmlformats-" +
                "officedocument.spreadsheetml.sheet"
            },

            _ => Array.Empty<string>()
        };

        if (!allowedContentTypes.Contains(
                contentType,
                StringComparer.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "The file content type does not match " +
                "the file extension.");
        }
    }

    private static async Task ValidateFileSignatureAsync(
        IFormFile file,
        string extension)
    {
        await using var stream = file.OpenReadStream();

        var header = new byte[8];

        var bytesRead = await stream.ReadAsync(header);

        if (bytesRead < 4)
        {
            throw new InvalidOperationException(
                "The file content is invalid.");
        }

        var isValid = extension switch
        {
            ".pdf" => StartsWith(
                header,
                bytesRead,
                new byte[]
                {
                    0x25, 0x50, 0x44, 0x46
                }),

            ".doc" or ".xls" => StartsWith(
                header,
                bytesRead,
                new byte[]
                {
                    0xD0, 0xCF, 0x11, 0xE0,
                    0xA1, 0xB1, 0x1A, 0xE1
                }),

            ".docx" or ".xlsx" => StartsWith(
                header,
                bytesRead,
                new byte[]
                {
                    0x50, 0x4B, 0x03, 0x04
                }),

            _ => false
        };

        if (!isValid)
        {
            throw new InvalidOperationException(
                "The file content does not match " +
                "its extension.");
        }
    }

    private static bool StartsWith(
        byte[] source,
        int sourceLength,
        byte[] prefix)
    {
        if (sourceLength < prefix.Length)
        {
            return false;
        }

        for (var index = 0;
             index < prefix.Length;
             index++)
        {
            if (source[index] != prefix[index])
            {
                return false;
            }
        }

        return true;
    }
}