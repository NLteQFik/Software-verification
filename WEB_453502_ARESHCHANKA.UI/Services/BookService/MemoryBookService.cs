using WEB_453502_ARESHCHANKA.UI.Services.CategoryService;

namespace WEB_453502_ARESHCHANKA.UI.Services.BookService
{
    public class MemoryBookService : IBookService
    {
        private List<Book> _books;
        private List<Category> _categories;
        private int _itemsPerPage;

        public MemoryBookService(ICategoryService categoryService, IConfiguration config)
        {
            _categories = categoryService.GetCategoryListAsync()
                                                    .Result
                                                    .Data 
                                                    ?? new List<Category>();

            _itemsPerPage = config.GetValue<int>("ItemsPerPage", 3);

            SetupData();
        }

        private void SetupData()
        {
            // Вспомогательный метод для поиска категории по NormalizedName
            Category GetCategory(string normalName) =>
                _categories.FirstOrDefault(c => c.NormalizedName == normalName)
                ?? new Category { Name = "Без категории", NormalizedName = "bez-kategorii" };

            _books = new List<Book>()
            {
                new Book
                    {
                        Id = 1,
                        Name = "1984",
                        Author = "Джордж Оруэлл",
                        Description = "Антиутопический роман Джорджа Оруэлла.",
                        Price = 15.99m,
                        Image = "Images/1984.jpg",
                        MimeType = "image/jpeg",
                        Category = GetCategory("fantasy"),
                        CategoryId = GetCategory("fantasy").Id
                    },
                new Book
                    {
                        Id = 2,
                        Name = "Мастер и Маргарита",
                        Author = "Михаил Булгаков",
                        Description = "Роман Михаила Булгакова о любви и дьяволе.",
                        Price = 20.50m,
                        Image = "Images/master.jpg",
                        MimeType = "image/jpeg",
                        Category = GetCategory("romance"),
                        CategoryId = GetCategory("romance").Id
                    },
                new Book
                    {
                        Id = 3,
                        Name = "Убийство в Восточном экспрессе",
                        Author = "Агата Кристи",
                        Description = "Детектив Агаты Кристи.",
                        Price = 12.30m,
                        Image = "Images/orient_express.jpg",
                        MimeType = "image/jpeg",
                        Category = GetCategory("detective"),
                        CategoryId = GetCategory("detective").Id
                    },
                new Book
                    {
                        Id = 4,
                        Name = "Краткая история времени",
                        Author = "Стивен Хокинг",
                        Description = "Научно-популярная книга Стивена Хокинга.",
                        Price = 25.00m,
                        Image = "Images/time.jpg",
                        MimeType = "image/jpeg",
                        Category = GetCategory("science"),
                        CategoryId = GetCategory("science").Id
                    },
                new Book
                    {
                        Id = 5,
                        Name = "Евгений Онегин",
                        Author = "Александр Пушкин",
                        Description = "Роман в стихах Александра Пушкина.",
                        Price = 10.00m,
                        Image = "Images/onegin.jpg",
                        MimeType = "image/jpeg",
                        Category = GetCategory("poetry"),
                        CategoryId = GetCategory("poetry").Id
                    },
                new Book
                    {
                        Id = 6,
                        Name = "Солярис",
                        Author = "Станислав Лем",
                        Description = "Фантастический роман Станислава Лема.",
                        Price = 18.40m,
                        Image = "Images/solaris.jpg",
                        MimeType = "image/jpeg",
                        Category = GetCategory("fantasy"),
                        CategoryId = GetCategory("fantasy").Id
                    },
                new Book
                    {
                        Id = 7,
                        Name = "Понедельник начинается в субботу",
                        Author = "Аркадий и Борис Стругацкие",
                        Description = "Фантастическая юмористическая повесть братьев Стругацких.",
                        Price = 26.40m,
                        Image = "Images/abs_pns.jpg",
                        MimeType = "image/jpeg",
                        Category = GetCategory("fantasy"),
                        CategoryId = GetCategory("fantasy").Id
                    },
            };
        }

        public Task<ResponseData<ListModel<Book>>> GetBookListAsync(string? categoryNormalizedName, int pageNo = 1)
        {
            var filteredBooks = string.IsNullOrEmpty(categoryNormalizedName)
                ? _books
                : _books.Where(b => b.Category != null && b.Category.NormalizedName == categoryNormalizedName)
                        .ToList();

            var totalCount = filteredBooks.Count();

            var totalPages = (int)Math.Ceiling(totalCount / (double)_itemsPerPage);

            if (pageNo < 1) pageNo = 1;
            if (totalPages > 0 && pageNo > totalPages) pageNo = totalPages;

            var items = filteredBooks
                .Skip((pageNo - 1) * _itemsPerPage)
                .Take(_itemsPerPage)
                .ToList();

            var listModel = new ListModel<Book>
            {
                Items = items,
                CurrentPage = pageNo,
                TotalPages = totalPages
            };

            return Task.FromResult(ResponseData<ListModel<Book>>.Success(listModel));
        }

        public Task<ResponseData<Book>> GetBookByIdAsync(int id)
        {
            var book = _books.FirstOrDefault(b => b.Id == id);
            if (book == null)
                return Task.FromResult(ResponseData<Book>.Error("Книга не найдена"));
            return Task.FromResult(ResponseData<Book>.Success(book));
        }

        public Task UpdateBookAsync(int id, Book book, IFormFile? formFile)
        {
            return Task.CompletedTask;
        }

        public Task DeleteBookAsync(int id)
        {
            return Task.CompletedTask;
        }

        public Task<ResponseData<Book>> CreateBookAsync(Book book, IFormFile? formFile)
        {
            return Task.FromResult(ResponseData<Book>.Success(book));
        }
    }
}
