using Ofertownia.Offers.Api.Http;
using Ofertownia.Offers.Contracts;

namespace Ofertownia.Offers.Api.Handlers;

public sealed class OffersHandler(OffersRepository offers)
{
    public async Task<IResult> ListAsync(string? q, string? city, string? category, CancellationToken cancellationToken)
    {
        var search = new OfferSearch(EmptyToNull(q), EmptyToNull(city), EmptyToNull(category));
        if (search.Category is not null && !OfferCategories.IsKnown(search.Category))
        {
            return ApiProblems.Validation(ValidationErrors.For("category", OfferCategories.UnknownMessage));
        }

        var rows = await offers.ListPublishedAsync(search, cancellationToken);
        return TypedResults.Ok(new OfferListResponse { Items = rows.Select(ToListItem).ToList() });
    }

    public async Task<IResult> GetAsync(int id, CancellationToken cancellationToken)
    {
        var row = await offers.FindPublicAsync(id, cancellationToken);
        if (row is null)
        {
            return ApiProblems.NotFound("Nie znaleziono ogłoszenia.");
        }

        return TypedResults.Ok(new OfferDetails
        {
            Id = row.Id,
            Title = row.Title,
            EmployerId = row.EmployerId,
            EmployerName = row.EmployerName,
            City = row.City,
            Category = row.Category,
            SalaryMin = row.SalaryMin,
            SalaryMax = row.SalaryMax,
            PublishedAt = row.PublishedAt,
            ExpiresAt = row.ExpiresAt,
            Description = row.Description,
            Status = row.Status,
        });
    }

    private static string? EmptyToNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static OfferListItem ToListItem(PublicOfferRow row) => new()
    {
        Id = row.Id,
        Title = row.Title,
        EmployerId = row.EmployerId,
        EmployerName = row.EmployerName,
        City = row.City,
        Category = row.Category,
        SalaryMin = row.SalaryMin,
        SalaryMax = row.SalaryMax,
        PublishedAt = row.PublishedAt,
        ExpiresAt = row.ExpiresAt,
    };
}
