using EduPlan.Tests.Helpers;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;

namespace EduPlan.Tests.Services;

public class FileStorageServiceTests : IDisposable
{
    private readonly string _temporaryDirectory;
    private readonly FileStorageService _service;

    public FileStorageServiceTests()
    {
        _temporaryDirectory = Path.Combine(
            Path.GetTempPath(),
            "EduPlanTests",
            Guid.NewGuid().ToString("N"));

        Directory.CreateDirectory(_temporaryDirectory);

        var environment = new TestWebHostEnvironment
        {
            ContentRootPath = _temporaryDirectory,
            WebRootPath = Path.Combine(
                _temporaryDirectory,
                "wwwroot")
        };

        Directory.CreateDirectory(environment.WebRootPath);

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["FileUpload:MaxFileSizeBytes"] =
                        "12582912"
                })
            .Build();

        _service = new FileStorageService(
            environment,
            configuration);
    }

    [Fact]
    public async Task SaveMaterialAsync_ShouldSaveValidPdf()
    {
        await using var stream = new MemoryStream(
            new byte[]
            {
                0x25, 0x50, 0x44, 0x46,
                0x2D, 0x31, 0x2E, 0x37
            });

        var file = new FormFile(
            stream,
            0,
            stream.Length,
            "file",
            "planificate.pdf")
        {
            Headers = new HeaderDictionary(),
            ContentType = "application/pdf"
        };

        var result = await _service
            .SaveMaterialAsync(file);

        result.OriginalFileName
            .Should()
            .Be("planificate.pdf");

        result.RelativePath
            .Should()
            .StartWith("Uploads/Materials/");

        result.RelativePath
            .Should()
            .NotContain("planification.pdf");

        result.ContentType
            .Should()
            .Be("application/pdf");

        _service.FileExists(result.RelativePath)
            .Should()
            .BeTrue();
    }

    [Fact]
    public async Task SaveMaterialAsync_ShouldRejectExecutableFile()
    {
        await using var stream = new MemoryStream(
            new byte[]
            {
                0x4D, 0x5A, 0x90, 0x00
            });

        var file = new FormFile(
            stream,
            0,
            stream.Length,
            "file",
            "malware.exe");

        var action = () => _service
            .SaveMaterialAsync(file);

        await action.Should()
            .ThrowAsync<InvalidOperationException>()
            .WithMessage("*not allowed*");
    }

    [Fact]
    public async Task SaveMaterialAsync_ShouldRejectOversizedFile()
    {
        await using var stream = new MemoryStream(
            new byte[13 * 1024 * 1024]);

        var file = new FormFile(
            stream,
            0,
            stream.Length,
            "file",
            "large.pdf");

        var action = () => _service
            .SaveMaterialAsync(file);

        await action.Should()
            .ThrowAsync<InvalidOperationException>()
            .WithMessage("*12 MB*");
    }

    [Fact]
    public void GetAbsolutePath_ShouldRejectPathTraversal()
    {
        var action = () => _service.GetAbsolutePath(
            "Uploads/Materials/../../appsettings.json");

        action.Should()
            .Throw<UnauthorizedAccessException>();
    }

    [Fact]
    public async Task DeleteMaterialAsync_ShouldDeleteSavedFile()
    {
        await using var stream = new MemoryStream(
            new byte[]
            {
                0x25, 0x50, 0x44, 0x46,
                0x2D, 0x31, 0x2E, 0x37
            });

        var file = new FormFile(
            stream,
            0,
            stream.Length,
            "file",
            "delete-me.pdf")
        {
            Headers = new HeaderDictionary(),
            ContentType = "application/pdf"
        };

        var storedFile = await _service
            .SaveMaterialAsync(file);

        var deleted = await _service
            .DeleteMaterialAsync(
                storedFile.RelativePath);

        deleted.Should().BeTrue();

        _service.FileExists(
            storedFile.RelativePath)
            .Should()
            .BeFalse();
    }

    [Fact]
    public async Task SaveMaterialAsync_ShouldRejectPdfWithInvalidSignature()
    {
        await using var stream = new MemoryStream(
            new byte[]
            {
                0x01, 0x02, 0x03, 0x04
            });

        var file = new FormFile(
            stream,
            0,
            stream.Length,
            "file",
            "fake.pdf")
        {
            Headers = new HeaderDictionary(),
            ContentType = "application/pdf"
        };

        var action = () => _service
            .SaveMaterialAsync(file);

        await action.Should()
            .ThrowAsync<InvalidOperationException>()
            .WithMessage("*does not match*");
    }

    public void Dispose()
    {
        if (Directory.Exists(_temporaryDirectory))
        {
            Directory.Delete(
                _temporaryDirectory,
                recursive: true);
        }
    }
}