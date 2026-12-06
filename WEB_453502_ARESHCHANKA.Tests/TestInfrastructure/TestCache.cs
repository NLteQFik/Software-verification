using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.DependencyInjection;

namespace WEB_453502_ARESHCHANKA.Tests.TestInfrastructure;

public static class TestCache
{
    /// <summary>
    /// Возвращает новый экземпляр HybridCache, чтобы кэш одного теста
    /// не влиял на другой тест (тесты независимы).
    /// </summary>
    public static HybridCache Create()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddHybridCache();
        return services.BuildServiceProvider().GetRequiredService<HybridCache>();
    }
}
