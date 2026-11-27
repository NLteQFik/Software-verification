using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using WEB_453502_ARESHCHANKA.Domain.Entities;
using WEB_453502_ARESHCHANKA.UI.Services.BookService;
using WEB_453502_ARESHCHANKA.UI.Services.CategoryService;

namespace WEB_453502_ARESHCHANKA.UI.Areas.Admin.Pages.Books
{
    public class DeleteModel : PageModel
    {
        private readonly IBookService _bookService;
        private readonly ICategoryService _categoryService;

        public DeleteModel(IBookService bookService, ICategoryService categoryService)
        {
            _bookService = bookService;
            _categoryService = categoryService;
        }

        [BindProperty]
        public Book Book { get; set; } = new();

        public string CategoryName { get; set; } = string.Empty;

        public async Task<IActionResult> OnGetAsync(int id)
        {
            var response = await _bookService.GetBookByIdAsync(id);

            if (!response.Successfull || response.Data is null)
            {
                return NotFound();
            }

            Book = response.Data;

            var categoryResponse = await _categoryService.GetCategoryListAsync();
            CategoryName = categoryResponse.Data?
                .FirstOrDefault(c => c.Id == Book.CategoryId)?.Name
                ?? $"Категория {Book.CategoryId}";

            return Page();
        }

        public async Task<IActionResult> OnPostAsync(int id)
        {
            await _bookService.DeleteBookAsync(id);

            return RedirectToPage("./Index");
        }
    }
}
