using Ofertownia.Offers.Api.Handlers;
using Ofertownia.Offers.Api.Http;

namespace Ofertownia.Offers.Api.Endpoints;

public static class EmployerProfileEndpoints
{
    public static IEndpointRouteBuilder MapEmployerProfileEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/employer/profile",
                (DemoEmployer employer, EmployerProfileHandler handler, CancellationToken ct) =>
                    handler.GetAsync(employer, ct))
            .RequireDemoEmployer();

        return app;
    }
}
