using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WEB_453502_ARESHCHANKA.UI.Extensions;
using WEB_453502_ARESHCHANKA.UI.Services.CategoryService;

namespace WEB_453502_ARESHCHANKA.UI.Controllers
{
    [Authorize]
    public class BookController : Controller
    {
        private IBookService _bookService;
        private ICategoryService _categoryService;

        public BookController(IBookService bookService, ICategoryService categoryService)
        {
            _bookService = bookService;
            _categoryService = categoryService;
        }

        [HttpGet("Catalog/{category?}", Name = "catalog")]
        public async Task<IActionResult> Index(string? category, int pageNo = 1)
        {
            ViewBag.CurrentCategoryNormalizedName = category;
            var isAjaxRequest = Request.IsAjaxRequest();

            if (!isAjaxRequest)
            {
                var categoryResponse = await _categoryService.GetCategoryListAsync();

                if (!categoryResponse.Successfull)
                {
                    return NotFound(categoryResponse.ErrorMessage);
                }

                ViewBag.Categories = categoryResponse.Data;

                var currentCategory = category == null
                    ? "Все книги"
                    : categoryResponse.Data?
                        .FirstOrDefault(c => c.NormalizedName == category)?.Name
                        ?? "Все книги";

                ViewBag.CurrentCategory = currentCategory;
            }

            var bookResponse = await _bookService.GetBookListAsync(category, pageNo);

            if (!bookResponse.Successfull)
            {
                return NotFound(bookResponse.ErrorMessage);
            }

            var listModel = bookResponse.Data ?? new ListModel<Book>();

            if (isAjaxRequest)
            {
                return PartialView("_ListPartial", listModel);
            }

            return View(listModel);
        }
    }
}
