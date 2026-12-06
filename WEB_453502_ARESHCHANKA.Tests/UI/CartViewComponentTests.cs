using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewComponents;
using WEB_453502_ARESHCHANKA.Domain.Entities;
using WEB_453502_ARESHCHANKA.UI.ViewComponents;

namespace WEB_453502_ARESHCHANKA.Tests.UI;

public sealed class CartViewComponentTests
{
    [Fact]
    [Trait("Requirement", "FR-08")]
    public void Invoke_ReturnsViewWithCartModel()
    {
        // Arrange
        var cart = new Cart();
        cart.AddToCart(new Book { Id = 1, Name = "Book", Price = 10 });
        var component = new CartViewComponent(cart);

        // Act
        var result = component.Invoke();

        // Assert
        var view = Assert.IsType<ViewViewComponentResult>(result);
        Assert.Same(cart, view.ViewData!.Model);
    }
}
