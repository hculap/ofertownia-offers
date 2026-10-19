using MassTransit;
using Microsoft.Extensions.Logging;
using Ofertownia.Events;

namespace Ofertownia.Offers.Expiration;

public sealed class OfferExpiration(
    OffersRepository offers,
    IPublishEndpoint publishEndpoint,
    TimeProvider time,
    ILogger<OfferExpiration> logger)
{
    /// <summary>Marks published offers past their expiry date as expired and announces each of them.</summary>
    public async Task<int> ExpireDueOffersAsync(CancellationToken cancellationToken)
    {
        var expired = await offers.ExpireDueAsync(time.GetUtcNow(), cancellationToken);

        foreach (var offer in expired)
        {
            await publishEndpoint.Publish(new OfferExpired
            {
                OfferId = offer.Id,
                EmployerId = offer.EmployerId,
                ExpiredAt = offer.ExpiresAt,
            }, cancellationToken);
        }

        if (expired.Count > 0)
        {
            logger.LogInformation("Expired {Count} offers: {OfferIds}", expired.Count, expired.Select(offer => offer.Id));
        }

        return expired.Count;
    }
}
