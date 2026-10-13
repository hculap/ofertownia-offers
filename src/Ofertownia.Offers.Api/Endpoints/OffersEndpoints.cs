using Ofertownia.Offers.Api.Handlers;
using Ofertownia.Offers.Contracts;

namespace Ofertownia.Offers.Api.Endpoints;

public static class OffersEndpoints
{
    public static IEndpointRouteBuilder MapOffersEndpoints(this IEndpointRouteBuilder app)
    {
        var offers = app.MapGroup("/offers");

        offers.MapGet("/",
            (string? q, string? city, string? category, OffersHandler handler, CancellationToken ct) =>
                handler.ListAsync(q, city, category, ct));
        offers.MapGet("/{id:int}", (int id, OffersHandler handler, CancellationToken ct) => handler.GetAsync(id, ct));

        offers.MapPost("/{id:int}/views",
            (int id, RecordViewRequest request, OfferViewsHandler handler, CancellationToken ct) =>
                handler.RecordAsync(id, request, ct));

        return app;
    }
}
