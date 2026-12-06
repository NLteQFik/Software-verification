using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WEB_453502_ARESHCHANKA.API.Controllers;
using WEB_453502_ARESHCHANKA.API.Data;
using WEB_453502_ARESHCHANKA.API.EndPoints;
using WEB_453502_ARESHCHANKA.API.Extensions;
using WEB_453502_ARESHCHANKA.API.Features;
using WEB_453502_ARESHCHANKA.Domain.Entities;

namespace WEB_453502_ARESHCHANKA.Tests.TestInfrastructure;

/// <summary>
/// Реальный HTTP-контур API на TestServer: те же endpoint-ы и middleware,
/// что в production, но с SQLite вместо PostgreSQL, без Keycloak и Redis.
/// </summary>
public sealed class BookstoreApiHost : IAsyncDisposable
{
    private readonly WebApplication _app;
    private readonly string _dbPath;
    private readonly string _contentRoot;

    private BookstoreApiHost(
        WebApplication app,
        string dbPath,
        string contentRoot)
    {
        _app = app;
        _dbPath = dbPath;
        _contentRoot = contentRoot;
    }

    public static async Task<BookstoreApiHost> CreateAsync()
    {
        var id = Guid.NewGuid().ToString("N");
        var dbPath = Path.Combine(Path.GetTempPath(), $"bookstore-api-{id}.db");
        var contentRoot = Path.Combine(Path.GetTempPath(), $"bookstore-api-{id}");
        var webRoot = Path.Combine(contentRoot, "wwwroot");
        Directory.CreateDirectory(Path.Combine(webRoot, "Images"));

        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = "Testing",
            ContentRootPath = contentRoot,
            WebRootPath = webRoot
        });

        builder.WebHost.UseTestServer();

        builder.Services.AddDbContext<AppDbContext>(options =>
            options.UseSqlite($"Data Source={dbPath}"));
        builder.Services.AddHybridCache();
        builder.Services.AddMediatR(config =>
            config.RegisterServicesFromAssembly(typeof(AddNewBook).Assembly));
        builder.Services.AddValidatorsFromAssembly(typeof(AddNewBook).Assembly);
        builder.Services.AddControllers()
            .AddApplicationPart(typeof(CategoriesController).Assembly);
        builder.Services.AddHttpContextAccessor();
        builder.Services
            .AddAuthentication(TestAuthHandler.SchemeName)
            .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(
                TestAuthHandler.SchemeName,
                _ => { });
        builder.Services.AddAuthorization(options =>
        {
            options.AddPolicy("admin", policy => policy.RequireRole("POWER-USER"));
        });

        var app = builder.Build();

        app.UseAuthentication();
        app.UseAuthorization();
        app.MapControllers();
        app.MapBookEndpoints();
        app.MapIEndpoints();

        using (var scope = app.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await db.Database.EnsureCreatedAsync();

            db.Categories.AddRange(
                new Category { Name = "Фантастика", NormalizedName = "fantasy" },
                new Category { Name = "Детектив", NormalizedName = "detective" });
            await db.SaveChangesAsync();
        }

        await app.StartAsync();

        return new BookstoreApiHost(app, dbPath, contentRoot);
    }

    public HttpClient CreateClient() => _app.GetTestClient();

    public HttpClient CreateAnonymousClient()
    {
        var client = _app.GetTestClient();
        client.DefaultRequestHeaders.Add("X-Anonymous", "true");
        return client;
    }

    public HttpClient CreateUserClient()
    {
        var client = _app.GetTestClient();
        client.DefaultRequestHeaders.Add("X-Role", "user");
        return client;
    }

    public AppDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite($"Data Source={_dbPath}")
            .Options;

        return new AppDbContext(options);
    }

    public async ValueTask DisposeAsync()
    {
        await _app.StopAsync();
        await _app.DisposeAsync();
        SqliteConnection.ClearAllPools();

        TryDeleteFile(_dbPath);

        try
        {
            if (Directory.Exists(_contentRoot))
            {
                Directory.Delete(_contentRoot, recursive: true);
            }
        }
        catch (IOException)
        {
            // Временная папка будет очищена операционной системой.
        }
    }

    private static void TryDeleteFile(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch (IOException)
        {
            // Временный файл будет очищен операционной системой.
        }
    }
}
