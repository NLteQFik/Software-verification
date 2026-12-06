using System.Net;
using System.Net.Http.Json;
using WEB_453502_ARESHCHANKA.Domain.Entities;
using WEB_453502_ARESHCHANKA.Domain.Models;
using WEB_453502_ARESHCHANKA.Tests.TestInfrastructure;

namespace WEB_453502_ARESHCHANKA.Tests.API;

/// <summary>
/// Сценарные тесты жизненного цикла карточки книги:
/// POST -> GET -> PUT -> GET -> DELETE -> GET.
/// Используется реальный HTTP-контур API на TestServer с SQLite.
/// </summary>
public sealed class ApiBookLifecycleTests
{
    private static object CreateBookPayload(string name = "Тестовая книга")
    {
        return new
        {
            Name = name,
            Author = "Тестовый автор",
            Description = "Описание тестовой книги",
            Price = 19.99m,
            CategoryId = 1
        };
    }

    [Fact]
    [Trait("Requirement", "FR-15")]
    [Trait("StateTransition", "T1")]
    public async Task CreateBook_ReturnsCreatedAndPersistsBook()
    {
        // Arrange
        await using var host = await BookstoreApiHost.CreateAsync();
        using var client = host.CreateClient();

        // Act
        var response = await client.PostAsync(
            "/api/books",
            TestFormFactory.CreateBookForm(CreateBookPayload()));

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<Book>();
        Assert.NotNull(created);
        Assert.True(created.Id > 0);
        Assert.Equal("Тестовая книга", created.Name);

        using var db = host.CreateDbContext();
        Assert.Contains(db.Books, book => book.Id == created.Id);
    }

    [Fact]
    [Trait("Requirement", "FR-21")]
    [Trait("StateTransition", "T1,T2")]
    public async Task CreatedBook_AppearsInCatalogAndInvalidatesCache()
    {
        // Arrange
        await using var host = await BookstoreApiHost.CreateAsync();
        using var client = host.CreateClient();

        var before = await client.GetFromJsonAsync<ResponseData<ListModel<Book>>>(
            "/api/books?pageNo=1&pageSize=10");
        Assert.NotNull(before);
        Assert.Empty(before.Data!.Items);

        // Act
        var createResponse = await client.PostAsync(
            "/api/books",
            TestFormFactory.CreateBookForm(CreateBookPayload("Книга в каталоге")));
        createResponse.EnsureSuccessStatusCode();

        var after = await client.GetFromJsonAsync<ResponseData<ListModel<Book>>>(
            "/api/books?pageNo=1&pageSize=10");

        // Assert
        Assert.NotNull(after);
        Assert.Contains(after.Data!.Items, book => book.Name == "Книга в каталоге");
    }

