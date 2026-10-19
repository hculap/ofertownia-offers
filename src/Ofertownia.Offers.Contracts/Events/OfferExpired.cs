namespace Ofertownia.Events;

public sealed record OfferExpired
{
    public int OfferId { get; init; }
    public int EmployerId { get; init; }
    public DateTimeOffset ExpiredAt { get; init; }
}
