using Ofertownia.Offers.Api.Http;
using Ofertownia.Offers.Contracts;

namespace Ofertownia.Offers.Api.Handlers;

public sealed class OffersHandler(OffersRepository offers)
{
    public async Task<IResult> ListAsync(CancellationToken cancellationToken)
    {
        var rows = await offers.ListPublishedAsync(cancellationToken);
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
