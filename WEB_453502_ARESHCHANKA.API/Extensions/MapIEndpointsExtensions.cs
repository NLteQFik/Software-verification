using WEB_453502_ARESHCHANKA.API.Abstractions;

namespace WEB_453502_ARESHCHANKA.API.Extensions
{
    public static class MapIEndpointsExtensions
    {
        public static void MapIEndpoints(this WebApplication app)
        {
            var endpoints = typeof(Program).Assembly
                .GetTypes()
                .Where(t => typeof(IEndpoint).IsAssignableFrom(t)
                    && !t.IsInterface
                    && !t.IsAbstract)
                .Select(t => (IEndpoint)Activator.CreateInstance(t)!)
                .ToArray();

            foreach (var endpoint in endpoints)
            {
                endpoint.MapEndpoint(app);
            }
        }
    }
}
