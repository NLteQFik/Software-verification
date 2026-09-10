using WEB_453502_ARESHCHANKA.UI.Services.CategoryService;

namespace WEB_453502_ARESHCHANKA.UI.Extensions
{
    public static class HostingExtensions
    {
        public static void RegisterCustomServices(this WebApplicationBuilder builder)
        {
            builder.Services.AddScoped<ICategoryService, MemoryCategoryService>();
            builder.Services.AddScoped<IBookService, MemoryBookService>();
        }
    }
}
