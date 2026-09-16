namespace Ofertownia.Offers;

public static class OfferCategories
{
    public static readonly IReadOnlyList<string> All =
        ["it", "sprzedaz", "obsluga-klienta", "logistyka", "finanse", "marketing", "administracja"];

    public static bool IsKnown(string? code) => code is not null && All.Contains(code);

    public static string UnknownMessage => $"Nieznana kategoria. Dozwolone wartości: {string.Join(", ", All)}.";
}
