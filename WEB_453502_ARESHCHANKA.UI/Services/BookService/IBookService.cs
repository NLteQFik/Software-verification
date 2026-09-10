namespace WEB_453502_ARESHCHANKA.UI.Services.BookService
{
    public interface IBookService
    {
        Task<ResponseData<ListModel<Book>>> GetBookListAsync(string? categoryNormalizedName, int pageNo = 1);

        Task<ResponseData<Book>> GetBookByIdAsync(int id);

        Task UpdateBookAsync(int id, Book book, IFormFile? formFile);

        Task DeleteBookAsync(int id);

        Task<ResponseData<Book>> CreateBookAsync(Book book, IFormFile? formFile);
    }
}
