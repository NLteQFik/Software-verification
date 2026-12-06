using Microsoft.AspNetCore.Http;
using WEB_453502_ARESHCHANKA.Tests.TestInfrastructure;
using WEB_453502_ARESHCHANKA.UI.Middleware;

namespace WEB_453502_ARESHCHANKA.Tests.UI;

public sealed class RequestLoggingMiddlewareTests
{
    [Fact]
    [Trait("Requirement", "FR-22")]
    public async Task InvokeAsync_NonSuccessStatus_LogsUrlAndStatusCode()
    {
        // Arrange
        var logger = new TestLogger<RequestLoggingMiddleware>();
        var middleware = new RequestLoggingMiddleware(
            context =>
            {
                context.Response.StatusCode = StatusCodes.Status404NotFound;
                return Task.CompletedTask;
            },
            logger);

        var httpContext = new DefaultHttpContext();
        httpContext.Request.Path = "/Catalog/missing";
        httpContext.Request.QueryString = new QueryString("?pageNo=2");

        // Act
        await middleware.InvokeAsync(httpContext);

        // Assert
        var entry = Assert.Single(logger.Entries);
        Assert.Contains("/Catalog/missing", entry.Message);
        Assert.Contains("pageNo=2", entry.Message);
        Assert.Contains("404", entry.Message);
    }

    [Fact]
    [Trait("Requirement", "FR-22")]
    public async Task InvokeAsync_SuccessStatus_DoesNotLog()
    {
        // Arrange
        var logger = new TestLogger<RequestLoggingMiddleware>();
        var middleware = new RequestLoggingMiddleware(
            context =>
            {
                context.Response.StatusCode = StatusCodes.Status200OK;
                return Task.CompletedTask;
            },
            logger);

        // Act
        await middleware.InvokeAsync(new DefaultHttpContext());

        // Assert
        Assert.Empty(logger.Entries);
    }

    [Fact]
    [Trait("Requirement", "NFR-08")]
    public async Task InvokeAsync_ServerError_LogsAsInformation()
    {
        // Arrange
        var logger = new TestLogger<RequestLoggingMiddleware>();
        var middleware = new RequestLoggingMiddleware(
            context =>
            {
                context.Response.StatusCode = StatusCodes.Status500InternalServerError;
                return Task.CompletedTask;
            },
            logger);

        // Act
        await middleware.InvokeAsync(new DefaultHttpContext());

        // Assert
        var entry = Assert.Single(logger.Entries);
        Assert.Equal(Microsoft.Extensions.Logging.LogLevel.Information, entry.Level);
    }
}
