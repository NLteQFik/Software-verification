using System.Net.Http.Json;
using System.Text.Json;

namespace WEB_453502_ARESHCHANKA.UI.Services.CategoryService
{
    public class ApiCategoryService : ICategoryService
    {
        private readonly HttpClient _httpClient;
        private readonly JsonSerializerOptions _serializerOptions;
        private readonly ILogger<ApiCategoryService> _logger;

        public ApiCategoryService(HttpClient httpClient, ILogger<ApiCategoryService> logger)
        {
            _httpClient = httpClient;
            _serializerOptions = new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            };
            _logger = logger;
        }

        public async Task<ResponseData<List<Category>>> GetCategoryListAsync()
        {
            try
            {
                var response = await _httpClient.GetAsync(_httpClient.BaseAddress);

                if (response.IsSuccessStatusCode)
                {
                    var categories = await response.Content
                        .ReadFromJsonAsync<List<Category>>(_serializerOptions);

                    return ResponseData<List<Category>>.Success(categories ?? new List<Category>());
                }

                _logger.LogError(
                    "Категории не получены от сервера. Error: {StatusCode}",
                    response.StatusCode);

                return ResponseData<List<Category>>.Error(
                    $"Категории не получены от сервера. Error: {response.StatusCode}");
            }
            catch (JsonException ex)
            {
                _logger.LogError(ex, "Ошибка разбора ответа API");

                return ResponseData<List<Category>>.Error($"Ошибка: {ex.Message}");
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "Ошибка запроса к API");

                return ResponseData<List<Category>>.Error(
                    $"Ошибка запроса к API: {ex.Message}");
            }
        }
    }
}
