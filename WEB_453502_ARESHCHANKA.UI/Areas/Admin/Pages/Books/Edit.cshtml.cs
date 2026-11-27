using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using WEB_453502_ARESHCHANKA.Domain.Entities;
using WEB_453502_ARESHCHANKA.UI.Services.BookService;
using WEB_453502_ARESHCHANKA.UI.Services.CategoryService;

namespace WEB_453502_ARESHCHANKA.UI.Areas.Admin.Pages.Books
{
    public class EditModel : PageModel
    {
        private readonly IBookService _bookService;
        private readonly ICategoryService _categoryService;

        public EditModel(IBookService bookService, ICategoryService categoryService)
        {
            _bookService = bookService;
            _categoryService = categoryService;
        }

        [BindProperty]
        public Book Book { get; set; } = new();

        [BindProperty]
        public IFormFile? Image { get; set; }

        public async Task<IActionResult> OnGetAsync(int id)
        {
            var response = await _bookService.GetBookByIdAsync(id);

            if (!response.Successfull || response.Data is null)
            {
                return NotFound();
            }

            Book = response.Data;
            await LoadCategoriesAsync();

            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                await LoadCategoriesAsync();
                return Page();
            }

            await _bookService.UpdateBookAsync(Book.Id, Book, Image);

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
