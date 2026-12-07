using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WEB_453502_ARESHCHANKA.API.Controllers;
using WEB_453502_ARESHCHANKA.Domain.Entities;
using WEB_453502_ARESHCHANKA.Tests.TestInfrastructure;

namespace WEB_453502_ARESHCHANKA.Tests.API;

public sealed class CategoriesControllerTests
{
    [Fact]
    [Trait("Requirement", "FR-18")]
    public async Task GetCategories_ReturnsAllCategories()
    {
        using var database = SqliteTestDatabase.Create();
        database.AddCategory("Фантастика", "fantasy");
        database.AddCategory("Детектив", "detective");
        var controller = new CategoriesController(database.Context);

        var result = await controller.GetCategories();

        var ok = Assert.IsType<ActionResult<IEnumerable<Category>>>(result);
        Assert.Equal(2, ok.Value!.Count());
    }

    [Fact]
    [Trait("Requirement", "FR-18")]
    public async Task GetCategory_ExistingId_ReturnsCategory()
    {
        using var database = SqliteTestDatabase.Create();
        var category = database.AddCategory();
        var controller = new CategoriesController(database.Context);

        var result = await controller.GetCategory(category.Id);

        var ok = Assert.IsType<ActionResult<Category>>(result);
        Assert.Equal(category.Id, ok.Value!.Id);
    }

    [Fact]
    [Trait("Requirement", "FR-18")]
    public async Task GetCategory_MissingId_ReturnsNotFound()
    {
        using var database = SqliteTestDatabase.Create();
        var controller = new CategoriesController(database.Context);

        var result = await controller.GetCategory(999);

        Assert.IsType<NotFoundResult>(result.Result);
    }

    [Fact]
    [Trait("Requirement", "FR-18")]
    public async Task PostCategory_ValidCategory_CreatesAndReturnsCreated()
    {
        using var database = SqliteTestDatabase.Create();
        var controller = new CategoriesController(database.Context);
        var category = new Category { Name = "Новинки", NormalizedName = "new" };

        var result = await controller.PostCategory(category);

        var created = Assert.IsType<CreatedAtActionResult>(result.Result);
        Assert.Equal("GetCategory", created.ActionName);
        Assert.Equal(category.Id, ((Category)created.Value!).Id);
        Assert.Single(database.Context.Categories);
    }

    [Fact]
    [Trait("Requirement", "FR-18")]
    public async Task PutCategory_MatchingId_UpdatesCategory()
    {
        using var database = SqliteTestDatabase.Create();
        var category = database.AddCategory();
        var controller = new CategoriesController(database.Context);
        category.Name = "Обновлённая";
        category.NormalizedName = "updated";

        var result = await controller.PutCategory(category.Id, category);

        Assert.IsType<NoContentResult>(result);
        var stored = await database.Context.Categories.FindAsync(category.Id);
        Assert.Equal("Обновлённая", stored!.Name);
    }

    [Fact]
    [Trait("Requirement", "FR-18")]
    public async Task PutCategory_IdMismatch_ReturnsBadRequest()
    {
        using var database = SqliteTestDatabase.Create();
        var category = database.AddCategory();
        var controller = new CategoriesController(database.Context);

        var result = await controller.PutCategory(category.Id + 1, category);

        Assert.IsType<BadRequestResult>(result);
    }

    [Fact]
    [Trait("Requirement", "FR-18")]
    public async Task DeleteCategory_ExistingId_DeletesCategory()
    {
        using var database = SqliteTestDatabase.Create();
        var category = database.AddCategory();
        var controller = new CategoriesController(database.Context);

        var result = await controller.DeleteCategory(category.Id);

        Assert.IsType<NoContentResult>(result);
        Assert.Empty(database.Context.Categories);
    }

    [Fact]
    [Trait("Requirement", "FR-18")]
    public async Task DeleteCategory_MissingId_ReturnsNotFound()
    {
        using var database = SqliteTestDatabase.Create();
        var controller = new CategoriesController(database.Context);

        var result = await controller.DeleteCategory(999);

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    [Trait("Requirement", "NFR-09")]
    public async Task DeleteCategory_WithBooks_CurrentlyCascadeDeletesBooks()
    {
        using var database = SqliteTestDatabase.Create();
        var category = database.AddCategory();
        database.AddBooks(1, category);
        var controller = new CategoriesController(database.Context);

        var result = await controller.DeleteCategory(category.Id);

        Assert.IsType<NoContentResult>(result);
        Assert.Empty(database.Context.Categories);
        Assert.Empty(database.Context.Books);
    }
}
