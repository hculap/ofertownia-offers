using Ofertownia.Offers.Api.Http;
using Ofertownia.Offers.Contracts;

namespace Ofertownia.Offers.Api.Handlers;

public sealed class EmployerOffersHandler(OffersRepository offers)
{
    private const string OfferNotFound = "Nie znaleziono ogłoszenia.";

    public async Task<IResult> ListAsync(DemoEmployer employer, string? status, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrEmpty(status) && !OfferStatus.All.Contains(status))
        {
            return ApiProblems.Validation(ValidationErrors.For("status",
                $"Nieznany status ogłoszenia. Dozwolone wartości: {string.Join(", ", OfferStatus.All)}."));
        }

        var rows = await offers.ListForEmployerAsync(employer.EmployerId, NullIfEmpty(status), cancellationToken);
        return TypedResults.Ok(new EmployerOfferListResponse { Items = rows.Select(ToItem).ToList() });
    }

    public async Task<IResult> GetAsync(DemoEmployer employer, int id, CancellationToken cancellationToken)
    {
        var row = await offers.FindForEmployerAsync(employer.EmployerId, id, cancellationToken);
        return row is null ? ApiProblems.NotFound(OfferNotFound) : TypedResults.Ok(ToDetails(row));
    }

    private static string? NullIfEmpty(string? value) => string.IsNullOrEmpty(value) ? null : value;

    private static EmployerOfferItem ToItem(OfferRow row) => new()
    {
        Id = row.Id,
        Title = row.Title,
        City = row.City,
        Category = row.Category,
        SalaryMin = row.SalaryMin,
        SalaryMax = row.SalaryMax,
        Status = row.Status,
        CreatedAt = row.CreatedAt,
        PublishedAt = row.PublishedAt,
        ExpiresAt = row.ExpiresAt,
        ArchivedAt = row.ArchivedAt,
    };

    private static EmployerOfferDetails ToDetails(OfferRow row) => new()
    {
        Id = row.Id,
        Title = row.Title,
        City = row.City,
        Category = row.Category,
        SalaryMin = row.SalaryMin,
        SalaryMax = row.SalaryMax,
        Status = row.Status,
        CreatedAt = row.CreatedAt,
        PublishedAt = row.PublishedAt,
        ExpiresAt = row.ExpiresAt,
        ArchivedAt = row.ArchivedAt,
        Description = row.Description,
    };
}
