using System.Text.Json;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;
using NSubstitute;
using WEB_453502_ARESHCHANKA.API.Features;
using WEB_453502_ARESHCHANKA.API.UseCases;
using WEB_453502_ARESHCHANKA.Domain.Entities;
using WEB_453502_ARESHCHANKA.Tests.TestInfrastructure;

namespace WEB_453502_ARESHCHANKA.Tests.API;

public sealed class AddNewBookTests
{
    private static string CreateJson(
        string name = "Новая книга",
        string author = "Автор",
        string description = "Описание",
        decimal price = 19.99m,
        int categoryId = 1)
    {
        return JsonSerializer.Serialize(new
        {
            Name = name,
            Author = author,
            Description = description,
            Price = price,
            CategoryId = categoryId
        });
    }

    private static AddNewBook.RequestValidator CreateValidator() => new();

    private static IMediator CreateMediator(string imageUrl = "http://localhost/Images/new.jpg")
    {
        var mediator = Substitute.For<IMediator>();
        mediator
            .Send(Arg.Any<SaveImage>(), Arg.Any<CancellationToken>())
            .Returns(imageUrl);
        return mediator;
    }

    [Fact]
    [Trait("Requirement", "FR-15")]
    public async Task Handler_ValidRequest_CreatesBookAndReturnsCreated()
    {
        // Arrange
        using var database = SqliteTestDatabase.Create();
        var category = database.AddCategory();
        var validator = CreateValidator();
        var mediator = CreateMediator();
        var cache = TestCache.Create();

        // Act
        var result = await AddNewBook.Handler(
            CreateJson(categoryId: category.Id),
            file: null,
            database.Context,
            validator,
            mediator,
            cache,
            CancellationToken.None);

        // Assert
        var created = Assert.IsType<Created<Book>>(result);
        Assert.Equal("Новая книга", created.Value!.Name);
        Assert.Equal(category.Id, created.Value.CategoryId);
        Assert.Single(database.Context.Books);
    }

    [Fact]
    [Trait("Requirement", "FR-15")]
    public async Task Handler_EmptyBookPayload_ReturnsBadRequest()
    {
        // Arrange
        using var database = SqliteTestDatabase.Create();
        var cache = TestCache.Create();

        // Act
        var result = await AddNewBook.Handler(
            book: null,
            file: null,
            database.Context,
            CreateValidator(),
            CreateMediator(),
            cache,
            CancellationToken.None);

        // Assert
        Assert.IsType<BadRequest<string>>(result);
    }

    [Fact]
    [Trait("Requirement", "FR-15")]
    public async Task Handler_InvalidJson_ReturnsBadRequest()
    {
        // Arrange
        using var database = SqliteTestDatabase.Create();
        var cache = TestCache.Create();

        // Act
        var result = await AddNewBook.Handler(
            "{ not-a-json",
            file: null,
            database.Context,
            CreateValidator(),
            CreateMediator(),
            cache,
            CancellationToken.None);

        // Assert
        Assert.IsType<BadRequest<string>>(result);
    }

    [Fact]
    [Trait("Requirement", "FR-15")]
    public async Task Handler_JsonNull_ReturnsBadRequest()
    {
        // Arrange
        using var database = SqliteTestDatabase.Create();
        var cache = TestCache.Create();

        // Act
        var result = await AddNewBook.Handler(
            "null",
            file: null,
            database.Context,
            CreateValidator(),
            CreateMediator(),
            cache,
            CancellationToken.None);

        // Assert
        Assert.IsType<BadRequest<string>>(result);
    }

    [Theory]
    [InlineData("", "Author", "Description", 10, "Name")]
    [InlineData("Name", "", "Description", 10, "Author")]
    [InlineData("Name", "Author", "", 10, "Description")]
    [InlineData("Name", "Author", "Description", 0, "Price")]
    [Trait("Requirement", "FR-15")]
    public async Task Handler_InvalidFields_ReturnsBadRequestWithValidationErrors(
        string name,
        string author,
        string description,
        decimal price,
        string expectedField)
    {
        // Arrange
        using var database = SqliteTestDatabase.Create();
        var category = database.AddCategory();
        var cache = TestCache.Create();

        // Act
        var result = await AddNewBook.Handler(
            CreateJson(name, author, description, price, category.Id),
            file: null,
            database.Context,
            CreateValidator(),
            CreateMediator(),
            cache,
            CancellationToken.None);

        // Assert
        var badRequest = Assert.IsType<BadRequest<IEnumerable<string>>>(result);
        Assert.Contains(
            badRequest.Value!,
            message => message.Contains(expectedField, StringComparison.OrdinalIgnoreCase)
                       || message.Contains("обязательно", StringComparison.OrdinalIgnoreCase)
                       || message.Contains("больше", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    [Trait("Requirement", "FR-15")]
    public async Task Handler_UnknownCategory_ReturnsBadRequest()
    {
        // Arrange
        using var database = SqliteTestDatabase.Create();
        var cache = TestCache.Create();

        // Act
        var result = await AddNewBook.Handler(
            CreateJson(categoryId: 999),
            file: null,
            database.Context,
            CreateValidator(),
            CreateMediator(),
            cache,
            CancellationToken.None);

        // Assert
        var badRequest = Assert.IsType<BadRequest<string>>(result);
        Assert.Contains("category", badRequest.Value!, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    [Trait("Requirement", "FR-10")]
    public async Task Handler_InvalidFileExtension_ReturnsBadRequest()
    {
        // Arrange
        using var database = SqliteTestDatabase.Create();
        var category = database.AddCategory();
        var cache = TestCache.Create();
        var file = TestFormFactory.CreateFile("malware.exe", "application/octet-stream");

        // Act
        var result = await AddNewBook.Handler(
            CreateJson(categoryId: category.Id),
            file,
            database.Context,
            CreateValidator(),
            CreateMediator(),
            cache,
            CancellationToken.None);

        // Assert
        var badRequest = Assert.IsType<BadRequest<string>>(result);
        Assert.Contains("image", badRequest.Value!, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    [Trait("Requirement", "FR-10")]
    public async Task Handler_ValidImage_SavesImageAndReturnsCreatedBookWithUrl()
    {
        // Arrange
        using var database = SqliteTestDatabase.Create();
        var category = database.AddCategory();
        var cache = TestCache.Create();
        var file = TestFormFactory.CreateFile();
        var mediator = CreateMediator("http://localhost/Images/saved.jpg");

        // Act
        var result = await AddNewBook.Handler(
            CreateJson(categoryId: category.Id),
            file,
            database.Context,
            CreateValidator(),
            mediator,
            cache,
            CancellationToken.None);

        // Assert
        var created = Assert.IsType<Created<Book>>(result);
        Assert.Equal("http://localhost/Images/saved.jpg", created.Value!.Image);
        Assert.Equal("image/jpeg", created.Value.MimeType);
        await mediator.Received(1).Send(
            Arg.Is<SaveImage>(request => request.File == file),
            Arg.Any<CancellationToken>());
    }
}
