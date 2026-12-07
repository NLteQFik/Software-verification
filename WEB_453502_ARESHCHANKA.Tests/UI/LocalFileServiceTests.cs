using Microsoft.AspNetCore.Hosting;
using NSubstitute;
using WEB_453502_ARESHCHANKA.UI.Services.FileService;
using WEB_453502_ARESHCHANKA.Tests.TestInfrastructure;

namespace WEB_453502_ARESHCHANKA.Tests.UI;

public sealed class LocalFileServiceTests : IDisposable
{
    private readonly string _webRoot;
    private readonly LocalFileService _service;

    public LocalFileServiceTests()
    {
        _webRoot = Path.Combine(Path.GetTempPath(), $"bookstore-ui-files-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_webRoot);

        var environment = Substitute.For<IWebHostEnvironment>();
        environment.WebRootPath.Returns(_webRoot);
        environment.ContentRootPath.Returns(_webRoot);

        _service = new LocalFileService(environment);
    }

    [Fact]
    [Trait("Requirement", "FR-19")]
    public async Task SaveFileAsync_ValidImage_SavesAndReturnsRelativeUrl()
    {
        var file = TestFormFactory.CreateFile("avatar.png", "image/png");

        var url = await _service.SaveFileAsync(file);

        Assert.StartsWith("/images/", url);
        var fileName = Path.GetFileName(url);
        Assert.True(File.Exists(Path.Combine(_webRoot, "images", fileName)));
    }

    [Fact]
    [Trait("Requirement", "FR-19")]
    public async Task SaveFileAsync_EmptyFile_ThrowsInvalidDataException()
    {
        var file = TestFormFactory.CreateFile("empty.png", content: Array.Empty<byte>());

        await Assert.ThrowsAsync<InvalidDataException>(
            () => _service.SaveFileAsync(file));
    }

    [Theory]
    [InlineData("document.pdf")]
    [InlineData("script.js")]
    [Trait("Requirement", "FR-19")]
    public async Task SaveFileAsync_DisallowedExtension_ThrowsInvalidDataException(string fileName)
    {
        var file = TestFormFactory.CreateFile(fileName);

        await Assert.ThrowsAsync<InvalidDataException>(
            () => _service.SaveFileAsync(file));
    }

    public void Dispose()
    {
        if (Directory.Exists(_webRoot))
        {
            Directory.Delete(_webRoot, recursive: true);
        }
    }
}
