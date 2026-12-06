using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;
using WEB_453502_ARESHCHANKA.Domain.Entities;
using WEB_453502_ARESHCHANKA.Domain.Models;
using WEB_453502_ARESHCHANKA.Tests.TestInfrastructure;
using WEB_453502_ARESHCHANKA.UI.Controllers;
using WEB_453502_ARESHCHANKA.UI.Services.BookService;
using WEB_453502_ARESHCHANKA.UI.Services.CategoryService;

namespace WEB_453502_ARESHCHANKA.Tests.UI;

public sealed class BookControllerAdditionalTests
{
    private static (BookController Controller, IBookService Books, ICategoryService Categories)
        CreateController()
    {
        var books = Substitute.For<IBookService>();
        var categories = Substitute.For<ICategoryService>();
        var controller = new BookController(books, categories)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
            }
        };

        return (controller, books, categories);
    }

    private static void SetupCategories(ICategoryService categories)
    {
        categories.GetCategoryListAsync().Returns(Task.FromResult(
            ResponseData<List<Category>>.Success(new List<Category>
            {
                new() { Id = 1, Name = "Фантастика", NormalizedName = "fantasy" }
            })));
    }

    [Fact]
    [Trait("Requirement", "FR-04")]
    public async Task Index_AjaxRequest_ReturnsPartialViewAndSkipsCategoryRequest()
    {
        // Arrange
        var (controller, books, categories) = CreateController();
        controller.Request.Headers["X-Requested-With"] = "XMLHttpRequest";
        var model = new ListModel<Book>
        {
            Items = new List<Book> { new() { Id = 1, Name = "1984" } },
            CurrentPage = 2,
            TotalPages = 5
        };
        books.GetBookListAsync("fantasy", 2).Returns(Task.FromResult(
            ResponseData<ListModel<Book>>.Success(model)));

        // Act
        var result = await controller.Index("fantasy", 2);

        // Assert
        var partial = Assert.IsType<PartialViewResult>(result);
        Assert.Equal("_ListPartial", partial.ViewName);
        Assert.Same(model, partial.Model);
        await categories.DidNotReceive().GetCategoryListAsync();
    }

    [Fact]
    [Trait("Requirement", "FR-02")]
    public async Task Index_PageNo_IsPassedToBookService()
    {
        // Arrange
        var (controller, books, categories) = CreateController();
        SetupCategories(categories);
        books.GetBookListAsync(null, 3).Returns(Task.FromResult(
            ResponseData<ListModel<Book>>.Success(new ListModel<Book>())));

        // Act
        await controller.Index(null, 3);

        // Assert
        await books.Received(1).GetBookListAsync(null, 3);
    }

    [Fact]
    [Trait("Requirement", "FR-03")]
    public async Task Index_UnknownCategory_UsesFallbackLabel()
    {
        // Arrange
        var (controller, books, categories) = CreateController();
        SetupCategories(categories);
        books.GetBookListAsync("unknown", 1).Returns(Task.FromResult(
            ResponseData<ListModel<Book>>.Success(new ListModel<Book>())));

        // Act
        await controller.Index("unknown");

        // Assert
        Assert.Equal("Все книги", controller.ViewBag.CurrentCategory);
    }

    [Fact]
    [Trait("Requirement", "FR-02")]
    public async Task Index_SuccessWithNullData_ReturnsEmptyListModel()
    {
        // Arrange
        var (controller, books, categories) = CreateController();
        SetupCategories(categories);
        books.GetBookListAsync(null, 1).Returns(Task.FromResult(
            ResponseData<ListModel<Book>>.Success(null!)));

        // Act
        var result = await controller.Index(null);

        // Assert
        var view = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<ListModel<Book>>(view.Model);
        Assert.Empty(model.Items);
    }

    [Fact]
    [Trait("Requirement", "FR-01")]
    public async Task Index_CategoryServiceFails_ReturnsNotFoundWithMessage()
    {
        // Arrange
        var (controller, _, categories) = CreateController();
        categories.GetCategoryListAsync().Returns(Task.FromResult(
            ResponseData<List<Category>>.Error("categories unavailable")));

        // Act
        var result = await controller.Index(null);

        // Assert
        var notFound = Assert.IsType<NotFoundObjectResult>(result);
        Assert.Equal("categories unavailable", notFound.Value);
    }
}
