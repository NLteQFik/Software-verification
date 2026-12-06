using System.Net;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using NSubstitute;
using WEB_453502_ARESHCHANKA.Tests.TestInfrastructure;
using WEB_453502_ARESHCHANKA.UI.Controllers;
using WEB_453502_ARESHCHANKA.UI.HelperClasses;
using WEB_453502_ARESHCHANKA.UI.Models;
using WEB_453502_ARESHCHANKA.UI.Services.Authentication;
using WEB_453502_ARESHCHANKA.UI.Services.FileService;

namespace WEB_453502_ARESHCHANKA.Tests.UI;

public sealed class AccountControllerTests
{
    private static AccountController CreateController(
        IHttpClientFactory factory,
        ITokenAccessor tokenAccessor,
        IFileService? fileService = null)
    {
        var httpContext = new DefaultHttpContext();
        var controller = new AccountController(
            factory,
            tokenAccessor,
            Options.Create(new KeycloakData
            {
                Host = "http://localhost:8080",
                Realm = "Areshchanka",
                ClientId = "client",
                ClientSecret = "secret"
            }),
            fileService ?? Substitute.For<IFileService>())
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = httpContext
            }
        };

        controller.Url = Substitute.For<IUrlHelper>();

        return controller;
    }

    private static IHttpClientFactory CreateFactory(StubHttpMessageHandler handler)
    {
        var factory = Substitute.For<IHttpClientFactory>();
        factory.CreateClient().Returns(new HttpClient(handler));
        return factory;
    }

    private static ITokenAccessor CreateTokenAccessor()
    {
        var accessor = Substitute.For<ITokenAccessor>();
        accessor
            .SetAuthorizationHeaderAsync(Arg.Any<HttpClient>(), Arg.Any<bool>())
            .Returns(Task.CompletedTask);
        return accessor;
    }

    [Fact]
    [Trait("Requirement", "FR-19")]
    public void Register_Get_ReturnsEmptyForm()
    {
        // Arrange
        var controller = CreateController(
            CreateFactory(new StubHttpMessageHandler(HttpStatusCode.OK)),
            CreateTokenAccessor());

        // Act
        var result = controller.Register();

        // Assert
        var view = Assert.IsType<ViewResult>(result);
        Assert.IsType<RegisterUserViewModel>(view.Model);
    }

    [Fact]
    [Trait("Requirement", "FR-19")]
    public async Task Register_PostInvalidModelState_ReturnsViewWithoutApiCall()
    {
        // Arrange
        var handler = new StubHttpMessageHandler(HttpStatusCode.OK);
        var controller = CreateController(CreateFactory(handler), CreateTokenAccessor());
        controller.ModelState.AddModelError("Email", "required");

        // Act
        var result = await controller.Register(new RegisterUserViewModel());

        // Assert
        Assert.IsType<ViewResult>(result);
        Assert.Empty(handler.Requests);
    }

    [Fact]
    [Trait("Requirement", "FR-19")]
    public async Task Register_TokenFailure_ReturnsViewWithError()
    {
        // Arrange
        var tokenAccessor = Substitute.For<ITokenAccessor>();
        tokenAccessor
            .SetAuthorizationHeaderAsync(Arg.Any<HttpClient>(), Arg.Any<bool>())
            .Returns(Task.FromException(new InvalidOperationException("token failed")));
        var handler = new StubHttpMessageHandler(HttpStatusCode.OK);
        var controller = CreateController(CreateFactory(handler), tokenAccessor);
        var model = new RegisterUserViewModel
        {
            Email = "user@example.com",
            Password = "Password1",
            ConfirmPassword = "Password1"
        };

        // Act
        var result = await controller.Register(model);

        // Assert
        Assert.IsType<ViewResult>(result);
        Assert.Contains(
            controller.ModelState[string.Empty]!.Errors,
            error => error.ErrorMessage.Contains("token failed"));
    }

    [Fact]
    [Trait("Requirement", "FR-19")]
    public async Task Register_InvalidAvatar_ReturnsViewWithFileError()
    {
        // Arrange
        var fileService = Substitute.For<IFileService>();
        fileService.SaveFileAsync(Arg.Any<IFormFile>())
            .Returns(Task.FromException<string>(new InvalidDataException("bad image")));
        var handler = new StubHttpMessageHandler(HttpStatusCode.Created);
        var controller = CreateController(CreateFactory(handler), CreateTokenAccessor(), fileService);
        var model = new RegisterUserViewModel
        {
            Email = "user@example.com",
            Password = "Password1",
            ConfirmPassword = "Password1",
            Avatar = TestFormFactory.CreateFile()
        };

        // Act
        var result = await controller.Register(model);

        // Assert
        Assert.IsType<ViewResult>(result);
        Assert.Contains(
            controller.ModelState[nameof(model.Avatar)]!.Errors,
            error => error.ErrorMessage == "bad image");
        Assert.Empty(handler.Requests);
    }

    [Fact]
    [Trait("Requirement", "FR-19")]
    public async Task Register_Success_RedirectsToHome()
    {
        // Arrange
        var handler = new StubHttpMessageHandler(
            HttpStatusCode.Created,
            """{"id":"user-1"}""");
        var controller = CreateController(CreateFactory(handler), CreateTokenAccessor());
        var model = new RegisterUserViewModel
        {
            Email = "user@example.com",
            Password = "Password1",
            ConfirmPassword = "Password1"
        };

        // Act
        var result = await controller.Register(model);

        // Assert
        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Index", redirect.ActionName);
        Assert.Equal("Home", redirect.ControllerName);
        Assert.Equal(HttpMethod.Post, handler.Requests.Single().Method);
        Assert.Contains("/admin/realms/Areshchanka/users", handler.Requests[0].RequestUri!.AbsoluteUri);
    }

    [Fact]
    [Trait("Requirement", "FR-19")]
    public async Task Register_KeycloakError_ReturnsViewWithError()
    {
        // Arrange
        var handler = new StubHttpMessageHandler(
            HttpStatusCode.BadRequest,
            """{"error":"invalid"}""");
        var controller = CreateController(CreateFactory(handler), CreateTokenAccessor());
        var model = new RegisterUserViewModel
        {
            Email = "user@example.com",
            Password = "Password1",
            ConfirmPassword = "Password1"
        };

        // Act
        var result = await controller.Register(model);

        // Assert
        Assert.IsType<ViewResult>(result);
        Assert.Contains(
            controller.ModelState[string.Empty]!.Errors,
            error => error.ErrorMessage.Contains("BadRequest"));
    }

    [Fact]
    [Trait("Requirement", "FR-19")]
    public async Task Register_WithAvatar_UsesSavedAvatarUrl()
    {
        // Arrange
        var fileService = Substitute.For<IFileService>();
        fileService.SaveFileAsync(Arg.Any<IFormFile>())
            .Returns(Task.FromResult("/images/avatar.png"));
        var handler = new StubHttpMessageHandler(HttpStatusCode.Created, "{}");
        var controller = CreateController(CreateFactory(handler), CreateTokenAccessor(), fileService);
        var model = new RegisterUserViewModel
        {
            Email = "user@example.com",
            Password = "Password1",
            ConfirmPassword = "Password1",
            Avatar = TestFormFactory.CreateFile()
        };

        // Act
        var result = await controller.Register(model);

        // Assert
        Assert.IsType<RedirectToActionResult>(result);
        await fileService.Received(1).SaveFileAsync(model.Avatar);
    }

    [Fact]
    public void AccessDenied_ReturnsView()
    {
        // Arrange
        var controller = CreateController(
            CreateFactory(new StubHttpMessageHandler(HttpStatusCode.OK)),
            CreateTokenAccessor());

        // Act
        var result = controller.AccessDenied();

        // Assert
        Assert.IsType<ViewResult>(result);
    }

    [Fact]
    [Trait("Requirement", "FR-19")]
    public async Task Login_ChallengesKeycloakScheme()
    {
        // Arrange
        var authentication = Substitute.For<IAuthenticationService>();
        authentication
            .ChallengeAsync(Arg.Any<HttpContext>(), "keycloak", Arg.Any<AuthenticationProperties>())
            .Returns(Task.CompletedTask);
        var controller = CreateController(
            CreateFactory(new StubHttpMessageHandler(HttpStatusCode.OK)),
            CreateTokenAccessor());
        controller.HttpContext.RequestServices = new ServiceCollection()
            .AddSingleton(authentication)
            .BuildServiceProvider();

        // Act
        await controller.Login();

        // Assert
        await authentication.Received(1).ChallengeAsync(
            Arg.Any<HttpContext>(),
            "keycloak",
            Arg.Any<AuthenticationProperties>());
    }

    [Fact]
    [Trait("Requirement", "FR-19")]
    public async Task Logout_SignsOutOfCookieAndKeycloak()
    {
        // Arrange
        var authentication = Substitute.For<IAuthenticationService>();
        authentication
            .SignOutAsync(Arg.Any<HttpContext>(), Arg.Any<string>(), Arg.Any<AuthenticationProperties>())
            .Returns(Task.CompletedTask);
        var controller = CreateController(
            CreateFactory(new StubHttpMessageHandler(HttpStatusCode.OK)),
            CreateTokenAccessor());
        controller.HttpContext.RequestServices = new ServiceCollection()
            .AddSingleton(authentication)
            .BuildServiceProvider();

        // Act
        await controller.Logout();

        // Assert
        await authentication.Received(2).SignOutAsync(
            Arg.Any<HttpContext>(),
            Arg.Any<string>(),
            Arg.Any<AuthenticationProperties>());
    }
}
