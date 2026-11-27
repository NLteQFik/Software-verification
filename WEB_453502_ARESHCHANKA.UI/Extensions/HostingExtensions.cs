using WEB_453502_ARESHCHANKA.Domain.Entities;
using WEB_453502_ARESHCHANKA.UI.HelperClasses;
using WEB_453502_ARESHCHANKA.UI.Models;
using WEB_453502_ARESHCHANKA.UI.Services.Authentication;
using WEB_453502_ARESHCHANKA.UI.Services.CartService;
using WEB_453502_ARESHCHANKA.UI.Services.CategoryService;
using WEB_453502_ARESHCHANKA.UI.Services.FileService;

namespace WEB_453502_ARESHCHANKA.UI.Extensions
{
    public static class HostingExtensions
    {
        public static void RegisterCustomServices(
            this WebApplicationBuilder builder,
            UriData uriData)
        {
            builder.Services.Configure<KeycloakData>(
                builder.Configuration.GetSection("Keycloak"));

            builder.Services.AddHttpContextAccessor();
            builder.Services.AddHttpClient();
            builder.Services.AddHttpClient<ITokenAccessor, KeycloakTokenAccessor>();
            builder.Services.AddScoped<IFileService, LocalFileService>();
            builder.Services.AddScoped<Cart>(sp => SessionCart.GetCart(sp));

            builder.Services.AddHttpClient<IBookService, ApiBookService>(options =>
                options.BaseAddress = new Uri(uriData.ApiUri + "books"));

            builder.Services.AddHttpClient<ICategoryService, ApiCategoryService>(options =>
                options.BaseAddress = new Uri(uriData.ApiUri + "categories"));
        }
    }
}
