using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using NSubstitute;
using WEB_453502_ARESHCHANKA.Domain.Entities;
using WEB_453502_ARESHCHANKA.Domain.Models;
using WEB_453502_ARESHCHANKA.UI.Areas.Admin.Pages.Books;
using WEB_453502_ARESHCHANKA.UI.Services.BookService;
using WEB_453502_ARESHCHANKA.UI.Services.CategoryService;

namespace WEB_453502_ARESHCHANKA.Tests.UI;

public sealed class AdminBooksPageTests
{
    private static T WithPageContext<T>(T model) where T : PageModel
    {
        var pageContext = new PageContext
        {
            HttpContext = new DefaultHttpContext()
        };
        pageContext.ViewData = new ViewDataDictionary(
            new EmptyModelMetadataProvider(),
            new ModelStateDictionary());

        model.PageContext = pageContext;
        return model;
    }

    private static ICategoryService CreateCategoryService()
    {
        var service = Substitute.For<ICategoryService>();
        service.GetCategoryListAsync().Returns(Task.FromResult(
            ResponseData<List<Category>>.Success(new List<Category>
            {
                new() { Id = 1, Name = "Фантастика", NormalizedName = "fantasy" }
            })));
        return service;
    }

    private static Book CreateBook(int id = 1) => new()
    {
        Id = id,
        Name = "1984",
        Author = "Оруэлл",
        Description = "Описание",
        Price = 15.99m,
        CategoryId = 1
    };

    [Fact]
    [Trait("Requirement", "FR-09")]
    public async Task Index_OnGetSuccess_FillsBooksAndCategories()
    {
        // Arrange
        var books = Substitute.For<IBookService>();
        books.GetBookListAsync(null, 1).Returns(Task.FromResult(
            ResponseData<ListModel<Book>>.Success(new ListModel<Book>
            {
                Items = new List<Book> { CreateBook() },
                CurrentPage = 1,
                TotalPages = 2
            })));
        var categories = CreateCategoryService();
        var model = WithPageContext(new IndexModel(books, categories));

        // Act
        await model.OnGetAsync();

        // Assert
        Assert.Single(model.Books);
        Assert.Equal(1, model.CurrentPage);
        Assert.Equal(2, model.TotalPages);
        Assert.Equal("Фантастика", model.GetCategoryName(1));
        Assert.Equal("Категория 99", model.GetCategoryName(99));
    }

    [Fact]
    [Trait("Requirement", "FR-09")]
    public async Task Index_OnGetFailure_SetsErrorMessage()
    {
        // Arrange
        var books = Substitute.For<IBookService>();
        books.GetBookListAsync(null, 1).Returns(Task.FromResult(
            ResponseData<ListModel<Book>>.Error("API unavailable")));
        var categories = CreateCategoryService();
        var model = WithPageContext(new IndexModel(books, categories));

        // Act
        await model.OnGetAsync();

        // Assert
        Assert.Equal("API unavailable", model.ErrorMessage);
        Assert.Empty(model.Books);
    }

    [Fact]
    [Trait("Requirement", "FR-10")]
    public async Task Create_OnGet_LoadsCategories()
    {
        // Arrange
        var books = Substitute.For<IBookService>();
        var categories = CreateCategoryService();
        var model = WithPageContext(new CreateModel(books, categories));

        // Act
        await model.OnGetAsync();

        // Assert
        Assert.IsType<SelectList>(model.ViewData["CategoryId"]);
    }

    [Fact]
    [Trait("Requirement", "FR-10")]
    public async Task Create_OnPostInvalidModelState_ReturnsPageAndReloadsCategories()
    {
        // Arrange
        var books = Substitute.For<IBookService>();
        var categories = CreateCategoryService();
        var model = WithPageContext(new CreateModel(books, categories));
        model.ModelState.AddModelError("Book.Name", "required");

        // Act
        var result = await model.OnPostAsync();

        // Assert
        Assert.IsType<PageResult>(result);
        Assert.IsType<SelectList>(model.ViewData["CategoryId"]);
        await books.DidNotReceive().CreateBookAsync(
            Arg.Any<Book>(),
            Arg.Any<IFormFile?>());
    }

    [Fact]
    [Trait("Requirement", "FR-10")]
    public async Task Create_OnPostServiceError_ReturnsPageWithModelError()
    {
        // Arrange
        var books = Substitute.For<IBookService>();
        books.CreateBookAsync(Arg.Any<Book>(), Arg.Any<IFormFile?>())
            .Returns(Task.FromResult(ResponseData<Book>.Error("create failed")));
        var categories = CreateCategoryService();
        var model = WithPageContext(new CreateModel(books, categories));

        // Act
        var result = await model.OnPostAsync();

        // Assert
        Assert.IsType<PageResult>(result);
        Assert.Contains(
            model.ModelState[string.Empty]!.Errors,
            error => error.ErrorMessage == "create failed");
    }

    [Fact]
    [Trait("Requirement", "FR-10")]
    public async Task Create_OnPostSuccess_RedirectsToIndex()
    {
        // Arrange
        var books = Substitute.For<IBookService>();
        books.CreateBookAsync(Arg.Any<Book>(), Arg.Any<IFormFile?>())
            .Returns(Task.FromResult(ResponseData<Book>.Success(CreateBook())));
        var categories = CreateCategoryService();
        var model = WithPageContext(new CreateModel(books, categories));

        // Act
        var result = await model.OnPostAsync();

        // Assert
        var redirect = Assert.IsType<RedirectToPageResult>(result);
        Assert.Equal("./Index", redirect.PageName);
    }

