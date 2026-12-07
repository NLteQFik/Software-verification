using WEB_453502_ARESHCHANKA.Domain.Entities;

namespace WEB_453502_ARESHCHANKA.Tests.Domain;

public sealed class CartTests
{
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
        var cart = new Cart();
        var book = CreateBook();

        cart.AddToCart(book);

        Assert.Single(cart.CartItems);
        Assert.Equal(1, cart.Count);
        Assert.Equal(10m, cart.TotalPrice);
        Assert.Same(book, cart.CartItems[book.Id].Item);
    }

    [Fact]
    [Trait("Requirement", "FR-06")]
    public void AddToCart_ExistingBook_IncrementsQuantityAndKeepsActiveState()
    {
        var cart = new Cart();
        var book = CreateBook(price: 15.50m);
        cart.AddToCart(book);

        cart.AddToCart(book);

        Assert.Single(cart.CartItems);
        Assert.Equal(2, cart.Count);
        Assert.Equal(31.00m, cart.TotalPrice);
    }

    [Fact]
    [Trait("Requirement", "FR-06")]
    public void AddToCart_DifferentBooks_AddsSeparateItemsAndSumsTotal()
    {
        var cart = new Cart();
        var first = CreateBook(1, 10m);
        var second = CreateBook(2, 20m);

        cart.AddToCart(first);
        cart.AddToCart(second);

        Assert.Equal(2, cart.CartItems.Count);
        Assert.Equal(2, cart.Count);
        Assert.Equal(30m, cart.TotalPrice);
    }

    [Fact]
    [Trait("Requirement", "FR-07")]
    public void RemoveItems_ExistingLastItem_TransitionsBackToEmpty()
    {
        var cart = new Cart();
        var book = CreateBook();
        cart.AddToCart(book);

        cart.RemoveItems(book.Id);

        Assert.Empty(cart.CartItems);
        Assert.Equal(0, cart.Count);
        Assert.Equal(0m, cart.TotalPrice);
    }

    [Fact]
    [Trait("Requirement", "FR-07")]
    public void RemoveItems_UnknownId_DoesNotChangeNonEmptyCart()
    {
        var cart = new Cart();
        cart.AddToCart(CreateBook());

        cart.RemoveItems(999);

        Assert.Single(cart.CartItems);
        Assert.Equal(1, cart.Count);
    }

    [Fact]
    [Trait("Requirement", "FR-07")]
    public void ClearAll_ActiveCart_RemovesAllItems()
    {
        var cart = new Cart();
        cart.AddToCart(CreateBook(1));
        cart.AddToCart(CreateBook(2));

        cart.ClearAll();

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
        var cart = new Cart();
        var book = CreateBook(price: 10.5m);

        for (var i = 0; i < quantity; i++)
        {
            cart.AddToCart(book);
        }

        Assert.Equal(expectedTotal, cart.TotalPrice);
        Assert.Equal(quantity, cart.Count);
    }
}
