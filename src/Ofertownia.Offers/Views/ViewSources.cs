namespace Ofertownia.Offers.Views;

/// <summary>How a candidate got to an offer: from the list, from a keyword search or from a direct link.</summary>
public static class ViewSources
{
    public const string List = "list";
    public const string Search = "search";
    public const string Direct = "direct";

    public static readonly IReadOnlyList<string> All = [List, Search, Direct];

    public static bool IsKnown(string? source) => source is not null && All.Contains(source);

    public static string UnknownMessage => $"Nieznane źródło. Dozwolone wartości: {string.Join(", ", All)}.";
}
