using Microsoft.EntityFrameworkCore;
using WEB_453502_ARESHCHANKA.Domain.Entities;

namespace WEB_453502_ARESHCHANKA.API.Data
{
    public static class DbInitializer
    {
        public static async Task SeedData(WebApplication app)
        {
            using var scope = app.Services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            await context.Database.MigrateAsync();

            if (await context.Categories.AnyAsync())
            {
                return;
            }

            var apiUri = app.Configuration["UriData:ApiUri"]?.TrimEnd('/') ?? string.Empty;

            var categories = new List<Category>
            {
                new() { Name = "Фантастика", NormalizedName = "fantasy" },
                new() { Name = "Детектив", NormalizedName = "detective" },
                new() { Name = "Роман", NormalizedName = "romance" },
                new() { Name = "Научная литература", NormalizedName = "science" },
                new() { Name = "Приключения", NormalizedName = "adventure" },
                new() { Name = "Ужасы", NormalizedName = "horror" },
                new() { Name = "Классика", NormalizedName = "classic" }
            };

            Category GetCategory(string normalizedName) =>
                categories.First(c => c.NormalizedName == normalizedName);

            var books = new List<Book>
            {
                new()
                {
                    Name = "1984",
                    Author = "Джордж Оруэлл",
                    Description = "Антиутопический роман о тоталитарном обществе и свободе личности.",
                    Price = 15.99m,
                    Image = $"{apiUri}/Images/1984.jpg",
                    MimeType = "image/jpeg",
                    Category = GetCategory("fantasy")
                },
                new()
                {
                    Name = "Солярис",
                    Author = "Станислав Лем",
                    Description = "Философский роман о контакте человечества с иным разумом.",
                    Price = 18.40m,
                    Image = $"{apiUri}/Images/solaris.jpg",
                    MimeType = "image/jpeg",
                    Category = GetCategory("fantasy")
                },
                new()
                {
                    Name = "Понедельник начинается в субботу",
                    Author = "Аркадий и Борис Стругацкие",
                    Description = "Юмористическая фантастика о буднях советских программистов-волшебников.",
                    Price = 26.40m,
                    Image = $"{apiUri}/Images/abs_pns.jpg",
                    MimeType = "image/jpeg",
                    Category = GetCategory("fantasy")
                },
                new()
                {
                    Name = "Дюна",
                    Author = "Фрэнк Герберт",
                    Description = "Эпическая космическая сага о власти, религии и экологии.",
                    Price = 32.00m,
                    Image = $"{apiUri}/Images/dune.jpg",
                    MimeType = "image/jpeg",
                    Category = GetCategory("fantasy")
                },
                new()
                {
                    Name = "Убийство в Восточном экспрессе",
                    Author = "Агата Кристи",
                    Description = "Классический детектив Эркюля Пуаро в заснеженном поезде.",
                    Price = 12.30m,
                    Image = $"{apiUri}/Images/orient_express.jpg",
                    MimeType = "image/jpeg",
                    Category = GetCategory("detective")
                },
                new()
                {
                    Name = "Шерлок Холмс: полное собрание",
                    Author = "Артур Конан Дойл",
                    Description = "Все приключения великого сыщика с Бейкер-стрит.",
                    Price = 45.00m,
                    Image = $"{apiUri}/Images/sherlock.jpg",
                    MimeType = "image/jpeg",
                    Category = GetCategory("detective")
                },
                new()
                {
                    Name = "Мастер и Маргарита",
                    Author = "Михаил Булгаков",
                    Description = "Роман о дьяволе в Москве 30-х и вечной любви.",
                    Price = 20.50m,
                    Image = $"{apiUri}/Images/master.jpg",
                    MimeType = "image/jpeg",
                    Category = GetCategory("romance")
                },
                new()
                {
                    Name = "Анна Каренина",
                    Author = "Лев Толстой",
                    Description = "Трагическая история любви в высшем обществе России.",
                    Price = 28.00m,
                    Image = $"{apiUri}/Images/anna_karenina.jpg",
                    MimeType = "image/jpeg",
                    Category = GetCategory("romance")
                },
                new()
                {
                    Name = "Краткая история времени",
                    Author = "Стивен Хокинг",
                    Description = "От Большого взрыва до чёрных дыр — просто о сложном.",
                    Price = 25.00m,
                    Image = $"{apiUri}/Images/time.jpg",
                    MimeType = "image/jpeg",
                    Category = GetCategory("science")
                },
                new()
                {
                    Name = "Эгоистичный ген",
                    Author = "Ричард Докинз",
                    Description = "Революционный взгляд на эволюцию с точки зрения гена.",
                    Price = 27.50m,
                    Image = $"{apiUri}/Images/selfish_gene.jpg",
                    MimeType = "image/jpeg",
                    Category = GetCategory("science")
                },
                new()
                {
                    Name = "Остров сокровищ",
                    Author = "Роберт Льюис Стивенсон",
                    Description = "Классика приключенческой литературы о пиратах и кладах.",
                    Price = 16.80m,
                    Image = $"{apiUri}/Images/treasure_island.jpg",
                    MimeType = "image/jpeg",
                    Category = GetCategory("adventure")
                },
                new()
                {
                    Name = "Три мушкетёра",
                    Author = "Александр Дюма",
                    Description = "Приключения гасконца д'Артаньяна и его друзей.",
                    Price = 23.00m,
                    Image = $"{apiUri}/Images/three_musketeers.jpg",
                    MimeType = "image/jpeg",
                    Category = GetCategory("adventure")
                },
                new()
                {
                    Name = "Дракула",
                    Author = "Брэм Стокер",
                    Description = "Классический готический роман о вампире из Трансильвании.",
                    Price = 21.00m,
                    Image = $"{apiUri}/Images/dracula.jpg",
                    MimeType = "image/jpeg",
                    Category = GetCategory("horror")
                },
                new()
                {
                    Name = "Преступление и наказание",
                    Author = "Фёдор Достоевский",
                    Description = "Психологический роман о бывшем студенте Раскольникове.",
                    Price = 27.00m,
                    Image = $"{apiUri}/Images/crime_punishment.jpg",
                    MimeType = "image/jpeg",
                    Category = GetCategory("classic")
                }
            };

            context.Categories.AddRange(categories);
            context.Books.AddRange(books);
            await context.SaveChangesAsync();
        }
    }
}
