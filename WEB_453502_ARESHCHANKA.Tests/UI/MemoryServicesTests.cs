using Microsoft.Extensions.Configuration;
using WEB_453502_ARESHCHANKA.Domain.Entities;
using WEB_453502_ARESHCHANKA.UI.Services.BookService;
using WEB_453502_ARESHCHANKA.UI.Services.CategoryService;

namespace WEB_453502_ARESHCHANKA.Tests.UI;

public sealed class MemoryServicesTests
{
    private static IConfiguration CreateConfiguration(int itemsPerPage = 3)
    {
        return new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ItemsPerPage"] = itemsPerPage.ToString()
            })
            .Build();
    }

    [Fact]
    [Trait("Requirement", "FR-02")]
    public async Task MemoryCategoryService_ReturnsSevenCategories()
    {
        // Arrange
        var service = new MemoryCategoryService();

        // Act
        var response = await service.GetCategoryListAsync();

        // Assert
        Assert.True(response.Successfull);
        Assert.Equal(7, response.Data!.Count);
        Assert.Contains(response.Data, category => category.NormalizedName == "fantasy");
    }

    [Fact]
    [Trait("Requirement", "FR-02")]
    public async Task MemoryBookService_FirstPage_ReturnsThreeBooks()
    {
        // Arrange
        var service = new MemoryBookService(
            new MemoryCategoryService(),
            CreateConfiguration());

        // Act
        var response = await service.GetBookListAsync(null);

        // Assert
        Assert.True(response.Successfull);
        Assert.Equal(3, response.Data!.Items.Count);
        Assert.Equal(1, response.Data.CurrentPage);
        Assert.Equal(5, response.Data.TotalPages);
    }

    [Fact]
    [Trait("Requirement", "FR-03")]
    public async Task MemoryBookService_CategoryFilter_ReturnsOnlyFantasy()
    {
        // Arrange
        var service = new MemoryBookService(
            new MemoryCategoryService(),
            CreateConfiguration());
        var categories = await new MemoryCategoryService().GetCategoryListAsync();
        var fantasyId = categories.Data!
            .Single(category => category.NormalizedName == "fantasy").Id;

        // Act
        var response = await service.GetBookListAsync("fantasy");

        // Assert
        Assert.True(response.Successfull);
        Assert.NotEmpty(response.Data!.Items);
        Assert.All(response.Data.Items, book => Assert.Equal(fantasyId, book.CategoryId));
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(99, 5)]
    [Trait("Requirement", "FR-02")]
    public async Task MemoryBookService_PageOutOfRange_IsClamped(
        int requestedPage,
        int expectedPage)
    {
        // Arrange
        var service = new MemoryBookService(
            new MemoryCategoryService(),
            CreateConfiguration());

        // Act
        var response = await service.GetBookListAsync(null, requestedPage);

        // Assert
        Assert.Equal(expectedPage, response.Data!.CurrentPage);
    }

    [Fact]
    [Trait("Requirement", "FR-14")]
    public async Task MemoryBookService_GetById_ReturnsBook()
    {
        // Arrange
        var service = new MemoryBookService(
            new MemoryCategoryService(),
            CreateConfiguration());

        // Act
        var response = await service.GetBookByIdAsync(1);

        // Assert
        Assert.True(response.Successfull);
        Assert.Equal("1984", response.Data!.Name);
    }

    [Fact]
    [Trait("Requirement", "FR-14")]
    public async Task MemoryBookService_GetById_Missing_ReturnsError()
    {
        // Arrange
        var service = new MemoryBookService(
            new MemoryCategoryService(),
            CreateConfiguration());

        // Act
        var response = await service.GetBookByIdAsync(999);

        // Assert
        Assert.False(response.Successfull);
        Assert.NotNull(response.ErrorMessage);
    }

    [Fact]
    [Trait("Requirement", "FR-15")]
    public async Task MemoryBookService_CreateUpdateDelete_CompleteWithoutErrors()
    {
        // Arrange
        var service = new MemoryBookService(
            new MemoryCategoryService(),
            CreateConfiguration());
        var book = new Book { Id = 100, Name = "New" };

        // Act
        var created = await service.CreateBookAsync(book, null);
        await service.UpdateBookAsync(book.Id, book, null);
        await service.DeleteBookAsync(book.Id);

        // Assert
        Assert.True(created.Successfull);
        Assert.Same(book, created.Data);
    }
}