    [Fact]
    [Trait("Requirement", "FR-11")]
    public async Task Edit_OnGetExistingBook_ReturnsPageWithBook()
    {
        // Arrange
        var books = Substitute.For<IBookService>();
        books.GetBookByIdAsync(1)
            .Returns(Task.FromResult(ResponseData<Book>.Success(CreateBook())));
        var categories = CreateCategoryService();
        var model = WithPageContext(new EditModel(books, categories));

        // Act
        var result = await model.OnGetAsync(1);

        // Assert
        Assert.IsType<PageResult>(result);
        Assert.Equal("1984", model.Book.Name);
        Assert.IsType<SelectList>(model.ViewData["CategoryId"]);
    }

    [Fact]
    [Trait("Requirement", "FR-11")]
    public async Task Edit_OnGetMissingBook_ReturnsNotFound()
    {
        // Arrange
        var books = Substitute.For<IBookService>();
        books.GetBookByIdAsync(1)
            .Returns(Task.FromResult(ResponseData<Book>.Error("not found")));
        var categories = CreateCategoryService();
        var model = WithPageContext(new EditModel(books, categories));

        // Act
        var result = await model.OnGetAsync(1);

        // Assert
        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    [Trait("Requirement", "FR-11")]
    public async Task Edit_OnPostInvalidModelState_ReturnsPage()
    {
        // Arrange
        var books = Substitute.For<IBookService>();
        var categories = CreateCategoryService();
        var model = WithPageContext(new EditModel(books, categories));
        model.ModelState.AddModelError("Book.Name", "required");

        // Act
        var result = await model.OnPostAsync();

        // Assert
        Assert.IsType<PageResult>(result);
        await books.DidNotReceive().UpdateBookAsync(
            Arg.Any<int>(),
            Arg.Any<Book>(),
            Arg.Any<IFormFile?>());
    }

    [Fact]
    [Trait("Requirement", "FR-11")]
    public async Task Edit_OnPostSuccess_CallsServiceAndRedirects()
    {
        // Arrange
        var books = Substitute.For<IBookService>();
        var categories = CreateCategoryService();
        var model = WithPageContext(new EditModel(books, categories));
        model.Book = CreateBook();

        // Act
        var result = await model.OnPostAsync();

        // Assert
        await books.Received(1).UpdateBookAsync(1, model.Book, null);
        var redirect = Assert.IsType<RedirectToPageResult>(result);
        Assert.Equal("./Index", redirect.PageName);
    }

    [Fact]
    [Trait("Requirement", "FR-12")]
    public async Task Delete_OnGetExistingBook_ReturnsPageWithCategoryName()
    {
        // Arrange
        var books = Substitute.For<IBookService>();
        books.GetBookByIdAsync(1)
            .Returns(Task.FromResult(ResponseData<Book>.Success(CreateBook())));
        var categories = CreateCategoryService();
        var model = WithPageContext(new DeleteModel(books, categories));

        // Act
        var result = await model.OnGetAsync(1);

        // Assert
        Assert.IsType<PageResult>(result);
        Assert.Equal("Фантастика", model.CategoryName);
    }

    [Fact]
    [Trait("Requirement", "FR-12")]
    public async Task Delete_OnGetMissingBook_ReturnsNotFound()
    {
        // Arrange
        var books = Substitute.For<IBookService>();
        books.GetBookByIdAsync(1)
            .Returns(Task.FromResult(ResponseData<Book>.Error("not found")));
        var categories = CreateCategoryService();
        var model = WithPageContext(new DeleteModel(books, categories));

        // Act
        var result = await model.OnGetAsync(1);

        // Assert
        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    [Trait("Requirement", "FR-12")]
    public async Task Delete_OnPost_CallsServiceAndRedirects()
    {
        // Arrange
        var books = Substitute.For<IBookService>();
        var categories = CreateCategoryService();
        var model = WithPageContext(new DeleteModel(books, categories));

        // Act
        var result = await model.OnPostAsync(1);

        // Assert
        await books.Received(1).DeleteBookAsync(1);
        var redirect = Assert.IsType<RedirectToPageResult>(result);
        Assert.Equal("./Index", redirect.PageName);
    }

    [Fact]
    [Trait("Requirement", "FR-05")]
    public async Task Details_OnGetExistingBook_ReturnsPageWithBookAndCategory()
    {
        // Arrange
        var books = Substitute.For<IBookService>();
        books.GetBookByIdAsync(1)
            .Returns(Task.FromResult(ResponseData<Book>.Success(CreateBook())));
        var categories = CreateCategoryService();
        var model = WithPageContext(new DetailsModel(books, categories));

        // Act
        var result = await model.OnGetAsync(1);

        // Assert
        Assert.IsType<PageResult>(result);
        Assert.Equal("1984", model.Book.Name);
        Assert.Equal("Фантастика", model.CategoryName);
    }

    [Fact]
    [Trait("Requirement", "FR-05")]
    public async Task Details_OnGetMissingBook_ReturnsNotFound()
    {
        // Arrange
        var books = Substitute.For<IBookService>();
        books.GetBookByIdAsync(1)
            .Returns(Task.FromResult(ResponseData<Book>.Error("not found")));
        var categories = CreateCategoryService();
        var model = WithPageContext(new DetailsModel(books, categories));

        // Act
        var result = await model.OnGetAsync(1);

        // Assert
        Assert.IsType<NotFoundResult>(result);
    }
}
