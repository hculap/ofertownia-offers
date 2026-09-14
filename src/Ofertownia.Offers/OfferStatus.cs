namespace Ofertownia.Offers;

public static class OfferStatus
{
    public const string Draft = "draft";
    public const string Published = "published";
    public const string Expired = "expired";
    public const string Archived = "archived";

    public static readonly IReadOnlyList<string> All = [Draft, Published, Expired, Archived];
}
