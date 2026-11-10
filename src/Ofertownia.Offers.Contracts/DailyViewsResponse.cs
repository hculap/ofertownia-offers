namespace Ofertownia.Offers.Contracts;

public sealed record DailyViewsResponse
{
    public int OfferId { get; init; }
    public DateOnly? From { get; init; }
    public DateOnly? To { get; init; }
    public required IReadOnlyList<DailyViewsDay> Days { get; init; }
}

public sealed record DailyViewsDay
{
    public DateOnly Date { get; init; }
    public int Views { get; init; }
}
