namespace Ofertownia.Offers.Contracts;

public sealed record OfferListResponse
{
    public required IReadOnlyList<OfferListItem> Items { get; init; }
}

public sealed record OfferListItem
{
    public int Id { get; init; }
    public required string Title { get; init; }
    public int EmployerId { get; init; }
    public required string EmployerName { get; init; }
    public required string City { get; init; }
    public required string Category { get; init; }
    public int? SalaryMin { get; init; }
    public int? SalaryMax { get; init; }
    public DateTimeOffset PublishedAt { get; init; }
    public DateTimeOffset ExpiresAt { get; init; }
}
