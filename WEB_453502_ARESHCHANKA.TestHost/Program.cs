using System.Security.Claims;
using System.Text.Encodings.Web;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using WEB_453502_ARESHCHANKA.API.Controllers;
using WEB_453502_ARESHCHANKA.API.Data;
using WEB_453502_ARESHCHANKA.API.EndPoints;
using WEB_453502_ARESHCHANKA.API.Extensions;
using WEB_453502_ARESHCHANKA.API.Features;
using WEB_453502_ARESHCHANKA.Domain.Entities;
using WEB_453502_ARESHCHANKA.UI.Controllers;
using WEB_453502_ARESHCHANKA.UI.Extensions;
using WEB_453502_ARESHCHANKA.UI.HelperClasses;
using WEB_453502_ARESHCHANKA.UI.Middleware;
using WEB_453502_ARESHCHANKA.UI.Services.Authentication;
using WEB_453502_ARESHCHANKA.UI.Services.BookService;
using WEB_453502_ARESHCHANKA.UI.Services.CartService;
using WEB_453502_ARESHCHANKA.UI.Services.CategoryService;
using WEB_453502_ARESHCHANKA.UI.Services.FileService;

var repositoryRoot = Path.GetFullPath(
    Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".."));
var uiWebRoot = Path.Combine(repositoryRoot, "WEB_453502_ARESHCHANKA.UI", "wwwroot");

var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    EnvironmentName = Environments.Development,
    ContentRootPath = AppContext.BaseDirectory,
    WebRootPath = uiWebRoot
});

builder.WebHost.UseUrls("http://127.0.0.1:7010");

var apiAssembly = typeof(CategoriesController).Assembly;
var uiAssembly = typeof(BookController).Assembly;

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite($"Data Source={Path.Combine(AppContext.BaseDirectory, "bookstore-testhost.db")}"));
builder.Services.AddHybridCache();
builder.Services.AddMediatR(config =>
    config.RegisterServicesFromAssembly(typeof(AddNewBook).Assembly));
builder.Services.AddValidatorsFromAssembly(typeof(AddNewBook).Assembly);

builder.Services
    .AddControllersWithViews()
    .AddApplicationPart(apiAssembly)
    .AddApplicationPart(uiAssembly);
builder.Services
    .AddRazorPages()
    .AddApplicationPart(uiAssembly);

builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});
builder.Services.AddHttpContextAccessor();
builder.Services.AddHttpClient();
builder.Services.AddSingleton<ITokenAccessor, NoopTokenAccessor>();
builder.Services.Configure<KeycloakData>(builder.Configuration.GetSection("Keycloak"));
builder.Services.AddScoped<IFileService, LocalFileService>();
builder.Services.AddScoped<Cart>(sp => SessionCart.GetCart(sp));
builder.Services.AddHttpClient<ICategoryService, ApiCategoryService>(options =>
    options.BaseAddress = new Uri("http://127.0.0.1:7010/api/categories"));
builder.Services.AddHttpClient<IBookService, ApiBookService>(options =>
    options.BaseAddress = new Uri("http://127.0.0.1:7010/api/books"));

builder.Services
    .AddAuthentication(TestAuthHandler.SchemeName)
    .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(
        TestAuthHandler.SchemeName,
        _ => { });
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("admin", policy => policy.RequireRole("POWER-USER"));
});
builder.Services.AddAntiforgery();

var app = builder.Build();

app.UseMiddleware<RequestLoggingMiddleware>();
app.UseStaticFiles();
app.UseSession();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");
app.MapControllers();
app.MapRazorPages().RequireAuthorization("admin");
app.MapBookEndpoints();
app.MapIEndpoints();

await SeedDatabaseAsync(app);

app.Run();