    [Fact]
    [Trait("Requirement", "FR-16")]
    [Trait("StateTransition", "T3,T5")]
    public async Task UpdateBook_ChangesFieldsAndKeepsBookReadable()
    {
        // Arrange
        await using var host = await BookstoreApiHost.CreateAsync();
        using var client = host.CreateClient();

        var createResponse = await client.PostAsync(
            "/api/books",
            TestFormFactory.CreateBookForm(CreateBookPayload()));
        var created = await createResponse.Content.ReadFromJsonAsync<Book>();

        var updatedBook = new Book
        {
            Id = created!.Id,
            Name = "Обновлённая книга",
            Author = "Новый автор",
            Description = "Новое описание",
            Price = 25.50m,
            CategoryId = created.CategoryId
        };

        // Act
        var updateResponse = await client.PutAsync(
            $"/api/books/{created.Id}",
            TestFormFactory.CreateBookForm(updatedBook));

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, updateResponse.StatusCode);
        var reloaded = await client.GetFromJsonAsync<Book>($"/api/books/{created.Id}");
        Assert.NotNull(reloaded);
        Assert.Equal("Обновлённая книга", reloaded.Name);
        Assert.Equal(25.50m, reloaded.Price);
    }

    [Fact]
    [Trait("Requirement", "FR-16")]
    [Trait("StateTransition", "T4")]
    public async Task UpdateBook_Twice_KeepsLatestValues()
    {
        // Arrange
        await using var host = await BookstoreApiHost.CreateAsync();
        using var client = host.CreateClient();

        var createResponse = await client.PostAsync(
            "/api/books",
            TestFormFactory.CreateBookForm(CreateBookPayload("Первая версия")));
        var created = await createResponse.Content.ReadFromJsonAsync<Book>();

        var firstUpdate = new Book
        {
            Id = created!.Id,
            Name = "Вторая версия",
            Author = "Автор",
            Description = "Описание",
            Price = 20m,
            CategoryId = created.CategoryId
        };
        var secondUpdate = new Book
        {
            Id = created.Id,
            Name = "Третья версия",
            Author = "Автор",
            Description = "Описание",
            Price = 30m,
            CategoryId = created.CategoryId
        };

        // Act
        var firstResponse = await client.PutAsync(
            $"/api/books/{created.Id}",
            TestFormFactory.CreateBookForm(firstUpdate));
        var secondResponse = await client.PutAsync(
            $"/api/books/{created.Id}",
            TestFormFactory.CreateBookForm(secondUpdate));
        var reloaded = await client.GetFromJsonAsync<Book>($"/api/books/{created.Id}");

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, firstResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, secondResponse.StatusCode);
        Assert.Equal("Третья версия", reloaded!.Name);
        Assert.Equal(30m, reloaded.Price);
    }

    [Fact]
    [Trait("Requirement", "FR-17")]
    [Trait("StateTransition", "T6,T8")]
    public async Task DeleteBook_RemovesBookAndReturnsNotFound()
    {
        // Arrange
        await using var host = await BookstoreApiHost.CreateAsync();
        using var client = host.CreateClient();

        var createResponse = await client.PostAsync(
            "/api/books",
            TestFormFactory.CreateBookForm(CreateBookPayload("Удаляемая книга")));
        var created = await createResponse.Content.ReadFromJsonAsync<Book>();

        // Act
        var deleteResponse = await client.DeleteAsync($"/api/books/{created!.Id}");
        var getAfterDelete = await client.GetAsync($"/api/books/{created.Id}");

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, getAfterDelete.StatusCode);
    }

    [Fact]
    [Trait("Requirement", "FR-13")]
    [Trait("StateTransition", "T2")]
    public async Task GetList_FilterByCategory_ReturnsOnlyThatCategory()
    {
        // Arrange
        await using var host = await BookstoreApiHost.CreateAsync();
        using var db = host.CreateDbContext();
        var fantasyId = db.Categories.Single(c => c.NormalizedName == "fantasy").Id;
        var detectiveId = db.Categories.Single(c => c.NormalizedName == "detective").Id;
        db.Books.AddRange(
            new Book
            {
                Name = "Фантастика 1",
                Author = "A",
                Description = "D",
                Price = 10,
                CategoryId = fantasyId
            },
            new Book
            {
                Name = "Детектив 1",
                Author = "B",
                Description = "D",
                Price = 20,
                CategoryId = detectiveId
            });
        await db.SaveChangesAsync();

        using var client = host.CreateClient();

        // Act
        var response = await client.GetFromJsonAsync<ResponseData<ListModel<Book>>>(
            "/api/books/fantasy?pageNo=1&pageSize=20");

        // Assert
        Assert.NotNull(response);
        Assert.Single(response.Data!.Items);
        Assert.Equal("Фантастика 1", response.Data.Items[0].Name);
    }

    [Fact]
    [Trait("Requirement", "FR-13")]
    public async Task GetList_PageSizeAboveTwenty_IsClampedToTwenty()
    {
        // Arrange
        await using var host = await BookstoreApiHost.CreateAsync();
        using var db = host.CreateDbContext();
        var categoryId = db.Categories.First().Id;
        db.Books.AddRange(Enumerable.Range(1, 25).Select(index => new Book
        {
            Name = $"Book {index}",
            Author = "Author",
            Description = "Description",
            Price = index,
            CategoryId = categoryId
        }));
        await db.SaveChangesAsync();

        using var client = host.CreateClient();

        // Act
        var response = await client.GetFromJsonAsync<ResponseData<ListModel<Book>>>(
            "/api/books?pageNo=1&pageSize=100");

        // Assert
        Assert.NotNull(response);
        Assert.Equal(20, response.Data!.Items.Count);
    }

    [Fact]
    [Trait("Requirement", "FR-15")]
    public async Task CreateBook_WithInvalidData_ReturnsBadRequest()
    {
        // Arrange
        await using var host = await BookstoreApiHost.CreateAsync();
        using var client = host.CreateClient();
        var invalid = new
        {
            Name = "",
            Author = "Author",
            Description = "Description",
            Price = 0m,
            CategoryId = 1
        };

        // Act
        var response = await client.PostAsync(
            "/api/books",
            TestFormFactory.CreateBookForm(invalid));

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    [Trait("Requirement", "FR-15")]
    public async Task CreateBook_WithInvalidJson_ReturnsBadRequest()
    {
        // Arrange
        await using var host = await BookstoreApiHost.CreateAsync();
        using var client = host.CreateClient();

        // Act
        var response = await client.PostAsync(
            "/api/books",
            TestFormFactory.CreateBookForm(new { }, json: "{ broken"));

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    [Trait("Requirement", "FR-15")]
    public async Task CreateBook_WithUnknownCategory_ReturnsBadRequest()
    {
        // Arrange
        await using var host = await BookstoreApiHost.CreateAsync();
        using var client = host.CreateClient();
        var payload = CreateBookPayload();
        payload = new
        {
            Name = "Book",
            Author = "Author",
            Description = "Description",
            Price = 10m,
            CategoryId = 999
        };

        // Act
        var response = await client.PostAsync(
            "/api/books",
            TestFormFactory.CreateBookForm(payload));

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    [Trait("Requirement", "FR-10")]
    public async Task CreateBook_WithInvalidFile_ReturnsBadRequest()
    {
        // Arrange
        await using var host = await BookstoreApiHost.CreateAsync();
        using var client = host.CreateClient();

        // Act
        var response = await client.PostAsync(
            "/api/books",
            TestFormFactory.CreateBookForm(
                CreateBookPayload(),
                TestFormFactory.CreateFile("malware.exe", "application/octet-stream")));

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    [Trait("Requirement", "FR-10")]
    public async Task CreateBook_WithValidImage_ReturnsCreatedWithImageUrl()
    {
        // Arrange
        await using var host = await BookstoreApiHost.CreateAsync();
        using var client = host.CreateClient();

        // Act
        var response = await client.PostAsync(
            "/api/books",
            TestFormFactory.CreateBookForm(
                CreateBookPayload("Книга с обложкой"),
                TestFormFactory.CreateFile("cover.jpg")));

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<Book>();
        Assert.NotNull(created);
        Assert.False(string.IsNullOrWhiteSpace(created.Image));
        Assert.Contains("/Images/", created.Image);
    }

    [Fact]
    [Trait("Requirement", "FR-14")]
    public async Task GetBookById_MissingBook_ReturnsNotFound()
    {
        // Arrange
        await using var host = await BookstoreApiHost.CreateAsync();
        using var client = host.CreateClient();

        // Act
        var response = await client.GetAsync("/api/books/999999");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    [Trait("Requirement", "FR-16")]
    public async Task UpdateMissingBook_ReturnsNotFound()
    {
        // Arrange
        await using var host = await BookstoreApiHost.CreateAsync();
        using var client = host.CreateClient();
        var book = new Book
        {
            Id = 999999,
            Name = "Нет книги",
            Author = "Author",
            Description = "Description",
            Price = 10,
            CategoryId = 1
        };

        // Act
        var response = await client.PutAsync(
            "/api/books/999999",
            TestFormFactory.CreateBookForm(book));

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    [Trait("Requirement", "FR-17")]
    public async Task DeleteMissingBook_ReturnsNotFound()
    {
        // Arrange
        await using var host = await BookstoreApiHost.CreateAsync();
        using var client = host.CreateClient();

        // Act
        var response = await client.DeleteAsync("/api/books/999999");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    [Trait("Requirement", "FR-01")]
    public async Task AnonymousRequest_ToBooks_ReturnsUnauthorized()
    {
        // Arrange
        await using var host = await BookstoreApiHost.CreateAsync();
        using var client = host.CreateAnonymousClient();

        // Act
        var response = await client.GetAsync("/api/books");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    [Trait("Requirement", "FR-20")]
    public async Task UserWithoutAdminRole_CreateBook_ReturnsForbidden()
    {
        // Arrange
        await using var host = await BookstoreApiHost.CreateAsync();
        using var client = host.CreateUserClient();

        // Act
        var response = await client.PostAsync(
            "/api/books",
            TestFormFactory.CreateBookForm(CreateBookPayload()));

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
