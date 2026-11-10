using Ofertownia.Offers.Api.Handlers;
using Ofertownia.Offers.Api.Http;
using Ofertownia.Offers.Contracts;

namespace Ofertownia.Offers.Api.Endpoints;

public static class EmployerOffersEndpoints
{
    public static IEndpointRouteBuilder MapEmployerOffersEndpoints(this IEndpointRouteBuilder app)
    {
        var offers = app.MapGroup("/employer/offers").RequireDemoEmployer();

        offers.MapGet("/",
            (string? status, DemoEmployer employer, EmployerOffersHandler handler, CancellationToken ct) =>
                handler.ListAsync(employer, status, ct));

        offers.MapGet("/{id:int}",
            (int id, DemoEmployer employer, EmployerOffersHandler handler, CancellationToken ct) =>
                handler.GetAsync(employer, id, ct));

        offers.MapPost("/",
            (OfferRequest request, DemoEmployer employer, EmployerOffersHandler handler, CancellationToken ct) =>
                handler.CreateAsync(employer, request, ct));

        offers.MapPut("/{id:int}",
            (int id, OfferRequest request, DemoEmployer employer, EmployerOffersHandler handler, CancellationToken ct) =>
                handler.UpdateAsync(employer, id, request, ct));

        offers.MapPost("/{id:int}/publish",
            (int id, DemoEmployer employer, EmployerOffersHandler handler, CancellationToken ct) =>
                handler.PublishAsync(employer, id, ct));

        offers.MapPost("/{id:int}/archive",
            (int id, DemoEmployer employer, EmployerOffersHandler handler, CancellationToken ct) =>
                handler.ArchiveAsync(employer, id, ct));

        offers.MapGet("/{id:int}/views/daily",
            (int id, string? from, string? to, DemoEmployer employer, OfferViewsHandler handler, CancellationToken ct) =>
                handler.GetDailyAsync(employer, id, from, to, ct));

        return app;
    }
}
