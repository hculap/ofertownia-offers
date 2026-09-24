using Ofertownia.Offers.Api.Http;
using Ofertownia.Offers.Contracts;

namespace Ofertownia.Offers.Api.Handlers;

public sealed class EmployerOffersHandler(OffersRepository offers, TimeProvider time)
{
    private const string OfferNotFound = "Nie znaleziono ogłoszenia.";
    private const string CannotEdit = "Ogłoszenie w tym statusie nie może być edytowane.";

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

    public async Task<IResult> CreateAsync(DemoEmployer employer, OfferRequest request, CancellationToken cancellationToken)
    {
        if (!OfferValidator.TryValidate(request, out var content, out var errors))
        {
            return ApiProblems.Validation(errors);
        }

        var row = await offers.InsertDraftAsync(employer.EmployerId, content, time.GetUtcNow(), cancellationToken);
        return TypedResults.Created($"/employer/offers/{row.Id}", ToDetails(row));
    }

    public async Task<IResult> UpdateAsync(
        DemoEmployer employer, int id, OfferRequest request, CancellationToken cancellationToken)
    {
        if (!OfferValidator.TryValidate(request, out var content, out var errors))
        {
            return ApiProblems.Validation(errors);
        }

        var current = await offers.FindForEmployerAsync(employer.EmployerId, id, cancellationToken);
        if (current is null)
        {
            return ApiProblems.NotFound(OfferNotFound);
        }

        if (!OfferRules.CanEdit(current.Status))
        {
            return ApiProblems.Conflict(CannotEdit);
        }

        var updated = await offers.UpdateContentAsync(
            employer.EmployerId, id, current.Status, content, time.GetUtcNow(), cancellationToken);
        return updated is null ? ApiProblems.Conflict(CannotEdit) : TypedResults.Ok(ToDetails(updated));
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
