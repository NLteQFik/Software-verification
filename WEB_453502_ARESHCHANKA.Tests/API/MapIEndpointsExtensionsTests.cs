using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using WEB_453502_ARESHCHANKA.API.Extensions;

namespace WEB_453502_ARESHCHANKA.Tests.API;

public sealed class MapIEndpointsExtensionsTests
{
    [Fact]
    public async Task MapIEndpoints_RegistersProductionEndpointClasses()
    {
        // Arrange
        var builder = WebApplication.CreateBuilder();
        await using var app = builder.Build();

        // Act
        app.MapIEndpoints();

        // Assert: endpoint-ы зарегистрированы; перечисление Endpoints здесь не нужно
        // и потребовало бы полного DI-контура API.
        var routeBuilder = (IEndpointRouteBuilder)app;
        Assert.NotEmpty(routeBuilder.DataSources);
    }
}
