using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;
using WEB_453502_ARESHCHANKA.Domain.Entities;
using WEB_453502_ARESHCHANKA.Domain.Models;
using WEB_453502_ARESHCHANKA.UI.Controllers;
using WEB_453502_ARESHCHANKA.UI.Services.BookService;
using WEB_453502_ARESHCHANKA.UI.Services.CategoryService;

namespace WEB_453502_ARESHCHANKA.Tests
{
    public class BookControllerTests
    {
        [Fact]
        public async Task Index_ReturnsNotFound_WhenCategoryServiceFails()
        {
            var bookService = Substitute.For<IBookService>();
            var categoryService = Substitute.For<ICategoryService>();
            categoryService
                .GetCategoryListAsync()
                .Returns(Task.FromResult(
                    ResponseData<List<Category>>.Error("Категории недоступны")));

            var controller = CreateController(bookService, categoryService);

            var result = await controller.Index(null);

            var notFound = Assert.IsType<NotFoundObjectResult>(result);
            Assert.Equal("Категории недоступны", notFound.Value);
            await bookService.DidNotReceive().GetBookListAsync(
                Arg.Any<string?>(),
                Arg.Any<int>());
        }

        [Fact]
        public async Task Index_ReturnsNotFound_WhenBookServiceFails()
        {
            var bookService = Substitute.For<IBookService>();
            var categoryService = Substitute.For<ICategoryService>();
            var categories = new List<Category>
            {
                new() { Id = 1, Name = "Фантастика", NormalizedName = "fantasy" }
            };

            categoryService
                .GetCategoryListAsync()
                .Returns(Task.FromResult(
                    ResponseData<List<Category>>.Success(categories)));
            bookService
                .GetBookListAsync(Arg.Any<string?>(), Arg.Any<int>())
                .Returns(Task.FromResult(
                    ResponseData<ListModel<Book>>.Error("Книги недоступны")));

            var controller = CreateController(bookService, categoryService);

            var result = await controller.Index("fantasy");

            var notFound = Assert.IsType<NotFoundObjectResult>(result);
            Assert.Equal("Книги недоступны", notFound.Value);
        }

        [Fact]
        public async Task Index_PassesCategoriesAndModelToView()
        {
            var bookService = Substitute.For<IBookService>();
            var categoryService = Substitute.For<ICategoryService>();
            var categories = new List<Category>
            {
                new() { Id = 1, Name = "Фантастика", NormalizedName = "fantasy" }
            };
            var listModel = new ListModel<Book>
            {
                Items = new List<Book>
                {
                    new() { Id = 1, Name = "1984" }
                },
                CurrentPage = 1,
                TotalPages = 1
            };

            categoryService
                .GetCategoryListAsync()
                .Returns(Task.FromResult(
                    ResponseData<List<Category>>.Success(categories)));
            bookService
                .GetBookListAsync(Arg.Any<string?>(), Arg.Any<int>())
                .Returns(Task.FromResult(
                    ResponseData<ListModel<Book>>.Success(listModel)));

            var controller = CreateController(bookService, categoryService);

            var result = await controller.Index("fantasy");

            var view = Assert.IsType<ViewResult>(result);
            Assert.Same(categories, controller.ViewData["Categories"]);
            Assert.Equal("Фантастика", controller.ViewData["CurrentCategory"]);
            Assert.Same(listModel, view.Model);
        }

        [Theory]
        [InlineData(null, "Все книги")]
        [InlineData("fantasy", "Фантастика")]
        public async Task Index_SetsCurrentCategory(
            string? category,
            string expectedCategory)
        {
            var bookService = Substitute.For<IBookService>();
            var categoryService = Substitute.For<ICategoryService>();
            var categories = new List<Category>
            {
                new() { Id = 1, Name = "Фантастика", NormalizedName = "fantasy" }
            };
            var listModel = new ListModel<Book>();

            categoryService
                .GetCategoryListAsync()
                .Returns(Task.FromResult(
                    ResponseData<List<Category>>.Success(categories)));
            bookService
                .GetBookListAsync(Arg.Any<string?>(), Arg.Any<int>())
                .Returns(Task.FromResult(
                    ResponseData<ListModel<Book>>.Success(listModel)));

            var controller = CreateController(bookService, categoryService);

            await controller.Index(category);

            Assert.Equal(expectedCategory, controller.ViewData["CurrentCategory"]);
        }

        private static BookController CreateController(
            IBookService bookService,
            ICategoryService categoryService)
        {
            return new BookController(bookService, categoryService)
            {
                ControllerContext = new ControllerContext
                {
                    HttpContext = new DefaultHttpContext()
                }
            };
        }
    }
}
