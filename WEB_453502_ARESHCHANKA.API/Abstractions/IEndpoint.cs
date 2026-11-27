using Microsoft.AspNetCore.Routing;

namespace WEB_453502_ARESHCHANKA.API.Abstractions
{
    public interface IEndpoint
    {
        void MapEndpoint(IEndpointRouteBuilder app);
    }
}
