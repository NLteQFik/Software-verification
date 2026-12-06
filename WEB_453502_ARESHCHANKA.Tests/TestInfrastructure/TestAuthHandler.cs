using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace WEB_453502_ARESHCHANKA.Tests.TestInfrastructure;

/// <summary>
/// Тестовая схема аутентификации: по умолчанию выдаёт роль POWER-USER.
/// Заголовок X-Anonymous имитирует отсутствие входа, X-Role: user — пользователя без прав.
/// </summary>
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

        var requestedRole = Request.Headers["X-Role"].ToString();
        var claims = new List<Claim>
        {
            new(ClaimTypes.Name, "integration-test-user")
        };

        if (!string.Equals(requestedRole, "user", StringComparison.OrdinalIgnoreCase))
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
