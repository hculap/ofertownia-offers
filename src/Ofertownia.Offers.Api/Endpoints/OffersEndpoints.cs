using Ofertownia.Offers.Api.Handlers;

namespace Ofertownia.Offers.Api.Endpoints;

public static class OffersEndpoints
{
    public static IEndpointRouteBuilder MapOffersEndpoints(this IEndpointRouteBuilder app)
    {
        var offers = app.MapGroup("/offers");

        offers.MapGet("/", (OffersHandler handler, CancellationToken ct) => handler.ListAsync(ct));
        offers.MapGet("/{id:int}", (int id, OffersHandler handler, CancellationToken ct) => handler.GetAsync(id, ct));

        return app;
    }
}
