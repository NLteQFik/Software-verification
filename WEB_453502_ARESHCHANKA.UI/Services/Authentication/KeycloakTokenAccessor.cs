using System.Net.Http.Headers;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using WEB_453502_ARESHCHANKA.UI.HelperClasses;

namespace WEB_453502_ARESHCHANKA.UI.Services.Authentication
{
    public class KeycloakTokenAccessor : ITokenAccessor
    {
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IOptions<KeycloakData> _options;
        private readonly HttpClient _httpClient;

        public KeycloakTokenAccessor(
            IHttpContextAccessor httpContextAccessor,
            IOptions<KeycloakData> options,
            HttpClient httpClient)
        {
            _httpContextAccessor = httpContextAccessor;
            _options = options;
            _httpClient = httpClient;
        }

        public async Task SetAuthorizationHeaderAsync(HttpClient httpClient, bool isClient)
        {
            var token = isClient
                ? await GetClientTokenAsync()
                : await GetUserTokenAsync();

            if (!string.IsNullOrWhiteSpace(token))
            {
                httpClient.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", token);
            }
        }

        private async Task<string?> GetUserTokenAsync()
        {
            var context = _httpContextAccessor.HttpContext;

            if (context?.User.Identity?.IsAuthenticated != true)
            {
                return null;
            }

            return await context.GetTokenAsync("keycloak", "access_token");
        }

        private async Task<string> GetClientTokenAsync()
        {
            var requestUri =
                $"{_options.Value.Host}/realms/{_options.Value.Realm}/protocol/openid-connect/token";

            using var content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["client_id"] = _options.Value.ClientId,
                ["grant_type"] = "client_credentials",
                ["client_secret"] = _options.Value.ClientSecret
            });

            var response = await _httpClient.PostAsync(requestUri, content);

            if (!response.IsSuccessStatusCode)
            {
                throw new HttpRequestException(response.StatusCode.ToString());
            }

            var json = await response.Content.ReadAsStringAsync();
            var token = JsonNode.Parse(json)?["access_token"]?.GetValue<string>();

            return token ?? throw new HttpRequestException("Access token is missing");
        }
    }
}
