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
        var context = new DefaultHttpContext();
        context.Request.Headers["X-Requested-With"] = headerValue;

        var result = context.Request.IsAjaxRequest();

        Assert.Equal(expected, result);
    }

    [Fact]
    [Trait("Requirement", "FR-04")]
    public void IsAjaxRequest_NoHeader_ReturnsFalse()
    {
        var context = new DefaultHttpContext();

        var result = context.Request.IsAjaxRequest();

        Assert.False(result);
    }

    [Fact]
    public void SessionExtensions_SetAndGet_RoundTripsValue()
    {
        var session = new TestSession();
        var expected = new List<string> { "one", "two" };

        session.Set("key", expected);
        var actual = session.Get<List<string>>("key");

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void SessionExtensions_GetMissingKey_ReturnsDefault()
    {
        var session = new TestSession();

        var actual = session.Get<string>("missing");

        Assert.Null(actual);
    }
}
