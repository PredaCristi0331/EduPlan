using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;

namespace EduPlan.Tests.Helpers;

public sealed class TestWebHostEnvironment
    : IWebHostEnvironment
{
    public string EnvironmentName { get; set; }
        = Environments.Development;

    public string ApplicationName { get; set; }
        = "EduPlan.Tests";

    public string WebRootPath { get; set; }
        = string.Empty;

    public IFileProvider WebRootFileProvider { get; set; }
        = new NullFileProvider();

    public string ContentRootPath { get; set; }
        = string.Empty;

    public IFileProvider ContentRootFileProvider { get; set; }
        = new NullFileProvider();
}