using Microsoft.AspNetCore.Mvc;
using WEB_453502_ARESHCHANKA.UI.Controllers;
using WEB_453502_ARESHCHANKA.UI.Models;

namespace WEB_453502_ARESHCHANKA.Tests.UI;

public sealed class HomeControllerTests
{
    [Fact]
    public void Index_ReturnsViewWithSelectList()
    {
        var controller = new HomeController();

        var result = controller.Index();

        var view = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<IndexViewModel>(view.Model);
        Assert.NotNull(model.Items);
        Assert.Null(model.SelectedItemId);
        Assert.Equal("Лабораторная работа №2", controller.ViewData["Title"]);
    }

    [Fact]
    public void IndexPost_ReturnsViewWithRestoredSelectList()
    {
        var controller = new HomeController();
        var model = new IndexViewModel { SelectedItemId = 2 };

        var result = controller.Index(model);

        var view = Assert.IsType<ViewResult>(result);
        Assert.Same(model, view.Model);
        Assert.NotNull(model.Items);
        Assert.Equal(2, model.SelectedItemId);
    }
}
