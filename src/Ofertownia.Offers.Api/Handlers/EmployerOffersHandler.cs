using MassTransit;
using Ofertownia.Events;
using Ofertownia.Offers.Api.Http;
using Ofertownia.Offers.Contracts;

namespace Ofertownia.Offers.Api.Handlers;

public sealed class EmployerOffersHandler(
    OffersRepository offers,
    IPublishEndpoint publishEndpoint,
    TimeProvider time,
    ILogger<EmployerOffersHandler> logger)
{
    private const string OfferNotFound = "Nie znaleziono ogłoszenia.";
    private const string CannotEdit = "Ogłoszenie w tym statusie nie może być edytowane.";
    private const string CannotPublish = "Ogłoszenie w tym statusie nie może zostać opublikowane.";
    private const string CannotArchive = "Ogłoszenie w tym statusie nie może zostać zarchiwizowane.";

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
        logger.LogInformation("Offer {OfferId} created by employer {EmployerId}, user {UserId}",
            row.Id, employer.EmployerId, employer.UserId);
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
        if (updated is null)
        {
            return ApiProblems.Conflict(CannotEdit);
        }

        logger.LogInformation("Offer {OfferId} updated by employer {EmployerId}, user {UserId}",
            id, employer.EmployerId, employer.UserId);
        return TypedResults.Ok(ToDetails(updated));
    }

    public async Task<IResult> PublishAsync(DemoEmployer employer, int id, CancellationToken cancellationToken)
    {
        var current = await offers.FindForEmployerAsync(employer.EmployerId, id, cancellationToken);
        if (current is null)
        {
            return ApiProblems.NotFound(OfferNotFound);
        }

        if (!OfferRules.CanPublish(current.Status))
        {
            return ApiProblems.Conflict(CannotPublish);
        }

        var publishedAt = time.GetUtcNow();
        var published = await offers.PublishDraftAsync(
            employer.EmployerId, id, publishedAt, OfferRules.ExpiresAt(publishedAt), cancellationToken);
        if (published is null)
        {
            return ApiProblems.Conflict(CannotPublish);
        }

        await publishEndpoint.Publish(new OfferPublished
        {
            OfferId = published.Id,
            EmployerId = published.EmployerId,
            Title = published.Title,
            City = published.City,
            Category = published.Category,
            PublishedAt = published.PublishedAt!.Value,
            ExpiresAt = published.ExpiresAt!.Value,
        }, cancellationToken);

        logger.LogInformation("Offer {OfferId} published by employer {EmployerId}, user {UserId}, expires at {ExpiresAt:O}",
            id, employer.EmployerId, employer.UserId, published.ExpiresAt);
        return TypedResults.Ok(ToDetails(published));
    }

    public async Task<IResult> ArchiveAsync(DemoEmployer employer, int id, CancellationToken cancellationToken)
    {
        var current = await offers.FindForEmployerAsync(employer.EmployerId, id, cancellationToken);
        if (current is null)
        {
            return ApiProblems.NotFound(OfferNotFound);
        }

        if (!OfferRules.CanArchive(current.Status))
        {
            return ApiProblems.Conflict(CannotArchive);
        }

        var archived = await offers.ArchiveAsync(
            employer.EmployerId, id, current.Status, time.GetUtcNow(), cancellationToken);
        if (archived is null)
        {
            return ApiProblems.Conflict(CannotArchive);
        }

        logger.LogInformation("Offer {OfferId} archived by employer {EmployerId}, user {UserId}",
            id, employer.EmployerId, employer.UserId);
        return TypedResults.Ok(ToDetails(archived));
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
