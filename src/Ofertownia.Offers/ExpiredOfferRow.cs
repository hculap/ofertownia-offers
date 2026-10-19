namespace Ofertownia.Offers;

public sealed record ExpiredOfferRow
{
    public int Id { get; init; }
    public int EmployerId { get; init; }
    public DateTimeOffset ExpiresAt { get; init; }
}
