using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using NSubstitute;
using WEB_453502_ARESHCHANKA.API.UseCases;
using WEB_453502_ARESHCHANKA.Tests.TestInfrastructure;

namespace WEB_453502_ARESHCHANKA.Tests.API;

public sealed class ImageUseCaseTests : IDisposable
{
    private readonly string _webRoot;

    public ImageUseCaseTests()
    {
        _webRoot = Path.Combine(Path.GetTempPath(), $"bookstore-images-{Guid.NewGuid():N}");
        Directory.CreateDirectory(Path.Combine(_webRoot, "Images"));
    }

    private IWebHostEnvironment CreateEnvironment()
    {
        var environment = Substitute.For<IWebHostEnvironment>();
        environment.WebRootPath.Returns(_webRoot);
        environment.ContentRootPath.Returns(_webRoot);
        return environment;
    }

    private static IHttpContextAccessor CreateAccessor()
    {
        var context = new DefaultHttpContext();
        context.Request.Scheme = "https";
        context.Request.Host = new HostString("localhost:7002");
        return new HttpContextAccessor { HttpContext = context };
    }

    [Fact]
    [Trait("Requirement", "FR-10")]
    public async Task SaveImage_ValidFile_SavesFileAndReturnsAbsoluteUrl()
    {
        // Arrange
        var handler = new SaveImageHandler(CreateEnvironment(), CreateAccessor());
        var file = TestFormFactory.CreateFile();

        // Act
        var url = await handler.Handle(new SaveImage(file), CancellationToken.None);

        // Assert
        Assert.StartsWith("https://localhost:7002/Images/", url);
        var fileName = Path.GetFileName(new Uri(url).AbsolutePath);
        Assert.True(File.Exists(Path.Combine(_webRoot, "Images", fileName)));
    }

    [Fact]
    [Trait("Requirement", "FR-10")]
    public async Task SaveImage_InvalidFile_ThrowsInvalidDataException()
    {
        // Arrange
        var handler = new SaveImageHandler(CreateEnvironment(), CreateAccessor());
        var file = TestFormFactory.CreateFile("malware.exe");

        // Act & Assert
        await Assert.ThrowsAsync<InvalidDataException>(
            () => handler.Handle(new SaveImage(file), CancellationToken.None));
    }

    [Fact]
    [Trait("Requirement", "FR-10")]
    public async Task SaveImage_NoHttpContext_ThrowsInvalidOperationException()
    {
        // Arrange
        var handler = new SaveImageHandler(
            CreateEnvironment(),
            new HttpContextAccessor { HttpContext = null });
        var file = TestFormFactory.CreateFile();

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => handler.Handle(new SaveImage(file), CancellationToken.None));
    }

    [Fact]
    [Trait("Requirement", "FR-12")]
    public async Task DeleteImage_AbsoluteUrlOfExistingFile_DeletesFile()
    {
        // Arrange
        var filePath = Path.Combine(_webRoot, "Images", "cover.jpg");
        await File.WriteAllBytesAsync(filePath, new byte[] { 1, 2, 3 });
        var handler = new DeleteImageHandler(CreateEnvironment());

        // Act
        await handler.Handle(
            new DeleteImage("https://localhost:7002/Images/cover.jpg"),
            CancellationToken.None);

        // Assert
        Assert.False(File.Exists(filePath));
    }

    [Fact]
    [Trait("Requirement", "FR-12")]
    public async Task DeleteImage_RelativeImagePath_DeletesFile()
    {
        // Arrange
        var filePath = Path.Combine(_webRoot, "Images", "cover.png");
        await File.WriteAllBytesAsync(filePath, new byte[] { 1, 2, 3 });
        var handler = new DeleteImageHandler(CreateEnvironment());

        // Act
        await handler.Handle(new DeleteImage("/Images/cover.png"), CancellationToken.None);

        // Assert
        Assert.False(File.Exists(filePath));
    }

    [Fact]
    [Trait("Requirement", "FR-12")]
    public async Task DeleteImage_NullOrEmpty_DoesNothing()
    {
        // Arrange
        var handler = new DeleteImageHandler(CreateEnvironment());

        // Act
        await handler.Handle(new DeleteImage(null), CancellationToken.None);
        await handler.Handle(new DeleteImage(" "), CancellationToken.None);

        // Assert
        Assert.Empty(Directory.GetFiles(Path.Combine(_webRoot, "Images")));
    }

    [Fact]
    [Trait("Requirement", "FR-12")]
    public async Task DeleteImage_NonImageUrl_DoesNotTouchFileSystem()
    {
        // Arrange
        var handler = new DeleteImageHandler(CreateEnvironment());

        // Act
        await handler.Handle(new DeleteImage("/Content/site.css"), CancellationToken.None);

        // Assert
        Assert.True(Directory.Exists(Path.Combine(_webRoot, "Images")));
    }

    [Fact]
    [Trait("Requirement", "FR-12")]
    public async Task DeleteImage_MissingFile_DoesNotThrow()
    {
        // Arrange
        var handler = new DeleteImageHandler(CreateEnvironment());

        // Act
        await handler.Handle(new DeleteImage("/Images/missing.jpg"), CancellationToken.None);

        // Assert
        Assert.Empty(Directory.GetFiles(Path.Combine(_webRoot, "Images")));
    }

    public void Dispose()
    {
        if (Directory.Exists(_webRoot))
        {
            Directory.Delete(_webRoot, recursive: true);
        }
    }
}
