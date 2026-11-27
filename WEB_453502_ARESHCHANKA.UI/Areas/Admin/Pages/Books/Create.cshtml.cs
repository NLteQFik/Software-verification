using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using WEB_453502_ARESHCHANKA.Domain.Entities;
using WEB_453502_ARESHCHANKA.UI.Services.BookService;
using WEB_453502_ARESHCHANKA.UI.Services.CategoryService;

namespace WEB_453502_ARESHCHANKA.UI.Areas.Admin.Pages.Books
{
    public class CreateModel : PageModel
    {
        private readonly IBookService _bookService;
        private readonly ICategoryService _categoryService;

        public CreateModel(IBookService bookService, ICategoryService categoryService)
        {
            _bookService = bookService;
            _categoryService = categoryService;
        }

        [BindProperty]
        public Book Book { get; set; } = new();

        [BindProperty]
        public IFormFile? Image { get; set; }

        public async Task OnGetAsync()
        {
            await LoadCategoriesAsync();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                await LoadCategoriesAsync();
                return Page();
            }

            var response = await _bookService.CreateBookAsync(Book, Image);

            if (!response.Successfull)
            {
                ModelState.AddModelError(
                    string.Empty,
                    response.ErrorMessage ?? "Не удалось создать книгу");

                await LoadCategoriesAsync();
                return Page();
            }

            return RedirectToPage("./Index");
        }

        private async Task LoadCategoriesAsync()
        {
            var response = await _categoryService.GetCategoryListAsync();
            var categories = response.Successfull && response.Data is not null
                ? response.Data
                : new List<Category>();

            ViewData["CategoryId"] = new SelectList(
                categories,
                nameof(Category.Id),
                nameof(Category.Name));
        }
    }
}
