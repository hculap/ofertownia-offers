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

    [Test]
    public void Offer_expires_30_days_after_publication()
    {
        var publishedAt = new DateTimeOffset(2026, 10, 30, 9, 15, 0, TimeSpan.Zero);

        Assert.That(OfferRules.ExpiresAt(publishedAt), Is.EqualTo(new DateTimeOffset(2026, 11, 29, 9, 15, 0, TimeSpan.Zero)));
    }

    [TestCase(OfferStatus.Draft, true)]
    [TestCase(OfferStatus.Published, false)]
    [TestCase(OfferStatus.Expired, false)]
    [TestCase(OfferStatus.Archived, false)]
    public void Only_draft_offers_can_be_published(string status, bool expected)
    {
        Assert.That(OfferRules.CanPublish(status), Is.EqualTo(expected));
    }

    [TestCase(OfferStatus.Draft, false)]
    [TestCase(OfferStatus.Published, true)]
    [TestCase(OfferStatus.Expired, true)]
    [TestCase(OfferStatus.Archived, false)]
    public void Published_and_expired_offers_can_be_archived(string status, bool expected)
    {
        Assert.That(OfferRules.CanArchive(status), Is.EqualTo(expected));
    }

    [TestCase(OfferStatus.Draft, false)]
    [TestCase(OfferStatus.Published, true)]
    [TestCase(OfferStatus.Expired, false)]
    [TestCase(OfferStatus.Archived, false)]
    public void Only_published_offers_accept_applications(string status, bool expected)
    {
        Assert.That(OfferRules.AcceptsApplications(status), Is.EqualTo(expected));
    }
}
