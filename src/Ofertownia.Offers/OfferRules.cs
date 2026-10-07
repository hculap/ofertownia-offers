namespace Ofertownia.Offers;

public static class OfferRules
{
    public static readonly TimeSpan PublicationPeriod = TimeSpan.FromDays(30);

    public static DateTimeOffset ExpiresAt(DateTimeOffset publishedAt) => publishedAt + PublicationPeriod;

    public static bool CanEdit(string status) => status is OfferStatus.Draft or OfferStatus.Published;

    public static bool CanPublish(string status) => status == OfferStatus.Draft;

    public static bool AcceptsApplications(string status) => status == OfferStatus.Published;

    public static bool CanArchive(string status) => status is OfferStatus.Published or OfferStatus.Expired;
}
