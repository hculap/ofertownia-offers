using Ofertownia.Offers.Api.Handlers;

namespace Ofertownia.Offers.Api.Endpoints;

/// <summary>Endpoints for other services in the internal network. No demo headers.</summary>
public static class InternalEndpoints
{
    public static IEndpointRouteBuilder MapInternalEndpoints(this IEndpointRouteBuilder app)
    {
        var internalApi = app.MapGroup("/internal");

        internalApi.MapGet("/offers/{id:int}",
            (int id, InternalHandler handler, CancellationToken ct) => handler.GetOfferAsync(id, ct));

        internalApi.MapGet("/employers",
            (InternalHandler handler, CancellationToken ct) => handler.ListEmployersAsync(ct));

        return app;
    }
}
