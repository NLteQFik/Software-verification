using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using WEB_453502_ARESHCHANKA.UI.Services.CategoryService;
using WEB_453502_ARESHCHANKA.Tests.TestInfrastructure;

namespace WEB_453502_ARESHCHANKA.Tests.UI;

public sealed class ApiCategoryServiceTests
{
    private static ApiCategoryService CreateService(
        StubHttpMessageHandler handler,
        string baseAddress = "https://localhost:7002/api/categories")
    {
        var client = new HttpClient(handler) { BaseAddress = new Uri(baseAddress) };
        return new ApiCategoryService(client, NullLogger<ApiCategoryService>.Instance);
    }

    [Fact]
    [Trait("Requirement", "FR-18")]
    public async Task GetCategoryListAsync_Success_ReturnsCategories()
    {
        // Arrange
        var handler = new StubHttpMessageHandler(
            HttpStatusCode.OK,
            """[{"id":1,"name":"Фантастика","normalizedName":"fantasy"}]""");
        var service = CreateService(handler);

        // Act
        var response = await service.GetCategoryListAsync();

        // Assert
        Assert.True(response.Successfull);
        Assert.Single(response.Data!);
        Assert.Equal("Фантастика", response.Data![0].Name);
    }

    [Fact]
    [Trait("Requirement", "FR-18")]
    public async Task GetCategoryListAsync_ServerError_ReturnsError()
    {
        // Arrange
        var handler = new StubHttpMessageHandler(HttpStatusCode.InternalServerError);
        var service = CreateService(handler);

        // Act
        var response = await service.GetCategoryListAsync();

        // Assert
        Assert.False(response.Successfull);
        Assert.Contains("InternalServerError", response.ErrorMessage);
    }

    [Fact]
    [Trait("Requirement", "FR-18")]
    public async Task GetCategoryListAsync_InvalidJson_ReturnsError()
    {
        // Arrange
        var handler = new StubHttpMessageHandler(HttpStatusCode.OK, "not-a-json");
        var service = CreateService(handler);

        // Act
        var response = await service.GetCategoryListAsync();

        // Assert
        Assert.False(response.Successfull);
        Assert.NotNull(response.ErrorMessage);
    }

    [Fact]
    [Trait("Requirement", "FR-18")]
    public async Task GetCategoryListAsync_NetworkError_ReturnsError()
    {
        // Arrange
        var handler = new StubHttpMessageHandler(_ =>
            throw new HttpRequestException("network down"));
        var service = CreateService(handler);

        // Act
        var response = await service.GetCategoryListAsync();

        // Assert
        Assert.False(response.Successfull);
        Assert.Contains("network down", response.ErrorMessage);
    }
}
