using System.Globalization;

namespace Ofertownia.Offers.Api.Http;

/// <summary>
/// Employer user taken from the demo headers. There is no login: the web layer sets the headers
/// and the service trusts them.
/// </summary>
public sealed record DemoEmployer(int EmployerId, int UserId)
{
    public const string EmployerIdHeader = "X-Demo-Employer-Id";
    public const string UserIdHeader = "X-Demo-User-Id";

    public static DemoEmployer? FromHeaders(IHeaderDictionary headers) =>
        TryReadId(headers, EmployerIdHeader, out var employerId) && TryReadId(headers, UserIdHeader, out var userId)
            ? new DemoEmployer(employerId, userId)
            : null;

    public static ValueTask<DemoEmployer?> BindAsync(HttpContext context) =>
        ValueTask.FromResult(FromHeaders(context.Request.Headers));

    private static bool TryReadId(IHeaderDictionary headers, string name, out int id) =>
        int.TryParse(headers[name], NumberStyles.None, CultureInfo.InvariantCulture, out id);
}

public static class DemoEmployerEndpointExtensions
{
    /// <summary>Returns 401 problem details when the employer demo headers are missing or not numeric.</summary>
    public static TBuilder RequireDemoEmployer<TBuilder>(this TBuilder builder)
        where TBuilder : IEndpointConventionBuilder =>
        builder.AddEndpointFilter(async (context, next) =>
        {
            if (DemoEmployer.FromHeaders(context.HttpContext.Request.Headers) is null)
            {
                return ApiProblems.MissingDemoUser(
                    $"Wymagane są nagłówki {DemoEmployer.EmployerIdHeader} i {DemoEmployer.UserIdHeader} z identyfikatorami liczbowymi.");
            }

            return await next(context);
        });
}
