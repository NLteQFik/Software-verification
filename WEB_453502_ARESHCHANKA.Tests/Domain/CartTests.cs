using WEB_453502_ARESHCHANKA.Domain.Entities;

namespace WEB_453502_ARESHCHANKA.Tests.Domain;

public sealed class CartTests
{
    // Состояния корзины в терминах лабораторной: Empty -> Active -> Empty.
    private static Book CreateBook(int id = 1, decimal price = 10m)
    {
        return new Book
        {
            Id = id,
            Name = $"Book {id}",
            Author = "Author",
            Description = "Description",
            Price = price
        };
    }

    [Fact]
    [Trait("Requirement", "FR-06")]
    public void AddToCart_NewBook_TransitionsFromEmptyToActive()
    {
        // Arrange
        var cart = new Cart();
        var book = CreateBook();

        // Act
        cart.AddToCart(book);

        // Assert
        Assert.Single(cart.CartItems);
        Assert.Equal(1, cart.Count);
        Assert.Equal(10m, cart.TotalPrice);
        Assert.Same(book, cart.CartItems[book.Id].Item);
    }

    [Fact]
    [Trait("Requirement", "FR-06")]
    public void AddToCart_ExistingBook_IncrementsQuantityAndKeepsActiveState()
    {
        // Arrange
        var cart = new Cart();
        var book = CreateBook(price: 15.50m);
        cart.AddToCart(book);

        // Act
        cart.AddToCart(book);

        // Assert
        Assert.Single(cart.CartItems);
        Assert.Equal(2, cart.Count);
        Assert.Equal(31.00m, cart.TotalPrice);
    }

    [Fact]
    [Trait("Requirement", "FR-06")]
    public void AddToCart_DifferentBooks_AddsSeparateItemsAndSumsTotal()
    {
        // Arrange
        var cart = new Cart();
        var first = CreateBook(1, 10m);
        var second = CreateBook(2, 20m);

        // Act
        cart.AddToCart(first);
        cart.AddToCart(second);

        // Assert
        Assert.Equal(2, cart.CartItems.Count);
        Assert.Equal(2, cart.Count);
        Assert.Equal(30m, cart.TotalPrice);
    }

    [Fact]
    [Trait("Requirement", "FR-07")]
    public void RemoveItems_ExistingLastItem_TransitionsBackToEmpty()
    {
        // Arrange
        var cart = new Cart();
        var book = CreateBook();
        cart.AddToCart(book);

        // Act
        cart.RemoveItems(book.Id);

        // Assert
        Assert.Empty(cart.CartItems);
        Assert.Equal(0, cart.Count);
        Assert.Equal(0m, cart.TotalPrice);
    }

    [Fact]
    [Trait("Requirement", "FR-07")]
    public void RemoveItems_UnknownId_DoesNotChangeNonEmptyCart()
    {
        // Arrange
        var cart = new Cart();
        cart.AddToCart(CreateBook());

        // Act
        cart.RemoveItems(999);

        // Assert
        Assert.Single(cart.CartItems);
        Assert.Equal(1, cart.Count);
    }

    [Fact]
    [Trait("Requirement", "FR-07")]
    public void ClearAll_ActiveCart_RemovesAllItems()
    {
        // Arrange
        var cart = new Cart();
        cart.AddToCart(CreateBook(1));
        cart.AddToCart(CreateBook(2));

        // Act
        cart.ClearAll();

        // Assert
        Assert.Empty(cart.CartItems);
        Assert.Equal(0, cart.Count);
        Assert.Equal(0m, cart.TotalPrice);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 10.5)]
    [InlineData(3, 31.5)]
    [Trait("Requirement", "FR-08")]
    public void TotalPrice_ForGivenBookCount_ReturnsExpectedAmount(
        int quantity,
        decimal expectedTotal)
    {
        // Arrange
        var cart = new Cart();
        var book = CreateBook(price: 10.5m);

        // Act
        for (var i = 0; i < quantity; i++)
        {
            cart.AddToCart(book);
        }

        // Assert
        Assert.Equal(expectedTotal, cart.TotalPrice);
        Assert.Equal(quantity, cart.Count);
    }
}
