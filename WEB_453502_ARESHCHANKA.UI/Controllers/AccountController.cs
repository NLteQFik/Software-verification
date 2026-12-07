using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using System.Text;
using System.Text.Json;
using WEB_453502_ARESHCHANKA.UI.HelperClasses;
using WEB_453502_ARESHCHANKA.UI.Models;
using WEB_453502_ARESHCHANKA.UI.Services.Authentication;
using WEB_453502_ARESHCHANKA.UI.Services.FileService;

namespace WEB_453502_ARESHCHANKA.UI.Controllers
{
    public class AccountController : Controller
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ITokenAccessor _tokenAccessor;
        private readonly IOptions<KeycloakData> _options;
        private readonly IFileService _fileService;

        public AccountController(
            IHttpClientFactory httpClientFactory,
            ITokenAccessor tokenAccessor,
            IOptions<KeycloakData> options,
            IFileService fileService)
        {
            _httpClientFactory = httpClientFactory;
            _tokenAccessor = tokenAccessor;
            _options = options;
            _fileService = fileService;
        }

        [HttpGet]
        public IActionResult Register()
        {
            return View(new RegisterUserViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterUserViewModel user)
        {
            if (!ModelState.IsValid)
            {
                return View(user);
            }

            using var httpClient = _httpClientFactory.CreateClient();

            try
            {
                await _tokenAccessor.SetAuthorizationHeaderAsync(httpClient, true);
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(string.Empty, $"Не удалось получить токен: {ex.Message}");
                return View(user);
            }

            var avatarUrl = "/images/default-profile-picture.png";

            if (user.Avatar is not null)
            {
                try
                {
                    avatarUrl = await _fileService.SaveFileAsync(user.Avatar);
                }
                catch (InvalidDataException ex)
                {
                    ModelState.AddModelError(nameof(user.Avatar), ex.Message);
                    return View(user);
                }
            }

            var newUser = new CreateUserModel
            {
                Username = user.Email,
                Email = user.Email,
                Attributes = new Dictionary<string, List<string>>
                {
                    ["avatar"] = new List<string> { avatarUrl }
                },
                Credentials = new List<UserCredentials>
                {
                    new() { Value = user.Password }
                }
            };

            var serializerOptions = new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            };

            var userData = JsonSerializer.Serialize(newUser, serializerOptions);
            using var content = new StringContent(userData, Encoding.UTF8, "application/json");
            var requestUri = $"{_options.Value.Host}/admin/realms/{_options.Value.Realm}/users";

            var response = await httpClient.PostAsync(requestUri, content);

            if (response.IsSuccessStatusCode)
            {
                return RedirectToAction("Index", "Home");
            }

            var error = await response.Content.ReadAsStringAsync();
            ModelState.AddModelError(
                string.Empty,
                $"Не удалось зарегистрировать пользователя: {response.StatusCode}. {error}");

            return View(user);
        }

        public async Task Login()
        {
            await HttpContext.ChallengeAsync(
                "keycloak",
                new AuthenticationProperties
                {
                    RedirectUri = Url.Action("Index", "Home")
                });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignOutAsync(
                "keycloak",
                new AuthenticationProperties
                {
                    RedirectUri = Url.Action("Index", "Home")
                });
        }

        public IActionResult AccessDenied()
        {
            return View();
        }

        private sealed class CreateUserModel
        {
            public Dictionary<string, List<string>> Attributes { get; set; } = new();
            public string Username { get; set; } = string.Empty;
            public string Email { get; set; } = string.Empty;
            public bool Enabled { get; set; } = true;
            public bool EmailVerified { get; set; } = true;
            public List<UserCredentials> Credentials { get; set; } = new();
        }

        private sealed class UserCredentials
        {
            public string Type { get; set; } = "password";
            public bool Temporary { get; set; }
            public string Value { get; set; } = string.Empty;
        }
    }
}
