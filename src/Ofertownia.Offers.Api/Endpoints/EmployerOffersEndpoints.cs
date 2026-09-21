using Ofertownia.Offers.Api.Handlers;
using Ofertownia.Offers.Api.Http;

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

        return app;
    }
}
