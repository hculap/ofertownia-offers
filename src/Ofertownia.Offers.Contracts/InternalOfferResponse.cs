namespace Ofertownia.Offers.Contracts;

public sealed record InternalOfferResponse
{
    public int Id { get; init; }
    public required string Title { get; init; }
    public int EmployerId { get; init; }
    public required string EmployerName { get; init; }
    public required string EmployerContactEmail { get; init; }
    public required string City { get; init; }
    public required string Category { get; init; }
    public required string Status { get; init; }
    public DateTimeOffset? PublishedAt { get; init; }
    public DateTimeOffset? ExpiresAt { get; init; }
    public bool AcceptsApplications { get; init; }
}
