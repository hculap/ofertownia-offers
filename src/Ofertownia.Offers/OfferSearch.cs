namespace Ofertownia.Offers;

/// <summary>Filters of the public offer list. <c>null</c> means "no filter".</summary>
public sealed record OfferSearch(string? Keyword, string? City, string? Category);
