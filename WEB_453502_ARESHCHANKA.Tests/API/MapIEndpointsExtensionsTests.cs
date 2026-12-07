using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using WEB_453502_ARESHCHANKA.API.Extensions;

namespace WEB_453502_ARESHCHANKA.Tests.API;

public sealed class MapIEndpointsExtensionsTests
{
    [Fact]
    public async Task MapIEndpoints_RegistersProductionEndpointClasses()
    {
        var builder = WebApplication.CreateBuilder();
        await using var app = builder.Build();

        app.MapIEndpoints();

        var routeBuilder = (IEndpointRouteBuilder)app;
        Assert.NotEmpty(routeBuilder.DataSources);
    }
}
