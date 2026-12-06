using Microsoft.AspNetCore.Mvc;

namespace WEB_453502_ARESHCHANKA.TestHost;

[ApiController]
[Route("api/test-auth")]
public sealed class TestAuthController : ControllerBase
{
    public sealed record LoginRequest(string Username, string Password);

    [HttpPost("login")]
    public IActionResult Login([FromBody] LoginRequest request)
    {
        if (!string.Equals(request.Password, "password", StringComparison.Ordinal))
        {
            return Unauthorized(new { error = "invalid_credentials" });
        }

        return request.Username.ToLowerInvariant() switch
        {
            "admin" => Ok(new
            {
                token = "admin-token",
                username = "admin",
                role = "POWER-USER"
            }),
            "user" => Ok(new
            {
                token = "user-token",
                username = "user",
                role = "USER"
            }),
            _ => Unauthorized(new { error = "invalid_credentials" })
        };
    }
}
