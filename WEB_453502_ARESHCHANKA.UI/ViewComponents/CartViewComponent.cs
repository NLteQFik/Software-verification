using Microsoft.AspNetCore.Mvc;

namespace WEB_453502_ARESHCHANKA.UI.ViewComponents
{
    public class CartViewComponent : ViewComponent
    {
        public IViewComponentResult Invoke()
        {
            return View();
        }
    }
}