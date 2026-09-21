namespace Ofertownia.Offers;

public sealed record OfferRow
{
    public int Id { get; init; }
    public int EmployerId { get; init; }
    public required string Title { get; init; }
    public required string Description { get; init; }
    public required string City { get; init; }
    public required string Category { get; init; }
    public int? SalaryMin { get; init; }
    public int? SalaryMax { get; init; }
    public required string Status { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset UpdatedAt { get; init; }
    public DateTimeOffset? PublishedAt { get; init; }
    public DateTimeOffset? ExpiresAt { get; init; }
    public DateTimeOffset? ArchivedAt { get; init; }
}
