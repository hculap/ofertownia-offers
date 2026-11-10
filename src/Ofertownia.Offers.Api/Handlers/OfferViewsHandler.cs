using System.Globalization;
using Ofertownia.Offers.Api.Http;
using Ofertownia.Offers.Contracts;
using Ofertownia.Offers.Views;

namespace Ofertownia.Offers.Api.Handlers;

public sealed class OfferViewsHandler(OffersRepository offers, OfferViewsRepository views, TimeProvider time)
{
    private const string OfferNotFound = "Nie znaleziono ogłoszenia.";

    public async Task<IResult> RecordAsync(int offerId, RecordViewRequest request, CancellationToken cancellationToken)
    {
        if (!ViewSources.IsKnown(request.Source))
        {
            return ApiProblems.Validation(ValidationErrors.For("source", ViewSources.UnknownMessage));
        }

        if (await offers.FindPublicAsync(offerId, cancellationToken) is null)
        {
            return ApiProblems.NotFound(OfferNotFound);
        }

        await views.InsertAsync(offerId, time.GetUtcNow(), request.Source!, cancellationToken);
        return TypedResults.NoContent();
    }

    public async Task<IResult> GetDailyAsync(
        DemoEmployer employer, int offerId, string? from, string? to, CancellationToken cancellationToken)
    {
        var errors = new ValidationErrors();
        var fromDate = ParseDate("from", from, errors);
        var toDate = ParseDate("to", to, errors);
        if (!errors.IsEmpty)
        {
            return ApiProblems.Validation(errors);
        }

        var offer = await offers.FindForEmployerAsync(employer.EmployerId, offerId, cancellationToken);
        if (offer is null)
        {
            return ApiProblems.NotFound(OfferNotFound);
        }

        fromDate ??= offer.PublishedAt is { } publishedAt ? DateOnly.FromDateTime(publishedAt.UtcDateTime) : null;
        if (fromDate is null)
        {
            return TypedResults.Ok(new DailyViewsResponse { OfferId = offerId, From = null, To = null, Days = [] });
        }

        toDate ??= DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);
        if (DailyViews.ValidateRange(fromDate.Value, toDate.Value) is { } rangeError)
        {
            return ApiProblems.Validation(ValidationErrors.For("from", rangeError));
        }

        var viewsPerDay = await views.CountPerDayAsync(offerId, fromDate.Value, toDate.Value, cancellationToken);
        return TypedResults.Ok(new DailyViewsResponse
        {
            OfferId = offerId,
            From = fromDate,
            To = toDate,
            Days = DailyViews.Fill(fromDate.Value, toDate.Value, viewsPerDay)
                .Select(day => new DailyViewsDay { Date = day.Date, Views = day.Views })
                .ToList(),
        });
    }

    private static DateOnly? ParseDate(string field, string? value, ValidationErrors errors)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        if (DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
        {
            return date;
        }

        errors.Add(field, "Nieprawidłowa data. Oczekiwany format: rrrr-mm-dd.");
        return null;
    }
}
