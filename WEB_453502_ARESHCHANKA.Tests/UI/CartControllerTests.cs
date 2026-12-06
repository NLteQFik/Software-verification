using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Routing;
using NSubstitute;
using WEB_453502_ARESHCHANKA.Domain.Entities;
using WEB_453502_ARESHCHANKA.Domain.Models;
using WEB_453502_ARESHCHANKA.UI.Controllers;
using WEB_453502_ARESHCHANKA.UI.Services.BookService;

namespace WEB_453502_ARESHCHANKA.Tests.UI;

public sealed class CartControllerTests
{
    private static Book CreateBook(int id = 1, decimal price = 10m) => new()
    {
        Id = id,
        Name = $"Book {id}",
        Author = "Author",
        Description = "Description",
        Price = price
    };

    private static CartController CreateController(
        IBookService books,
        Cart cart)
    {
        var httpContext = new DefaultHttpContext();
        var controller = new CartController(books, cart)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = httpContext
            }
        };

        controller.Url = new UrlHelper(new ActionContext
        {
            HttpContext = httpContext,
            RouteData = new RouteData(),
            ActionDescriptor = new ActionDescriptor()
        });

        return controller;
    }

    [Fact]
    [Trait("Requirement", "FR-06")]
    public async Task Add_ExistingBook_AddsToCartAndRedirectsToLocalUrl()
    {
        // Arrange
        var books = Substitute.For<IBookService>();
        var cart = new Cart();
        var book = CreateBook();
        books.GetBookByIdAsync(book.Id)
            .Returns(Task.FromResult(ResponseData<Book>.Success(book)));
        var controller = CreateController(books, cart);

        // Act
        var result = await controller.Add(book.Id, "/Catalog");

        // Assert
        Assert.Single(cart.CartItems);
        var redirect = Assert.IsType<RedirectResult>(result);
        Assert.Equal("/Catalog", redirect.Url);
    }

    [Fact]
    [Trait("Requirement", "FR-06")]
    public async Task Add_WithoutReturnUrl_RedirectsToCatalogRoute()
    {
        // Arrange
        var books = Substitute.For<IBookService>();
        var cart = new Cart();
        var book = CreateBook();
        books.GetBookByIdAsync(book.Id)
            .Returns(Task.FromResult(ResponseData<Book>.Success(book)));
        var controller = CreateController(books, cart);

        // Act
        var result = await controller.Add(book.Id, null);

        // Assert
        var redirect = Assert.IsType<RedirectToRouteResult>(result);
        Assert.Equal("catalog", redirect.RouteName);
    }

    [Fact]
    [Trait("Requirement", "FR-06")]
    public async Task Add_ExternalReturnUrl_DoesNotRedirectOutsideSite()
    {
        // Arrange
        var books = Substitute.For<IBookService>();
        var cart = new Cart();
        var book = CreateBook();
        books.GetBookByIdAsync(book.Id)
            .Returns(Task.FromResult(ResponseData<Book>.Success(book)));
        var controller = CreateController(books, cart);

        // Act
        var result = await controller.Add(book.Id, "https://evil.example");

        // Assert
        var redirect = Assert.IsType<RedirectToRouteResult>(result);
        Assert.Equal("catalog", redirect.RouteName);
    }

    [Fact]
    [Trait("Requirement", "FR-06")]
    public async Task Add_SameBookTwice_IncrementsQuantity()
    {
        // Arrange
        var books = Substitute.For<IBookService>();
        var cart = new Cart();
        var book = CreateBook();
        books.GetBookByIdAsync(book.Id)
            .Returns(Task.FromResult(ResponseData<Book>.Success(book)));
        var controller = CreateController(books, cart);

        // Act
        await controller.Add(book.Id, "/Catalog");
        await controller.Add(book.Id, "/Catalog");

        // Assert
        Assert.Single(cart.CartItems);
        Assert.Equal(2, cart.Count);
    }

    [Fact]
    [Trait("Requirement", "FR-06")]
    public async Task Add_UnavailableBook_DoesNotChangeCart()
    {
        // Arrange: фиксирует текущее поведение; исправление — ISSUE-001.
        var books = Substitute.For<IBookService>();
        var cart = new Cart();
        books.GetBookByIdAsync(1)
            .Returns(Task.FromResult(ResponseData<Book>.Error("not found")));
        var controller = CreateController(books, cart);

        // Act
        var result = await controller.Add(1, "/Catalog");

        // Assert
        Assert.Empty(cart.CartItems);
        Assert.IsType<RedirectResult>(result);
    }

    [Fact]
    [Trait("Requirement", "FR-07")]
    public void Remove_ExistingItem_RemovesItAndRedirects()
    {
        // Arrange
        var books = Substitute.For<IBookService>();
        var cart = new Cart();
        var book = CreateBook();
        cart.AddToCart(book);
        var controller = CreateController(books, cart);

        // Act
        var result = controller.Remove(book.Id, "/Catalog");

        // Assert
        Assert.Empty(cart.CartItems);
        Assert.IsType<RedirectResult>(result);
    }

    [Fact]
    [Trait("Requirement", "FR-07")]
    public void Remove_UnknownItem_KeepsOtherItems()
    {
        // Arrange
        var books = Substitute.For<IBookService>();
        var cart = new Cart();
        cart.AddToCart(CreateBook());
        var controller = CreateController(books, cart);

        // Act
        controller.Remove(999, "/Catalog");

        // Assert
        Assert.Single(cart.CartItems);
    }

    [Fact]
    [Trait("Requirement", "FR-07")]
    public void Clear_NonEmptyCart_RemovesAllItems()
    {
        // Arrange
        var books = Substitute.For<IBookService>();
        var cart = new Cart();
        cart.AddToCart(CreateBook(1));
        cart.AddToCart(CreateBook(2));
        var controller = CreateController(books, cart);

        // Act
        var result = controller.Clear("/Catalog");

        // Assert
        Assert.Empty(cart.CartItems);
        Assert.IsType<RedirectResult>(result);
    }

    [Fact]
    [Trait("Requirement", "FR-06")]
    public async Task Add_BookServiceNetworkError_DoesNotThrow()
    {
        // Arrange
        var books = Substitute.For<IBookService>();
        var cart = new Cart();
        books.GetBookByIdAsync(Arg.Any<int>())
            .Returns(Task.FromResult(ResponseData<Book>.Error("network")));
        var controller = CreateController(books, cart);

        // Act
        var result = await controller.Add(1, null);

        // Assert
        Assert.Empty(cart.CartItems);
        Assert.IsType<RedirectToRouteResult>(result);
    }
}
