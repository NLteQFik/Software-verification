using Microsoft.AspNetCore.Http.HttpResults;
using WEB_453502_ARESHCHANKA.API.Features;
using WEB_453502_ARESHCHANKA.Domain.Entities;
using WEB_453502_ARESHCHANKA.Domain.Models;
using WEB_453502_ARESHCHANKA.Tests.TestInfrastructure;

namespace WEB_453502_ARESHCHANKA.Tests.API;

public sealed class GetAllBooksTests
{
    [Fact]
    [Trait("Requirement", "FR-02")]
    public async Task Handler_DefaultRequest_ReturnsFirstPageWithThreeBooks()
    {
        // Arrange
        using var database = SqliteTestDatabase.Create();
        var category = database.AddCategory();
        database.AddBooks(7, category);
        var cache = TestCache.Create();

        // Act
        var result = await GetAllBooks.Handler(
            database.Context,
            cache,
            category: null,
            pageNo: 1,
            pageSize: 3,
            CancellationToken.None);

        // Assert
        var ok = Assert.IsType<Ok<ResponseData<ListModel<Book>>>>(result);
        Assert.True(ok.Value!.Successfull);
        Assert.Equal(3, ok.Value.Data!.Items.Count);
        Assert.Equal(1, ok.Value.Data.CurrentPage);
        Assert.Equal(3, ok.Value.Data.TotalPages);
    }

    [Fact]
    [Trait("Requirement", "FR-03")]
    public async Task Handler_WithCategoryFilter_ReturnsOnlyMatchingBooks()
    {
        // Arrange
        using var database = SqliteTestDatabase.Create();
        var fantasy = database.AddCategory("Фантастика", "fantasy");
        var detective = database.AddCategory("Детектив", "detective");
        database.AddBooks(4, fantasy, "Fantasy");
        database.AddBooks(3, detective, "Detective");
        var cache = TestCache.Create();

        // Act
        var result = await GetAllBooks.Handler(
            database.Context,
            cache,
            category: "fantasy",
            pageNo: 1,
            pageSize: 10,
            CancellationToken.None);

        // Assert
        var ok = Assert.IsType<Ok<ResponseData<ListModel<Book>>>>(result);
        Assert.All(ok.Value!.Data!.Items, book => Assert.Equal(fantasy.Id, book.CategoryId));
        Assert.Equal(4, ok.Value.Data.Items.Count);
        Assert.Equal(1, ok.Value.Data.TotalPages);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(-5, 1)]
    [Trait("Requirement", "FR-13")]
    public async Task Handler_InvalidPageNo_IsClampedToFirstPage(
        int requestedPage,
        int expectedPage)
    {
        // Arrange
        using var database = SqliteTestDatabase.Create();
        var category = database.AddCategory();
        database.AddBooks(5, category);
        var cache = TestCache.Create();

        // Act
        var result = await GetAllBooks.Handler(
            database.Context,
            cache,
            category: null,
            pageNo: requestedPage,
            pageSize: 3,
            CancellationToken.None);

        // Assert
        var ok = Assert.IsType<Ok<ResponseData<ListModel<Book>>>>(result);
        Assert.Equal(expectedPage, ok.Value!.Data!.CurrentPage);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(100, 20)]
    [Trait("Requirement", "FR-13")]
    public async Task Handler_PageSizeOutOfRange_IsClamped(
        int requestedPageSize,
        int expectedCount)
    {
        // Arrange
        using var database = SqliteTestDatabase.Create();
        var category = database.AddCategory();
        database.AddBooks(25, category);
        var cache = TestCache.Create();

        // Act
        var result = await GetAllBooks.Handler(
            database.Context,
            cache,
            category: null,
            pageNo: 1,
            pageSize: requestedPageSize,
            CancellationToken.None);

        // Assert
        var ok = Assert.IsType<Ok<ResponseData<ListModel<Book>>>>(result);
        Assert.Equal(expectedCount, ok.Value!.Data!.Items.Count);
    }

    [Fact]
    [Trait("Requirement", "FR-13")]
    public async Task Handler_PageBeyondLast_ReturnsUnsuccessfulResponse()
    {
        // Arrange
        using var database = SqliteTestDatabase.Create();
        var category = database.AddCategory();
        database.AddBooks(7, category);
        var cache = TestCache.Create();

        // Act
        var result = await GetAllBooks.Handler(
            database.Context,
            cache,
            category: null,
            pageNo: 99,
            pageSize: 3,
            CancellationToken.None);

        // Assert
        var ok = Assert.IsType<Ok<ResponseData<ListModel<Book>>>>(result);
        Assert.False(ok.Value!.Successfull);
        Assert.NotNull(ok.Value.ErrorMessage);
    }

    [Fact]
    [Trait("Requirement", "FR-03")]
    public async Task Handler_UnknownCategory_ReturnsEmptySuccessfulPage()
    {
        // Arrange
        using var database = SqliteTestDatabase.Create();
        var category = database.AddCategory();
        database.AddBooks(3, category);
        var cache = TestCache.Create();

        // Act
        var result = await GetAllBooks.Handler(
            database.Context,
            cache,
            category: "unknown",
            pageNo: 1,
            pageSize: 3,
            CancellationToken.None);

        // Assert
        var ok = Assert.IsType<Ok<ResponseData<ListModel<Book>>>>(result);
        Assert.True(ok.Value!.Successfull);
        Assert.Empty(ok.Value.Data!.Items);
        Assert.Equal(0, ok.Value.Data.TotalPages);
    }

    [Fact]
    [Trait("Requirement", "FR-02")]
    public async Task Handler_EmptyDatabase_ReturnsEmptyPage()
    {
        // Arrange
        using var database = SqliteTestDatabase.Create();
        var cache = TestCache.Create();

        // Act
        var result = await GetAllBooks.Handler(
            database.Context,
            cache,
            category: null,
            pageNo: 1,
            pageSize: 3,
            CancellationToken.None);

        // Assert
        var ok = Assert.IsType<Ok<ResponseData<ListModel<Book>>>>(result);
        Assert.True(ok.Value!.Successfull);
        Assert.Empty(ok.Value.Data!.Items);
        Assert.Equal(0, ok.Value.Data.TotalPages);
    }
}
