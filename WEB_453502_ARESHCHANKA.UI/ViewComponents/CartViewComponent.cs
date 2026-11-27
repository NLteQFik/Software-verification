using Microsoft.AspNetCore.Mvc;
using WEB_453502_ARESHCHANKA.Domain.Entities;

namespace WEB_453502_ARESHCHANKA.UI.ViewComponents
{
    public class CartViewComponent : ViewComponent
    {
        private readonly Cart _cart;

        public CartViewComponent(Cart cart)
        {
            _cart = cart;
        }

        public IViewComponentResult Invoke()
        {
            return View(_cart);
        }
    }
}
