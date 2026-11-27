namespace WEB_453502_ARESHCHANKA.UI.Services.Authentication
{
    public interface ITokenAccessor
    {
        Task SetAuthorizationHeaderAsync(HttpClient httpClient, bool isClient);
    }
}
