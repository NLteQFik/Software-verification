using WEB_453502_ARESHCHANKA.API.Services;
using WEB_453502_ARESHCHANKA.Tests.TestInfrastructure;

namespace WEB_453502_ARESHCHANKA.Tests.API;

public sealed class ImageFileValidatorTests
{
    [Theory]
    [InlineData("photo.jpg")]
    [InlineData("photo.JPEG")]
    [InlineData("photo.png")]
    [InlineData("photo.gif")]
    [InlineData("photo.webp")]
    [Trait("Requirement", "NFR-03")]
    public void IsValid_AllowedExtension_ReturnsTrue(string fileName)
    {
        // Arrange
        var file = TestFormFactory.CreateFile(fileName);

        // Act
        var result = ImageFileValidator.IsValid(file);

        // Assert
        Assert.True(result);
    }

    [Theory]
    [InlineData("document.pdf")]
    [InlineData("archive.zip")]
    [InlineData("script.js")]
    [InlineData("no-extension")]
    [Trait("Requirement", "NFR-03")]
    public void IsValid_DisallowedExtension_ReturnsFalse(string fileName)
    {
        // Arrange
        var file = TestFormFactory.CreateFile(fileName);

        // Act
        var result = ImageFileValidator.IsValid(file);

        // Assert
        Assert.False(result);
    }

    [Fact]
    [Trait("Requirement", "NFR-03")]
    public void IsValid_EmptyFile_ReturnsFalse()
    {
        // Arrange
        var file = TestFormFactory.CreateFile("empty.jpg", content: Array.Empty<byte>());

        // Act
        var result = ImageFileValidator.IsValid(file);

        // Assert
        Assert.False(result);
    }

    [Theory]
    [InlineData("photo.jpg", "image/jpeg")]
    [InlineData("photo.png", "image/png")]
    [InlineData("photo.gif", "image/gif")]
    [InlineData("photo.webp", "image/webp")]
    [Trait("Requirement", "NFR-03")]
    public void GetMimeType_EmptyContentType_UsesExtensionFallback(
        string fileName,
        string expectedMimeType)
    {
        // Arrange
        var file = TestFormFactory.CreateFile(fileName, contentType: string.Empty);

        // Act
        var mimeType = ImageFileValidator.GetMimeType(file);

        // Assert
        Assert.Equal(expectedMimeType, mimeType);
    }

    [Fact]
    [Trait("Requirement", "NFR-03")]
    public void GetMimeType_ProvidedContentType_ReturnsIt()
    {
        // Arrange
        var file = TestFormFactory.CreateFile("photo.png", contentType: "image/x-custom");

        // Act
        var mimeType = ImageFileValidator.GetMimeType(file);

        // Assert
        Assert.Equal("image/x-custom", mimeType);
    }

    [Fact]
    [Trait("Requirement", "NFR-03")]
    public void GetMimeType_UnknownExtension_DefaultsToJpeg()
    {
        // Arrange
        var file = TestFormFactory.CreateFile("photo.bmp", contentType: string.Empty);

        // Act
        var mimeType = ImageFileValidator.GetMimeType(file);

        // Assert
        Assert.Equal("image/jpeg", mimeType);
    }
}
