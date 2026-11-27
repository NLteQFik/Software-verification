using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WEB_453502_ARESHCHANKA.Domain.Entities;
using WEB_453502_ARESHCHANKA.UI.Services.BookService;

namespace WEB_453502_ARESHCHANKA.UI.Controllers
{
    [Authorize]
    public class CartController : Controller
    {
        private readonly IBookService _bookService;
        private readonly Cart _cart;

        public CartController(IBookService bookService, Cart cart)
        {
            _bookService = bookService;
            _cart = cart;
        }

        [Route("[controller]/add/{id:int}", Name = "cart-add")]
        public async Task<IActionResult> Add(int id, string? returnUrl)
        {
            var response = await _bookService.GetBookByIdAsync(id);

            if (response.Successfull && response.Data is not null)
            {
                _cart.AddToCart(response.Data);
            }

            return RedirectToLocal(returnUrl);
        }

        [Route("[controller]/remove/{id:int}", Name = "cart-remove")]
        public IActionResult Remove(int id, string? returnUrl)
        {
            _cart.RemoveItems(id);

            return RedirectToLocal(returnUrl);
        }

        [Route("[controller]/clear", Name = "cart-clear")]
        public IActionResult Clear(string? returnUrl)
        {
            _cart.ClearAll();

            return RedirectToLocal(returnUrl);
        }

        private IActionResult RedirectToLocal(string? returnUrl)
        {
            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToRoute("catalog");
        }
    }
}
