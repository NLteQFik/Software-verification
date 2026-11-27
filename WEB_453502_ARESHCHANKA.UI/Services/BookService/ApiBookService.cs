using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using WEB_453502_ARESHCHANKA.UI.Services.Authentication;

namespace WEB_453502_ARESHCHANKA.UI.Services.BookService
{
    public class ApiBookService : IBookService
    {
        private readonly HttpClient _httpClient;
        private readonly JsonSerializerOptions _serializerOptions;
        private readonly ILogger<ApiBookService> _logger;
        private readonly ITokenAccessor _tokenAccessor;
        private readonly string _pageSize;

        public ApiBookService(
            HttpClient httpClient,
            IConfiguration configuration,
            ILogger<ApiBookService> logger,
            ITokenAccessor tokenAccessor)
        {
            _httpClient = httpClient;
            _pageSize = configuration.GetSection("ItemsPerPage").Value ?? "3";
            _serializerOptions = new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            };
            _logger = logger;
            _tokenAccessor = tokenAccessor;
        }

        public async Task<ResponseData<ListModel<Book>>> GetBookListAsync(
            string? categoryNormalizedName,
            int pageNo = 1)
        {
            await TrySetAuthorizationHeaderAsync();

            var urlString = new StringBuilder(_httpClient.BaseAddress!.AbsoluteUri);

            if (!string.IsNullOrWhiteSpace(categoryNormalizedName))
            {
                urlString.Append($"/{categoryNormalizedName}");
            }

            var query = new List<string>();

            if (pageNo > 1)
            {
                query.Add($"pageNo={pageNo}");
            }

            if (_pageSize != "3")
            {
                query.Add($"pageSize={_pageSize}");
            }

            if (query.Count > 0)
            {
                urlString.Append('?').Append(string.Join('&', query));
            }

            try
            {
                var response = await _httpClient.GetAsync(new Uri(urlString.ToString()));

                if (response.IsSuccessStatusCode)
                {
                    var data = await response.Content
                        .ReadFromJsonAsync<ResponseData<ListModel<Book>>>(_serializerOptions);

                    return data ?? ResponseData<ListModel<Book>>.Error("Сервер вернул пустой ответ");
                }

                _logger.LogError(
                    "Данные не получены от сервера. Error: {StatusCode}",
                    response.StatusCode);

                return ResponseData<ListModel<Book>>.Error(
                    $"Данные не получены от сервера. Error: {response.StatusCode}");
            }
            catch (JsonException ex)
            {
                _logger.LogError(ex, "Ошибка разбора ответа API");

                return ResponseData<ListModel<Book>>.Error($"Ошибка: {ex.Message}");
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "Ошибка запроса к API");

                return ResponseData<ListModel<Book>>.Error(
                    $"Ошибка запроса к API: {ex.Message}");
            }
        }

        public async Task<ResponseData<Book>> GetBookByIdAsync(int id)
        {
            if (!await TrySetAuthorizationHeaderAsync())
            {
                return ResponseData<Book>.Error("Не удалось получить токен пользователя");
            }

            var url = $"{_httpClient.BaseAddress!.AbsoluteUri}/{id}";

            try
            {
                var response = await _httpClient.GetAsync(url);

                if (response.IsSuccessStatusCode)
                {
                    var book = await response.Content.ReadFromJsonAsync<Book>(_serializerOptions);

                    return book is null
                        ? ResponseData<Book>.Error("Книга не найдена")
                        : ResponseData<Book>.Success(book);
                }

                _logger.LogError(
                    "Книга не получена от сервера. Error: {StatusCode}",
                    response.StatusCode);

                return ResponseData<Book>.Error(
                    $"Книга не получена от сервера. Error: {response.StatusCode}");
            }
            catch (JsonException ex)
            {
                _logger.LogError(ex, "Ошибка разбора ответа API");

                return ResponseData<Book>.Error($"Ошибка: {ex.Message}");
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "Ошибка запроса к API");

                return ResponseData<Book>.Error($"Ошибка запроса к API: {ex.Message}");
            }
        }

        public async Task<ResponseData<Book>> CreateBookAsync(Book book, IFormFile? formFile)
        {
            if (!await TrySetAuthorizationHeaderAsync())
            {
                return ResponseData<Book>.Error("Не удалось получить токен пользователя");
            }

            using var request = new HttpRequestMessage
            {
                Method = HttpMethod.Post,
                RequestUri = _httpClient.BaseAddress
            };

            var content = new MultipartFormDataContent();

            if (formFile is not null)
            {
                var streamContent = new StreamContent(formFile.OpenReadStream());
                content.Add(streamContent, "file", formFile.FileName);
            }

            var data = new StringContent(
                JsonSerializer.Serialize(book, _serializerOptions),
                Encoding.UTF8,
                "application/json");

            content.Add(data, "book");
            request.Content = content;

            try
            {
                var response = await _httpClient.SendAsync(request, CancellationToken.None);

                if (response.IsSuccessStatusCode)
                {
                    var createdBook = await response.Content
                        .ReadFromJsonAsync<Book>(_serializerOptions);

                    return createdBook is null
                        ? ResponseData<Book>.Error("Сервер вернул пустой ответ")
                        : ResponseData<Book>.Success(createdBook);
                }

                _logger.LogError(
                    "Объект не добавлен. Error: {StatusCode}",
                    response.StatusCode);

                return ResponseData<Book>.Error(
                    $"Объект не добавлен. Error: {response.StatusCode}");
            }
            catch (JsonException ex)
            {
                _logger.LogError(ex, "Ошибка разбора ответа API");

                return ResponseData<Book>.Error($"Ошибка: {ex.Message}");
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "Ошибка запроса к API");

                return ResponseData<Book>.Error($"Ошибка запроса к API: {ex.Message}");
            }
        }

        public async Task UpdateBookAsync(int id, Book book, IFormFile? formFile)
        {
            if (!await TrySetAuthorizationHeaderAsync())
            {
                return;
            }

            book.Id = id;

            using var request = new HttpRequestMessage
            {
                Method = HttpMethod.Put,
                RequestUri = new Uri($"{_httpClient.BaseAddress!.AbsoluteUri}/{id}")
            };

            var content = new MultipartFormDataContent();

            if (formFile is not null)
            {
                var streamContent = new StreamContent(formFile.OpenReadStream());
                content.Add(streamContent, "file", formFile.FileName);
            }

            var data = new StringContent(
                JsonSerializer.Serialize(book, _serializerOptions),
                Encoding.UTF8,
                "application/json");

            content.Add(data, "book");
            request.Content = content;

            try
            {
                var response = await _httpClient.SendAsync(request, CancellationToken.None);

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogError(
                        "Объект не обновлён. Error: {StatusCode}",
                        response.StatusCode);
                }
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "Ошибка запроса к API");
            }
        }

        public async Task DeleteBookAsync(int id)
        {
            if (!await TrySetAuthorizationHeaderAsync())
            {
                return;
            }

            var url = $"{_httpClient.BaseAddress!.AbsoluteUri}/{id}";

            try
            {
                var response = await _httpClient.DeleteAsync(url);

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogError(
                        "Объект не удалён. Error: {StatusCode}",
                        response.StatusCode);
                }
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "Ошибка запроса к API");
            }
        }

        private async Task<bool> TrySetAuthorizationHeaderAsync()
        {
            try
            {
                await _tokenAccessor.SetAuthorizationHeaderAsync(_httpClient, false);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Не удалось получить токен пользователя");
                return false;
            }
        }
    }
}
