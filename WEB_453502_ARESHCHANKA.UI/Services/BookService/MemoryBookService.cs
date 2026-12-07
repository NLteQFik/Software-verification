using WEB_453502_ARESHCHANKA.UI.Services.CategoryService;

namespace WEB_453502_ARESHCHANKA.UI.Services.BookService
{
    public class MemoryBookService : IBookService
    {
        private List<Book> _books = new();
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
            Category GetCategory(string normalName) =>
                _categories.FirstOrDefault(c => c.NormalizedName == normalName)
                ?? new Category { Name = "Без категории", NormalizedName = "without-category" };

            _books = new List<Book>()
            {
                new Book
                {
                    Id = 1,
                    Name = "1984",
                    Author = "Джордж Оруэлл",
                    Description = "Антиутопический роман о тоталитарном обществе и свободе личности.",
                    Price = 15.99m,
                    Image = "Images/1984.jpg",
                    MimeType = "image/jpeg",
                    Category = GetCategory("fantasy"),
                    CategoryId = GetCategory("fantasy").Id
                },
                new Book
                {
                    Id = 2,
                    Name = "Солярис",
                    Author = "Станислав Лем",
                    Description = "Философский роман о контакте человечества с иным разумом.",
                    Price = 18.40m,
                    Image = "Images/solaris.jpg",
                    MimeType = "image/jpeg",
                    Category = GetCategory("fantasy"),
                    CategoryId = GetCategory("fantasy").Id
                },
                new Book
                {
                    Id = 3,
                    Name = "Понедельник начинается в субботу",
                    Author = "Аркадий и Борис Стругацкие",
                    Description = "Юмористическая фантастика о буднях советских программистов-волшебников.",
                    Price = 26.40m,
                    Image = "Images/abs_pns.jpg",
                    MimeType = "image/jpeg",
                    Category = GetCategory("fantasy"),
                    CategoryId = GetCategory("fantasy").Id
                },
                new Book
                {
                    Id = 4,
                    Name = "Дюна",
                    Author = "Фрэнк Герберт",
                    Description = "Эпическая космическая сага о власти, религии и экологии.",
                    Price = 32.00m,
                    Image = "Images/dune.jpg",
                    MimeType = "image/jpeg",
                    Category = GetCategory("fantasy"),
                    CategoryId = GetCategory("fantasy").Id
                },
                new Book
                {
                    Id = 5,
                    Name = "Убийство в Восточном экспрессе",
                    Author = "Агата Кристи",
                    Description = "Классический детектив Эркюля Пуаро в заснеженном поезде.",
                    Price = 12.30m,
                    Image = "Images/orient_express.jpg",
                    MimeType = "image/jpeg",
                    Category = GetCategory("detective"),
                    CategoryId = GetCategory("detective").Id
                },
                new Book
                {
                    Id = 6,
                    Name = "Шерлок Холмс: полное собрание",
                    Author = "Артур Конан Дойл",
                    Description = "Все приключения великого сыщика с Бейкер-стрит.",
                    Price = 45.00m,
                    Image = "Images/sherlock.jpg",
                    MimeType = "image/jpeg",
                    Category = GetCategory("detective"),
                    CategoryId = GetCategory("detective").Id
                },
                new Book
                {
                    Id = 7,
                    Name = "Мастер и Маргарита",
                    Author = "Михаил Булгаков",
                    Description = "Роман о дьяволе в Москве 30-х и вечной любви.",
                    Price = 20.50m,
                    Image = "Images/master.jpg",
                    MimeType = "image/jpeg",
                    Category = GetCategory("romance"),
                    CategoryId = GetCategory("romance").Id
                },
                new Book
                {
                    Id = 8,
                    Name = "Анна Каренина",
                    Author = "Лев Толстой",
                    Description = "Трагическая история любви в высшем обществе России.",
                    Price = 28.00m,
                    Image = "Images/anna_karenina.jpg",
                    MimeType = "image/jpeg",
                    Category = GetCategory("romance"),
                    CategoryId = GetCategory("romance").Id
                },
                new Book
                {
                    Id = 9,
                    Name = "Краткая история времени",
                    Author = "Стивен Хокинг",
                    Description = "От Большого взрыва до чёрных дыр – просто о сложном.",
                    Price = 25.00m,
                    Image = "Images/time.jpg",
                    MimeType = "image/jpeg",
                    Category = GetCategory("science"),
                    CategoryId = GetCategory("science").Id
                },
                new Book
                {
                    Id = 10,
                    Name = "Эгоистичный ген",
                    Author = "Ричард Докинз",
                    Description = "Революционный взгляд на эволюцию с точки зрения гена.",
                    Price = 27.50m,
                    Image = "Images/selfish_gene.jpg",
                    MimeType = "image/jpeg",
                    Category = GetCategory("science"),
                    CategoryId = GetCategory("science").Id
                },
                new Book
                {
                    Id = 11,
                    Name = "Остров сокровищ",
                    Author = "Роберт Льюис Стивенсон",
                    Description = "Классика приключенческой литературы о пиратах и кладах.",
                    Price = 16.80m,
                    Image = "Images/treasure_island.jpg",
                    MimeType = "image/jpeg",
                    Category = GetCategory("adventure"),
                    CategoryId = GetCategory("adventure").Id
                },
                new Book
                {
                    Id = 12,
                    Name = "Три мушкетёра",
                    Author = "Александр Дюма",
                    Description = "Приключения гасконца д'Артаньяна и его друзей.",
                    Price = 23.00m,
                    Image = "Images/three_musketeers.jpg",
                    MimeType = "image/jpeg",
                    Category = GetCategory("adventure"),
                    CategoryId = GetCategory("adventure").Id
                },
                new Book
                {
                    Id = 13,
                    Name = "Дракула",
                    Author = "Брэм Стокер",
                    Description = "Классический готический роман о вампире из Трансильвании.",
                    Price = 21.00m,
                    Image = "Images/dracula.jpg",
                    MimeType = "image/jpeg",
                    Category = GetCategory("horror"),
                    CategoryId = GetCategory("horror").Id
                },
                new Book
                {
                    Id = 14,
                    Name = "Преступление и наказание",
                    Author = "Фёдор Достоевский",
                    Description = "Психологический роман о бывшем студенте Раскольникове.",
                    Price = 27.00m,
                    Image = "Images/crime_punishment.jpg",
                    MimeType = "image/jpeg",
                    Category = GetCategory("classic"),
                    CategoryId = GetCategory("classic").Id
                }
            };
        }

        public Task<ResponseData<ListModel<Book>>> GetBookListAsync(string? categoryNormalizedName, int pageNo = 1)
        {
            var filteredBooks = string.IsNullOrEmpty(categoryNormalizedName)
                ? _books
                : _books.Where(b => b.Category != null && b.Category.NormalizedName == categoryNormalizedName)
                        .ToList();

            var totalCount = filteredBooks.Count();

            var totalPages = (totalCount + _itemsPerPage - 1) / _itemsPerPage;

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