static async Task SeedDatabaseAsync(WebApplication app)
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.EnsureDeletedAsync();
    await db.Database.EnsureCreatedAsync();

    var categories = new List<Category>
    {
        new() { Name = "Фантастика", NormalizedName = "fantasy" },
        new() { Name = "Детектив", NormalizedName = "detective" },
        new() { Name = "Романтика", NormalizedName = "romance" },
        new() { Name = "Научная литература", NormalizedName = "science" },
        new() { Name = "Приключения", NormalizedName = "adventure" },
        new() { Name = "Хоррор", NormalizedName = "horror" },
        new() { Name = "Классика", NormalizedName = "classic" },
        new() { Name = "Пустая категория", NormalizedName = "empty" }
    };

    db.Categories.AddRange(categories);
    await db.SaveChangesAsync();

    Category Category(string normalizedName) =>
        categories.Single(category => category.NormalizedName == normalizedName);

    var books = new List<Book>
    {
        new() { Name = "1984", Author = "Джордж Оруэлл", Description = "Антиутопия о тоталитарном обществе.", Price = 15.99m, Image = "Images/1984.jpg", MimeType = "image/jpeg", CategoryId = Category("fantasy").Id },
        new() { Name = "Солярис", Author = "Станислав Лем", Description = "Философская фантастика о контакте с иным разумом.", Price = 18.40m, Image = "Images/solaris.jpg", MimeType = "image/jpeg", CategoryId = Category("fantasy").Id },
        new() { Name = "Автостопом по галактике", Author = "Дуглас Адамс", Description = "Ироничная космическая одиссея.", Price = 26.40m, Image = "Images/abs_pns.jpg", MimeType = "image/jpeg", CategoryId = Category("fantasy").Id },
        new() { Name = "Дюна", Author = "Фрэнк Герберт", Description = "Эпическая сага о пустынной планете.", Price = 32.00m, Image = "Images/dune.jpg", MimeType = "image/jpeg", CategoryId = Category("fantasy").Id },
        new() { Name = "Убийство в Восточном экспрессе", Author = "Агата Кристи", Description = "Классический детектив о расследовании в поезде.", Price = 12.30m, Image = "Images/orient_express.jpg", MimeType = "image/jpeg", CategoryId = Category("detective").Id },
        new() { Name = "Шерлок Холмс: полное собрание", Author = "Артур Конан Дойл", Description = "Все истории о знаменитом сыщике.", Price = 45.00m, Image = "Images/sherlock.jpg", MimeType = "image/jpeg", CategoryId = Category("detective").Id },
        new() { Name = "Мастер и Маргарита", Author = "Михаил Булгаков", Description = "Роман о добре и зле, любви и свободе.", Price = 20.50m, Image = "Images/master.jpg", MimeType = "image/jpeg", CategoryId = Category("romance").Id },
        new() { Name = "Анна Каренина", Author = "Лев Толстой", Description = "Трагедия любви на фоне светского общества.", Price = 28.00m, Image = "Images/anna_karenina.jpg", MimeType = "image/jpeg", CategoryId = Category("romance").Id },
        new() { Name = "Краткая история времени", Author = "Стивен Хокинг", Description = "Научно-популярная книга о космологии.", Price = 25.00m, Image = "Images/time.jpg", MimeType = "image/jpeg", CategoryId = Category("science").Id },
        new() { Name = "Эгоистичный ген", Author = "Ричард Докинз", Description = "Эволюционная биология с новой точки зрения.", Price = 27.50m, Image = "Images/selfish_gene.jpg", MimeType = "image/jpeg", CategoryId = Category("science").Id },
        new() { Name = "Остров сокровищ", Author = "Роберт Льюис Стивенсон", Description = "Приключенческий роман о поисках клада.", Price = 16.80m, Image = "Images/treasure_island.jpg", MimeType = "image/jpeg", CategoryId = Category("adventure").Id },
        new() { Name = "Три мушкетёра", Author = "Александр Дюма", Description = "Приключения молодого гасконца.", Price = 23.00m, Image = "Images/three_musketeers.jpg", MimeType = "image/jpeg", CategoryId = Category("adventure").Id },
        new() { Name = "Дракула", Author = "Брэм Стокер", Description = "Готический роман о вампире.", Price = 21.00m, Image = "Images/dracula.jpg", MimeType = "image/jpeg", CategoryId = Category("horror").Id },
        new() { Name = "Преступление и наказание", Author = "Фёдор Достоевский", Description = "Психологический роман о преступлении.", Price = 27.00m, Image = "Images/crime_punishment.jpg", MimeType = "image/jpeg", CategoryId = Category("classic").Id },
        new() { Name = "Я", Author = "Короткое имя", Description = "Короткое описание.", Price = 1.00m, Image = "Images/default-profile-picture.png", MimeType = "image/png", CategoryId = Category("classic").Id },
        new()
        {
            Name = "Очень длинное название книги, которое должно корректно переноситься на несколько строк и не ломать сетку карточек каталога",
            Author = "Очень длинное имя автора, которое тоже должно переноситься и не выходить за пределы карточки",
            Description = "Очень длинное описание книги, которое проверяет, как вёрстка ведёт себя с большим объёмом текста: строки должны переноситься, карточка не должна растягивать соседние элементы, изображение должно сохранять пропорции, а кнопка «В корзину» – оставаться доступной.",
            Price = 99.99m,
            Image = "Images/1984.jpg",
            MimeType = "image/jpeg",
            CategoryId = Category("classic").Id
        }
    };

    for (var index = 1; index <= 20; index++)
    {
        books.Add(new Book
        {
            Name = $"Книга для проверки большого списка №{index}",
            Author = $"Автор {index}",
            Description = "Тестовая книга для проверки пагинации и количества элементов.",
            Price = 10m + index,
            Image = "Images/1984.jpg",
            MimeType = "image/jpeg",
            CategoryId = Category("fantasy").Id
        });
    }

    db.Books.AddRange(books);
    await db.SaveChangesAsync();
}

public sealed class NoopTokenAccessor : ITokenAccessor
{
    public Task SetAuthorizationHeaderAsync(HttpClient httpClient, bool isClient)
    {
        httpClient.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", "admin-token");
        return Task.CompletedTask;
    }
}

public sealed class TestAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string SchemeName = "Test";

    public TestAuthHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder)
        : base(options, logger, encoder)
    {
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (Request.Headers.ContainsKey("X-Anonymous"))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var authorization = Request.Headers.Authorization.ToString();
        var isAdmin = true;
        var userName = Request.Headers["X-User"].ToString();

        if (authorization.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            var token = authorization["Bearer ".Length..];
            if (string.Equals(token, "user-token", StringComparison.Ordinal))
            {
                isAdmin = false;
                userName = "user";
            }
            else if (string.Equals(token, "admin-token", StringComparison.Ordinal))
            {
                userName = "admin";
            }
            else
            {
                return Task.FromResult(AuthenticateResult.NoResult());
            }
        }
        else if (string.IsNullOrWhiteSpace(userName))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        if (string.IsNullOrWhiteSpace(userName))
        {
            userName = "test-user";
        }

        if (string.Equals(
                Request.Headers["X-Role"].ToString(),
                "user",
                StringComparison.OrdinalIgnoreCase))
        {
            isAdmin = false;
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.Name, userName),
            new("preferred_username", userName)
        };

        if (isAdmin)
        {
            claims.Add(new Claim(ClaimTypes.Role, "POWER-USER"));
            claims.Add(new Claim("role", "POWER-USER"));
        }
        else
        {
            claims.Add(new Claim("role", "USER"));
        }

        var identity = new ClaimsIdentity(claims, SchemeName);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, SchemeName);

        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}
