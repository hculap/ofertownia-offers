using Ofertownia.Offers.Api.Handlers;

namespace Ofertownia.Offers.Api.Endpoints;

public static class HealthEndpoints
{
    public static IEndpointRouteBuilder MapHealthEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/health", (HealthHandler handler, CancellationToken ct) => handler.CheckAsync(ct));
        return app;
    }
}
