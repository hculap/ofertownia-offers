namespace Ofertownia.Offers.UnitTests;

public sealed class OfferRulesTests
{
    [TestCase(OfferStatus.Draft, true)]
    [TestCase(OfferStatus.Published, true)]
    [TestCase(OfferStatus.Expired, false)]
    [TestCase(OfferStatus.Archived, false)]
    public void Only_draft_and_published_offers_can_be_edited(string status, bool expected)
    {
        Assert.That(OfferRules.CanEdit(status), Is.EqualTo(expected));
    }
}
