using WEB_453502_ARESHCHANKA.UI.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Diagnostics;

namespace WEB_453502_ARESHCHANKA.UI.Controllers
{
    public class HomeController : Controller
    {
        private List<ListDemo> GetDemoItems()
        {
            return new List<ListDemo>
            {
                new ListDemo { Id = 1, Name = "Item 1" },
                new ListDemo { Id = 2, Name = "Item 2" },
                new ListDemo { Id = 3, Name = "Item 3" }
            };
        }

        public IActionResult Index()
        {
            ViewData["Title"] = "Лабораторная работа №2";

            var items = GetDemoItems();
            var selectList = new SelectList(items, nameof(ListDemo.Id), nameof(ListDemo.Name));

            var model = new IndexViewModel
            {
                Items = selectList,
                SelectedItemId = null
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Index(IndexViewModel model)
        {
            var items = GetDemoItems();
            model.Items = new SelectList(items, nameof(ListDemo.Id), nameof(ListDemo.Name));

            return View(model);
        }
    }
}
