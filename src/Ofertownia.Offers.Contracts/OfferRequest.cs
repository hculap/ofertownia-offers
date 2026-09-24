namespace Ofertownia.Offers.Contracts;

/// <summary>Body of creating and editing an offer. Fields are nullable so that validation can report them.</summary>
public sealed record OfferRequest
{
    public string? Title { get; init; }
    public string? Description { get; init; }
    public string? City { get; init; }
    public string? Category { get; init; }
    public int? SalaryMin { get; init; }
    public int? SalaryMax { get; init; }
}
