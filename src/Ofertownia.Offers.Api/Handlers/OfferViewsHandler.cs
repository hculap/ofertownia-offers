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
}
