using System.Net;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using NSubstitute;
using WEB_453502_ARESHCHANKA.Tests.TestInfrastructure;
using WEB_453502_ARESHCHANKA.UI.HelperClasses;
using WEB_453502_ARESHCHANKA.UI.Services.Authentication;

namespace WEB_453502_ARESHCHANKA.Tests.UI;

public sealed class KeycloakTokenAccessorTests
{
    private static KeycloakTokenAccessor CreateAccessor(
        StubHttpMessageHandler handler,
        HttpContextAccessor? accessor = null)
    {
        return new KeycloakTokenAccessor(
            accessor ?? new HttpContextAccessor { HttpContext = new DefaultHttpContext() },
            Options.Create(new KeycloakData
            {
                Host = "http://localhost:8080",
                Realm = "Areshchanka",
                ClientId = "client",
                ClientSecret = "secret"
            }),
            new HttpClient(handler));
    }

    [Fact]
    [Trait("Requirement", "FR-19")]
    public async Task SetAuthorizationHeaderAsync_ClientToken_SetsBearerHeader()
    {
        // Arrange
        var handler = new StubHttpMessageHandler(
            HttpStatusCode.OK,
            """{"access_token":"client-token"}""");
        var accessor = CreateAccessor(handler);
        var target = new HttpClient();

        // Act
        await accessor.SetAuthorizationHeaderAsync(target, isClient: true);

        // Assert
        Assert.Equal("Bearer", target.DefaultRequestHeaders.Authorization!.Scheme);
        Assert.Equal("client-token", target.DefaultRequestHeaders.Authorization.Parameter);
    }

    [Fact]
    [Trait("Requirement", "FR-19")]
    public async Task SetAuthorizationHeaderAsync_ClientTokenError_ThrowsHttpRequestException()
    {
        // Arrange
        var handler = new StubHttpMessageHandler(HttpStatusCode.BadRequest);
        var accessor = CreateAccessor(handler);

        // Act & Assert
        await Assert.ThrowsAsync<HttpRequestException>(
            () => accessor.SetAuthorizationHeaderAsync(new HttpClient(), isClient: true));
    }

    [Fact]
    [Trait("Requirement", "FR-19")]
    public async Task SetAuthorizationHeaderAsync_MissingAccessToken_ThrowsHttpRequestException()
    {
        // Arrange
        var handler = new StubHttpMessageHandler(HttpStatusCode.OK, "{}");
        var accessor = CreateAccessor(handler);

        // Act & Assert
        await Assert.ThrowsAsync<HttpRequestException>(
            () => accessor.SetAuthorizationHeaderAsync(new HttpClient(), isClient: true));
    }

    [Fact]
    [Trait("Requirement", "FR-19")]
    public async Task SetAuthorizationHeaderAsync_AnonymousUser_DoesNotSetHeader()
    {
        // Arrange
        var handler = new StubHttpMessageHandler(HttpStatusCode.OK);
        var accessor = CreateAccessor(handler);
        var target = new HttpClient();

        // Act
        await accessor.SetAuthorizationHeaderAsync(target, isClient: false);

        // Assert
        Assert.Null(target.DefaultRequestHeaders.Authorization);
        Assert.Empty(handler.Requests);
    }

    [Fact]
    [Trait("Requirement", "FR-19")]
    public async Task SetAuthorizationHeaderAsync_AuthenticatedUser_SetsUserToken()
    {
        // Arrange
        var properties = new AuthenticationProperties();
        properties.StoreTokens(new[]
        {
            new AuthenticationToken { Name = "access_token", Value = "user-token" }
        });
        var principal = new ClaimsPrincipal(new ClaimsIdentity(
            new[] { new Claim(ClaimTypes.Name, "user") },
            "test"));
        var ticket = new AuthenticationTicket(principal, properties, "keycloak");

        var authentication = Substitute.For<IAuthenticationService>();
        authentication
            .AuthenticateAsync(Arg.Any<HttpContext>(), "keycloak")
            .Returns(AuthenticateResult.Success(ticket));

        var context = new DefaultHttpContext { User = principal };
        context.RequestServices = new ServiceCollection()
            .AddSingleton(authentication)
            .BuildServiceProvider();
        var accessor = CreateAccessor(
            new StubHttpMessageHandler(HttpStatusCode.OK),
            new HttpContextAccessor { HttpContext = context });
        var target = new HttpClient();

        // Act
        await accessor.SetAuthorizationHeaderAsync(target, isClient: false);

        // Assert
        Assert.Equal("user-token", target.DefaultRequestHeaders.Authorization!.Parameter);
    }
}
