namespace Ofertownia.Offers.Contracts;

public sealed record EmployerOfferListResponse
{
    public required IReadOnlyList<EmployerOfferItem> Items { get; init; }
}

public sealed record EmployerOfferItem
{
    public int Id { get; init; }
    public required string Title { get; init; }
    public required string City { get; init; }
    public required string Category { get; init; }
    public int? SalaryMin { get; init; }
    public int? SalaryMax { get; init; }
    public required string Status { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? PublishedAt { get; init; }
    public DateTimeOffset? ExpiresAt { get; init; }
    public DateTimeOffset? ArchivedAt { get; init; }
}
