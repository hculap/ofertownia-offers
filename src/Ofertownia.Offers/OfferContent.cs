namespace Ofertownia.Offers;

/// <summary>Validated and trimmed offer fields that the employer can edit.</summary>
public sealed record OfferContent(
    string Title,
    string Description,
    string City,
    string Category,
    int? SalaryMin,
    int? SalaryMax);
