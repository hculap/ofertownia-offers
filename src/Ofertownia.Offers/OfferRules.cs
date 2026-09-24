namespace Ofertownia.Offers;

public static class OfferRules
{
    public static bool CanEdit(string status) => status is OfferStatus.Draft or OfferStatus.Published;
}
