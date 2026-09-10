using Microsoft.AspNetCore.Mvc;
using WEB_453502_ARESHCHANKA.UI.Services.CategoryService;

namespace WEB_453502_ARESHCHANKA.UI.Controllers
{
    public class BookController : Controller
    {
        private IBookService _bookService;
        private ICategoryService _categoryService;

        public BookController(IBookService bookService, ICategoryService categoryService)
        {
            _bookService = bookService;
            _categoryService = categoryService;
        }

        public async Task<IActionResult> Index(string? category, int pageNo = 1)
        {
            var bookResponse = await _bookService.GetBookListAsync(category, pageNo);

            if (!bookResponse.Successfull)
            {
                return View(new ListModel<Book>());
            }

            var listModel = bookResponse.Data ?? new ListModel<Book>();

            var categoryResponse = await _categoryService.GetCategoryListAsync();
            if (categoryResponse.Successfull)
            {
                ViewBag.Categories = categoryResponse.Data;
            }

            if (!string.IsNullOrEmpty(category))
            {
                var currentCategory = categoryResponse.Data?.FirstOrDefault(c => c.NormalizedName == category);
                ViewBag.CurrentCategory = currentCategory?.Name ?? "Все книги";
            }
            else
            {
                ViewBag.CurrentCategory = "Все книги";
            }

            ViewBag.CurrentCategoryNormalizedName = category;

            return View(listModel);
        }
    }
}
