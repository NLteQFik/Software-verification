using Microsoft.AspNetCore.Http;
using WEB_453502_ARESHCHANKA.UI.Extensions;
using WEB_453502_ARESHCHANKA.Tests.TestInfrastructure;

namespace WEB_453502_ARESHCHANKA.Tests.UI;

public sealed class HttpExtensionsTests
{
    [Theory]
    [InlineData("XMLHttpRequest", true)]
    [InlineData("xmlhttprequest", true)]
    [InlineData("fetch", false)]
    [InlineData("", false)]
    [Trait("Requirement", "FR-04")]
    public void IsAjaxRequest_ChecksHeaderCaseInsensitively(
        string headerValue,
        bool expected)
    {
        // Arrange
        var context = new DefaultHttpContext();
        context.Request.Headers["X-Requested-With"] = headerValue;

        // Act
        var result = context.Request.IsAjaxRequest();

        // Assert
        Assert.Equal(expected, result);
    }

    [Fact]
    [Trait("Requirement", "FR-04")]
    public void IsAjaxRequest_NoHeader_ReturnsFalse()
    {
        // Arrange
        var context = new DefaultHttpContext();

        // Act
        var result = context.Request.IsAjaxRequest();

        // Assert
        Assert.False(result);
    }

    [Fact]
    public void SessionExtensions_SetAndGet_RoundTripsValue()
    {
        // Arrange
        var session = new TestSession();
        var expected = new List<string> { "one", "two" };

        // Act
        session.Set("key", expected);
        var actual = session.Get<List<string>>("key");

        // Assert
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void SessionExtensions_GetMissingKey_ReturnsDefault()
    {
        // Arrange
        var session = new TestSession();

        // Act
        var actual = session.Get<string>("missing");

        // Assert
        Assert.Null(actual);
    }
}
