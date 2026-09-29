namespace Ofertownia.Events;

public sealed record OfferPublished
{
    public int OfferId { get; init; }
    public int EmployerId { get; init; }
    public required string Title { get; init; }
    public required string City { get; init; }
    public required string Category { get; init; }
    public DateTimeOffset PublishedAt { get; init; }
    public DateTimeOffset ExpiresAt { get; init; }
}
