using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.AspNetCore.Routing;
using WEB_453502_ARESHCHANKA.UI.TagHelpers;

namespace WEB_453502_ARESHCHANKA.Tests.UI;

public sealed class PagerTagHelperTests
{
    private sealed class TestLinkGenerator : LinkGenerator
    {
        private readonly string _path;

        public TestLinkGenerator(string path)
        {
            _path = path;
        }

        public override string? GetPathByAddress<TAddress>(
            HttpContext httpContext,
            TAddress address,
            RouteValueDictionary values,
            RouteValueDictionary? addressValues = null,
            PathString? pathBase = null,
            FragmentString fragment = default,
            LinkOptions? options = null)
        {
            return _path;
        }

        public override string? GetPathByAddress<TAddress>(
            TAddress address,
            RouteValueDictionary values,
            PathString pathBase = default,
            FragmentString fragment = default,
            LinkOptions? options = null)
        {
            return _path;
        }

        public override string? GetUriByAddress<TAddress>(
            HttpContext httpContext,
            TAddress address,
            RouteValueDictionary values,
            RouteValueDictionary? addressValues = null,
            string? scheme = null,
            HostString? host = null,
            PathString? pathBase = null,
            FragmentString fragment = default,
            LinkOptions? options = null)
        {
            return null;
        }

        public override string? GetUriByAddress<TAddress>(
            TAddress address,
            RouteValueDictionary values,
            string? scheme,
            HostString host,
            PathString pathBase = default,
            FragmentString fragment = default,
            LinkOptions? options = null)
        {
            return null;
        }
    }

    private static (PagerTagHelper Helper, TagHelperOutput Output)
        CreateHelper(
            int currentPage,
            int totalPages,
            string? category = null,
            bool admin = false,
            string generatedPath = "/Catalog?pageNo=2")
    {
        var links = new TestLinkGenerator(generatedPath);
        var accessor = new HttpContextAccessor
        {
            HttpContext = new DefaultHttpContext()
        };

        var helper = new PagerTagHelper(links, accessor)
        {
            CurrentPage = currentPage,
            TotalPages = totalPages,
            Category = category,
            Admin = admin
        };

        var output = new TagHelperOutput(
            "pager",
            new TagHelperAttributeList(),
            (_, _) => Task.FromResult<TagHelperContent>(new DefaultTagHelperContent()));

        return (helper, output);
    }

    private static TagHelperContext CreateContext() => new(
        new TagHelperAttributeList(),
        new Dictionary<object, object>(),
        "test");

    [Fact]
    [Trait("Requirement", "FR-02")]
    public void Process_OnePage_SuppressesOutput()
    {
        // Arrange
        var (helper, output) = CreateHelper(1, 1);

        // Act
        helper.Process(CreateContext(), output);

        // Assert
        Assert.Null(output.TagName);
    }

    [Fact]
    [Trait("Requirement", "FR-02")]
    public void Process_MultiplePages_RendersNavigationWithActivePage()
    {
        // Arrange
        var (helper, output) = CreateHelper(3, 5);

        // Act
        helper.Process(CreateContext(), output);

        // Assert
        Assert.Equal("nav", output.TagName);
        var html = output.Content.GetContent();
        Assert.Contains("pagination", html);
        Assert.Contains("active", html);
        Assert.Contains(">3<", html);
    }

    [Fact]
    [Trait("Requirement", "FR-02")]
    public void Process_FirstPage_DisablesPreviousAndHidesEllipsis()
    {
        // Arrange
        var (helper, output) = CreateHelper(1, 3);

        // Act
        helper.Process(CreateContext(), output);

        // Assert
        var html = output.Content.GetContent();
        Assert.Contains("disabled", html);
        Assert.DoesNotContain("pageNo=0", html);
    }

    [Fact]
    [Trait("Requirement", "FR-02")]
    public void Process_LastPage_DisablesNextAndHidesEllipsis()
    {
        // Arrange
        var (helper, output) = CreateHelper(5, 5);

        // Act
        helper.Process(CreateContext(), output);

        // Assert
        var html = output.Content.GetContent();
        Assert.Contains("disabled", html);
        Assert.DoesNotContain("pageNo=6", html);
    }

    [Fact]
    [Trait("Requirement", "FR-02")]
    public void Process_MiddlePage_RendersBothEllipses()
    {
        // Arrange
        var (helper, output) = CreateHelper(6, 10);

        // Act
        helper.Process(CreateContext(), output);

        // Assert
        var html = System.Net.WebUtility.HtmlDecode(output.Content.GetContent());
        Assert.Equal(2, html.Split('…').Length - 1);
    }

    [Fact]
    [Trait("Requirement", "FR-02")]
    public void Process_CurrentPageOutOfRange_ClampsToLastPage()
    {
        // Arrange
        var (helper, output) = CreateHelper(99, 5);

        // Act
        helper.Process(CreateContext(), output);

        // Assert
        var html = output.Content.GetContent();
        Assert.Contains(">5<", html);
    }

    [Fact]
    [Trait("Requirement", "FR-09")]
    public void Process_AdminMode_UsesAdminPageUrls()
    {
        // Arrange
        var (helper, output) = CreateHelper(
            2,
            5,
            admin: true,
            generatedPath: "/Admin/Books?pageNo=2");

        // Act
        helper.Process(CreateContext(), output);

        // Assert
        Assert.Contains("/Admin/Books?pageNo=2", output.Content.GetContent());
    }

    [Fact]
    [Trait("Requirement", "FR-03")]
    public void Process_CategoryMode_UsesCatalogUrls()
    {
        // Arrange
        var (helper, output) = CreateHelper(
            2,
            5,
            category: "fantasy",
            generatedPath: "/Catalog?pageNo=2");

        // Act
        helper.Process(CreateContext(), output);

        // Assert
        Assert.Contains("/Catalog?pageNo=2", output.Content.GetContent());
    }

    [Fact]
    [Trait("Requirement", "FR-02")]
    public void Process_WithoutHttpContext_ThrowsInvalidOperationException()
    {
        // Arrange
        var links = new TestLinkGenerator("/Catalog?pageNo=2");
        var accessor = new HttpContextAccessor { HttpContext = null };
        var helper = new PagerTagHelper(links, accessor)
        {
            CurrentPage = 1,
            TotalPages = 3
        };
        var output = new TagHelperOutput(
            "pager",
            new TagHelperAttributeList(),
            (_, _) => Task.FromResult<TagHelperContent>(new DefaultTagHelperContent()));

        // Act & Assert
        Assert.Throws<InvalidOperationException>(
            () => helper.Process(CreateContext(), output));
    }
}
