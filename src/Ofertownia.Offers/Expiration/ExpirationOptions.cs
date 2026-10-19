namespace Ofertownia.Offers.Expiration;

public sealed class ExpirationOptions
{
    public const string SectionName = "Expiration";

    public int IntervalSeconds { get; init; } = 60;
}
