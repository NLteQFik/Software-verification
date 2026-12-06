using System.Net;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using WEB_453502_ARESHCHANKA.Domain.Entities;
using WEB_453502_ARESHCHANKA.Domain.Models;
using WEB_453502_ARESHCHANKA.Tests.TestInfrastructure;
using WEB_453502_ARESHCHANKA.UI.Services.Authentication;
using WEB_453502_ARESHCHANKA.UI.Services.BookService;

namespace WEB_453502_ARESHCHANKA.Tests.UI;

public sealed class ApiBookServiceTests
{
    private const string BaseAddress = "https://localhost:7002/api/books";

    private static ITokenAccessor CreateTokenAccessor()
    {
        var accessor = Substitute.For<ITokenAccessor>();
        accessor
            .SetAuthorizationHeaderAsync(Arg.Any<HttpClient>(), Arg.Any<bool>())
            .Returns(Task.CompletedTask);
        return accessor;
    }

    private static ApiBookService CreateService(
        StubHttpMessageHandler handler,
        ITokenAccessor? tokenAccessor = null,
        int itemsPerPage = 3)
    {
        var client = new HttpClient(handler) { BaseAddress = new Uri(BaseAddress) };
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ItemsPerPage"] = itemsPerPage.ToString()
            })
            .Build();

        return new ApiBookService(
            client,
            configuration,
            NullLogger<ApiBookService>.Instance,
            tokenAccessor ?? CreateTokenAccessor());
    }

    private static string BookListJson(string name = "1984") =>
        $$"""
        {
          "data": {
            "items": [
              {
                "id": 1,
                "name": "{{name}}",
                "author": "Джордж Оруэлл",
                "description": "Описание",
                "price": 15.99,
                "categoryId": 1
              }
            ],
            "currentPage": 1,
            "totalPages": 2
          },
          "successfull": true,
          "errorMessage": null
        }
        """;

    [Fact]
    [Trait("Requirement", "FR-02")]
    public async Task GetBookListAsync_Success_ReturnsList()
    {
        // Arrange
        var handler = new StubHttpMessageHandler(HttpStatusCode.OK, BookListJson());
        var service = CreateService(handler);

        // Act
        var response = await service.GetBookListAsync(null);

        // Assert
        Assert.True(response.Successfull);
        Assert.Single(response.Data!.Items);
        Assert.Equal("1984", response.Data.Items[0].Name);
        Assert.Equal(BaseAddress, handler.Requests.Single().RequestUri!.AbsoluteUri);
    }

    [Fact]
    [Trait("Requirement", "FR-03")]
    public async Task GetBookListAsync_WithCategoryAndPage_BuildsQueryString()
    {
        // Arrange
        var handler = new StubHttpMessageHandler(HttpStatusCode.OK, BookListJson());
        var service = CreateService(handler, itemsPerPage: 5);

        // Act
        await service.GetBookListAsync("fantasy", pageNo: 2);

        // Assert
        Assert.Equal(
            $"{BaseAddress}/fantasy?pageNo=2&pageSize=5",
            handler.Requests.Single().RequestUri!.AbsoluteUri);
    }

    [Fact]
    [Trait("Requirement", "FR-02")]
    public async Task GetBookListAsync_DefaultPageAndSize_DoesNotAddQueryString()
    {
        // Arrange
        var handler = new StubHttpMessageHandler(HttpStatusCode.OK, BookListJson());
        var service = CreateService(handler);

        // Act
        await service.GetBookListAsync(null, pageNo: 1);

        // Assert
        Assert.Equal(BaseAddress, handler.Requests.Single().RequestUri!.AbsoluteUri);
    }

    [Fact]
    [Trait("Requirement", "FR-02")]
    public async Task GetBookListAsync_ServerError_ReturnsErrorWithStatusCode()
    {
        // Arrange
        var handler = new StubHttpMessageHandler(HttpStatusCode.InternalServerError);
        var service = CreateService(handler);

        // Act
        var response = await service.GetBookListAsync(null);

        // Assert
        Assert.False(response.Successfull);
        Assert.Contains("InternalServerError", response.ErrorMessage);
    }

    [Fact]
    [Trait("Requirement", "FR-02")]
    public async Task GetBookListAsync_InvalidJson_ReturnsError()
    {
        // Arrange
        var handler = new StubHttpMessageHandler(HttpStatusCode.OK, "not-json");
        var service = CreateService(handler);

        // Act
        var response = await service.GetBookListAsync(null);

        // Assert
        Assert.False(response.Successfull);
        Assert.NotNull(response.ErrorMessage);
    }

    [Fact]
    [Trait("Requirement", "FR-02")]
    public async Task GetBookListAsync_NetworkError_ReturnsError()
    {
        // Arrange
        var handler = new StubHttpMessageHandler(_ =>
            throw new HttpRequestException("connection refused"));
        var service = CreateService(handler);

        // Act
        var response = await service.GetBookListAsync(null);

        // Assert
        Assert.False(response.Successfull);
        Assert.Contains("connection refused", response.ErrorMessage);
    }

    [Fact]
    [Trait("Requirement", "FR-14")]
    public async Task GetBookByIdAsync_Success_ReturnsBook()
    {
        // Arrange
        var handler = new StubHttpMessageHandler(
            HttpStatusCode.OK,
            """{"id":1,"name":"1984","author":"Orwell","description":"D","price":10,"categoryId":1}""");
        var service = CreateService(handler);

        // Act
        var response = await service.GetBookByIdAsync(1);

        // Assert
        Assert.True(response.Successfull);
        Assert.Equal("1984", response.Data!.Name);
        Assert.EndsWith("/1", handler.Requests.Single().RequestUri!.AbsoluteUri);
    }

    [Fact]
    [Trait("Requirement", "FR-14")]
    public async Task GetBookByIdAsync_NotFound_ReturnsError()
    {
        // Arrange
        var handler = new StubHttpMessageHandler(HttpStatusCode.NotFound);
        var service = CreateService(handler);

        // Act
        var response = await service.GetBookByIdAsync(1);

        // Assert
        Assert.False(response.Successfull);
        Assert.Contains("NotFound", response.ErrorMessage);
    }

    [Fact]
    [Trait("Requirement", "FR-14")]
    public async Task GetBookByIdAsync_InvalidJson_ReturnsError()
    {
        // Arrange
        var handler = new StubHttpMessageHandler(HttpStatusCode.OK, "not-json");
        var service = CreateService(handler);

        // Act
        var response = await service.GetBookByIdAsync(1);

        // Assert
        Assert.False(response.Successfull);
        Assert.NotNull(response.ErrorMessage);
    }

    [Fact]
    [Trait("Requirement", "FR-14")]
    public async Task GetBookByIdAsync_NetworkError_ReturnsError()
    {
        // Arrange
        var handler = new StubHttpMessageHandler(_ =>
            throw new HttpRequestException("network"));
        var service = CreateService(handler);

        // Act
        var response = await service.GetBookByIdAsync(1);

        // Assert
        Assert.False(response.Successfull);
        Assert.Contains("network", response.ErrorMessage);
    }

    [Fact]
    [Trait("Requirement", "FR-14")]
    public async Task GetBookByIdAsync_TokenFailure_ReturnsError()
    {
        // Arrange
        var tokenAccessor = Substitute.For<ITokenAccessor>();
        tokenAccessor
            .SetAuthorizationHeaderAsync(Arg.Any<HttpClient>(), Arg.Any<bool>())
            .Returns(Task.FromException(new InvalidOperationException("no token")));
        var handler = new StubHttpMessageHandler(HttpStatusCode.OK, "{}");
        var service = CreateService(handler, tokenAccessor);

        // Act
        var response = await service.GetBookByIdAsync(1);

        // Assert
        Assert.False(response.Successfull);
        Assert.NotNull(response.ErrorMessage);
        Assert.Empty(handler.Requests);
    }

    [Fact]
    [Trait("Requirement", "FR-15")]
    public async Task CreateBookAsync_Success_ReturnsCreatedBook()
    {
        // Arrange
        var handler = new StubHttpMessageHandler(
            HttpStatusCode.Created,
            """{"id":10,"name":"New","author":"A","description":"D","price":10,"categoryId":1}""");
        var service = CreateService(handler);
        var book = new Book { Name = "New", Author = "A", Description = "D", Price = 10, CategoryId = 1 };

        // Act
        var response = await service.CreateBookAsync(book, null);

        // Assert
        Assert.True(response.Successfull);
        Assert.Equal(10, response.Data!.Id);
        Assert.Equal(HttpMethod.Post, handler.Requests.Single().Method);
    }

    [Fact]
    [Trait("Requirement", "FR-15")]
    public async Task CreateBookAsync_WithFile_SendsMultipartContent()
    {
        // Arrange
        var handler = new StubHttpMessageHandler(
            HttpStatusCode.Created,
            """{"id":11,"name":"New","author":"A","description":"D","price":10,"categoryId":1}""");
        var service = CreateService(handler);
        var book = new Book { Name = "New", Author = "A", Description = "D", Price = 10, CategoryId = 1 };
        var file = TestFormFactory.CreateFile();

        // Act
        var response = await service.CreateBookAsync(book, file);

        // Assert
        Assert.True(response.Successfull);
        Assert.IsType<MultipartFormDataContent>(handler.Requests.Single().Content);
    }

    [Fact]
    [Trait("Requirement", "FR-15")]
    public async Task CreateBookAsync_ServerError_ReturnsError()
    {
        // Arrange
        var handler = new StubHttpMessageHandler(HttpStatusCode.BadRequest);
        var service = CreateService(handler);

        // Act
        var response = await service.CreateBookAsync(new Book(), null);

        // Assert
        Assert.False(response.Successfull);
        Assert.Contains("BadRequest", response.ErrorMessage);
    }

    [Fact]
    [Trait("Requirement", "FR-15")]
    public async Task CreateBookAsync_InvalidJson_ReturnsError()
    {
        // Arrange
        var handler = new StubHttpMessageHandler(HttpStatusCode.Created, "not-json");
        var service = CreateService(handler);

        // Act
        var response = await service.CreateBookAsync(new Book(), null);

        // Assert
        Assert.False(response.Successfull);
        Assert.NotNull(response.ErrorMessage);
    }

    [Fact]
    [Trait("Requirement", "FR-15")]
    public async Task CreateBookAsync_TokenFailure_ReturnsErrorWithoutRequest()
    {
        // Arrange
        var tokenAccessor = Substitute.For<ITokenAccessor>();
        tokenAccessor
            .SetAuthorizationHeaderAsync(Arg.Any<HttpClient>(), Arg.Any<bool>())
            .Returns(Task.FromException(new InvalidOperationException("no token")));
        var handler = new StubHttpMessageHandler(HttpStatusCode.Created, "{}");
        var service = CreateService(handler, tokenAccessor);

        // Act
        var response = await service.CreateBookAsync(new Book(), null);

        // Assert
        Assert.False(response.Successfull);
        Assert.Empty(handler.Requests);
    }

    [Fact]
    [Trait("Requirement", "FR-16")]
    public async Task UpdateBookAsync_Success_SendsPutRequest()
    {
        // Arrange
        var handler = new StubHttpMessageHandler(HttpStatusCode.NoContent);
        var service = CreateService(handler);
        var book = new Book { Name = "Updated", Author = "A", Description = "D", Price = 10, CategoryId = 1 };

        // Act
        await service.UpdateBookAsync(5, book, null);

        // Assert
        Assert.Equal(HttpMethod.Put, handler.Requests.Single().Method);
        Assert.EndsWith("/5", handler.Requests.Single().RequestUri!.AbsoluteUri);
        Assert.Equal(5, book.Id);
    }

    [Fact]
    [Trait("Requirement", "FR-16")]
    public async Task UpdateBookAsync_ServerError_DoesNotThrow()
    {
        // Arrange
        var handler = new StubHttpMessageHandler(HttpStatusCode.InternalServerError);
        var service = CreateService(handler);

        // Act
        var exception = await Record.ExceptionAsync(
            () => service.UpdateBookAsync(1, new Book(), null));

        // Assert
        Assert.Null(exception);
    }

    [Fact]
    [Trait("Requirement", "FR-16")]
    public async Task UpdateBookAsync_NetworkError_DoesNotThrow()
    {
        // Arrange
        var handler = new StubHttpMessageHandler(_ => throw new HttpRequestException("network"));
        var service = CreateService(handler);

        // Act
        var exception = await Record.ExceptionAsync(
            () => service.UpdateBookAsync(1, new Book(), null));

        // Assert
        Assert.Null(exception);
    }

    [Fact]
    [Trait("Requirement", "FR-16")]
    public async Task UpdateBookAsync_TokenFailure_DoesNotSendRequest()
    {
        // Arrange
        var tokenAccessor = Substitute.For<ITokenAccessor>();
        tokenAccessor
            .SetAuthorizationHeaderAsync(Arg.Any<HttpClient>(), Arg.Any<bool>())
            .Returns(Task.FromException(new InvalidOperationException("no token")));
        var handler = new StubHttpMessageHandler(HttpStatusCode.NoContent);
        var service = CreateService(handler, tokenAccessor);

        // Act
        await service.UpdateBookAsync(1, new Book(), null);

        // Assert
        Assert.Empty(handler.Requests);
    }

    [Fact]
    [Trait("Requirement", "FR-17")]
    public async Task DeleteBookAsync_Success_SendsDeleteRequest()
    {
        // Arrange
        var handler = new StubHttpMessageHandler(HttpStatusCode.NoContent);
        var service = CreateService(handler);

        // Act
        await service.DeleteBookAsync(7);

        // Assert
        Assert.Equal(HttpMethod.Delete, handler.Requests.Single().Method);
        Assert.EndsWith("/7", handler.Requests.Single().RequestUri!.AbsoluteUri);
    }

    [Fact]
    [Trait("Requirement", "FR-17")]
    public async Task DeleteBookAsync_ServerError_DoesNotThrow()
    {
        // Arrange
        var handler = new StubHttpMessageHandler(HttpStatusCode.InternalServerError);
        var service = CreateService(handler);

        // Act
        var exception = await Record.ExceptionAsync(() => service.DeleteBookAsync(1));

        // Assert
        Assert.Null(exception);
    }

    [Fact]
    [Trait("Requirement", "FR-17")]
    public async Task DeleteBookAsync_NetworkError_DoesNotThrow()
    {
        // Arrange
        var handler = new StubHttpMessageHandler(_ => throw new HttpRequestException("network"));
        var service = CreateService(handler);

        // Act
        var exception = await Record.ExceptionAsync(() => service.DeleteBookAsync(1));

        // Assert
        Assert.Null(exception);
    }

    [Fact]
    [Trait("Requirement", "FR-17")]
    public async Task DeleteBookAsync_TokenFailure_DoesNotSendRequest()
    {
        // Arrange
        var tokenAccessor = Substitute.For<ITokenAccessor>();
        tokenAccessor
            .SetAuthorizationHeaderAsync(Arg.Any<HttpClient>(), Arg.Any<bool>())
            .Returns(Task.FromException(new InvalidOperationException("no token")));
        var handler = new StubHttpMessageHandler(HttpStatusCode.NoContent);
        var service = CreateService(handler, tokenAccessor);

        // Act
        await service.DeleteBookAsync(1);

        // Assert
        Assert.Empty(handler.Requests);
    }
}
