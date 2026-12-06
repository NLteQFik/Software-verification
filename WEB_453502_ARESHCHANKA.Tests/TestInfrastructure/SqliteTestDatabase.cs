using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using WEB_453502_ARESHCHANKA.API.Data;
using WEB_453502_ARESHCHANKA.Domain.Entities;

namespace WEB_453502_ARESHCHANKA.Tests.TestInfrastructure;

/// <summary>
/// Изолированная SQLite-база для интеграционных тестов.
/// Каждый экземпляр создаёт собственную in-memory БД и удаляет её при Dispose.
/// </summary>
public sealed class SqliteTestDatabase : IDisposable
{
    private SqliteTestDatabase(SqliteConnection connection, AppDbContext context)
    {
        Connection = connection;
        Context = context;
    }

    public SqliteConnection Connection { get; }

    public AppDbContext Context { get; }

    public static SqliteTestDatabase Create()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;

        var context = new AppDbContext(options);
        context.Database.EnsureCreated();

        return new SqliteTestDatabase(connection, context);
    }

    public Category AddCategory(string name = "Фантастика", string normalizedName = "fantasy")
    {
        var category = new Category
        {
            Name = name,
            NormalizedName = normalizedName
        };

        Context.Categories.Add(category);
        Context.SaveChanges();

        return category;
    }

    public List<Book> AddBooks(
        int count,
        Category category,
        string prefix = "Book")
    {
        var books = Enumerable.Range(0, count)
            .Select(index => new Book
            {
                Name = $"{prefix} {index}",
                Author = "Author",
                Description = "Description",
                Price = 10 + index,
                CategoryId = category.Id
            })
            .ToList();

        Context.Books.AddRange(books);
        Context.SaveChanges();

        return books;
    }

    public void Dispose()
    {
        Context.Dispose();
        Connection.Dispose();
    }
}
