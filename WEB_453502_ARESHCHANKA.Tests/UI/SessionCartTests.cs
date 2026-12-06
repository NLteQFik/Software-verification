using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using WEB_453502_ARESHCHANKA.Domain.Entities;
using WEB_453502_ARESHCHANKA.UI.Extensions;
using WEB_453502_ARESHCHANKA.UI.Services.CartService;
using WEB_453502_ARESHCHANKA.Tests.TestInfrastructure;

namespace WEB_453502_ARESHCHANKA.Tests.UI;

public sealed class SessionCartTests
{
    private static Book CreateBook(int id = 1, decimal price = 10m) => new()
    {
        Id = id,
        Name = $"Book {id}",
        Author = "Author",
        Description = "Description",
        Price = price
    };

    [Fact]
    [Trait("Requirement", "FR-06")]
    public void AddToCart_SavesCartInSession()
    {
        // Arrange
        var session = new TestSession();
        var cart = new SessionCart(session);
        var book = CreateBook();

        // Act
        cart.AddToCart(book);

        // Assert
        var stored = session.Get<Cart>("cart");
        Assert.NotNull(stored);
        Assert.Single(stored.CartItems);
        Assert.Equal(1, stored.Count);
    }

    [Fact]
    [Trait("Requirement", "FR-07")]
    public void RemoveItems_SavesEmptyCartInSession()
    {
        // Arrange
        var session = new TestSession();
        var cart = new SessionCart(session);
        var book = CreateBook();
        cart.AddToCart(book);

        // Act
        cart.RemoveItems(book.Id);

        // Assert
        var stored = session.Get<Cart>("cart");
        Assert.NotNull(stored);
        Assert.Empty(stored.CartItems);
    }

    [Fact]
    [Trait("Requirement", "FR-07")]
    public void ClearAll_SavesEmptyCartInSession()
    {
        // Arrange
        var session = new TestSession();
        var cart = new SessionCart(session);
        cart.AddToCart(CreateBook(1));
        cart.AddToCart(CreateBook(2));

        // Act
        cart.ClearAll();

        // Assert
        var stored = session.Get<Cart>("cart");
        Assert.NotNull(stored);
        Assert.Empty(stored.CartItems);
    }

    [Fact]
    [Trait("Requirement", "FR-06")]
    public void GetCart_RestoresSavedItems()
    {
        // Arrange
        var session = new TestSession();
        var firstCart = new SessionCart(session);
        firstCart.AddToCart(CreateBook());

        var httpContext = new DefaultHttpContext { Session = session };
        var accessor = new HttpContextAccessor { HttpContext = httpContext };
        var services = new ServiceCollection()
            .AddSingleton<IHttpContextAccessor>(accessor)
            .BuildServiceProvider();

        // Act
        var restored = SessionCart.GetCart(services);

        // Assert
        Assert.Single(restored.CartItems);
        Assert.Equal(1, restored.Count);
    }

    [Fact]
    [Trait("Requirement", "FR-06")]
    public void GetCart_WithoutSession_ThrowsInvalidOperationException()
    {
        // Arrange
        var accessor = new HttpContextAccessor { HttpContext = null };
        var services = new ServiceCollection()
            .AddSingleton<IHttpContextAccessor>(accessor)
            .BuildServiceProvider();

        // Act & Assert
        Assert.Throws<InvalidOperationException>(() => SessionCart.GetCart(services));
    }

    [Fact]
    [Trait("Requirement", "FR-06")]
    public void GetCart_EmptySession_ReturnsEmptyCart()
    {
        // Arrange
        var session = new TestSession();
        var httpContext = new DefaultHttpContext { Session = session };
        var accessor = new HttpContextAccessor { HttpContext = httpContext };
        var services = new ServiceCollection()
            .AddSingleton<IHttpContextAccessor>(accessor)
            .BuildServiceProvider();

        // Act
        var cart = SessionCart.GetCart(services);

        // Assert
        Assert.Empty(cart.CartItems);
        Assert.Equal(0, cart.Count);
    }
}
