using Microsoft.AspNetCore.Mvc.RazorPages;
using WEB_453502_ARESHCHANKA.Domain.Entities;
using WEB_453502_ARESHCHANKA.UI.Services.BookService;
using WEB_453502_ARESHCHANKA.UI.Services.CategoryService;

namespace WEB_453502_ARESHCHANKA.UI.Areas.Admin.Pages.Books
{
    public class IndexModel : PageModel
    {
        private readonly IBookService _bookService;
        private readonly ICategoryService _categoryService;

        public IndexModel(IBookService bookService, ICategoryService categoryService)
        {
            _bookService = bookService;
            _categoryService = categoryService;
        }

        public List<Book> Books { get; set; } = new();
        public Dictionary<int, string> CategoryNames { get; set; } = new();
        public int CurrentPage { get; set; } = 1;
        public int TotalPages { get; set; } = 1;
        public string? ErrorMessage { get; set; }

        public async Task OnGetAsync(int pageNo = 1)
        {
            var bookResponse = await _bookService.GetBookListAsync(null, pageNo);

            if (bookResponse.Successfull && bookResponse.Data is not null)
            {
                Books = bookResponse.Data.Items;
                CurrentPage = bookResponse.Data.CurrentPage;
                TotalPages = bookResponse.Data.TotalPages;
            }
            else
            {
                ErrorMessage = bookResponse.ErrorMessage ?? "Не удалось загрузить список книг";
            }

            var categoryResponse = await _categoryService.GetCategoryListAsync();

            if (categoryResponse.Successfull && categoryResponse.Data is not null)
            {
                CategoryNames = categoryResponse.Data.ToDictionary(c => c.Id, c => c.Name);
            }
        }

        public string GetCategoryName(int categoryId)
        {
            return CategoryNames.TryGetValue(categoryId, out var name)
                ? name
                : $"Категория {categoryId}";
        }
    }
}
