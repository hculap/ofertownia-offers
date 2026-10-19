using Microsoft.Extensions.DependencyInjection;
using Ofertownia.Events;
using Ofertownia.Offers.ApiTests.Clients;
using Ofertownia.Offers.ApiTests.Infrastructure;
using Ofertownia.Offers.Contracts;
using Ofertownia.Offers.Expiration;

namespace Ofertownia.Offers.ApiTests;

public sealed class OfferExpirationTests : ApiTestBase
{
    [SetUp]
    public async Task GivenEmployer()
    {
        await Employers.GivenEmployerAsync(1);
    }

    [Test]
    public async Task Expiration_marks_due_published_offers_as_expired_and_publishes_OfferExpired()
    {
        var now = Time.GetUtcNow();
        var dueNow = await Offers.GivenOfferAsync(publishedAt: now.AddDays(-30));
        var overdue = await Offers.GivenOfferAsync(publishedAt: now.AddDays(-31));
        var notDue = await Offers.GivenOfferAsync(publishedAt: now.AddDays(-29));

        var expiredCount = await ExpireDueOffersAsync();

        Assert.That(expiredCount, Is.EqualTo(2));
        Assert.That(await StatusOfAsync(dueNow), Is.EqualTo("expired"));
        Assert.That(await StatusOfAsync(overdue), Is.EqualTo("expired"));
        Assert.That(await StatusOfAsync(notDue), Is.EqualTo("published"));
        Assert.That(PublishedExpiredEvents(), Is.EquivalentTo(new[]
        {
            new OfferExpired { OfferId = dueNow, EmployerId = 1, ExpiredAt = now },
            new OfferExpired { OfferId = overdue, EmployerId = 1, ExpiredAt = now.AddDays(-1) },
        }));
    }

    [TestCase(OfferStatus.Draft)]
    [TestCase(OfferStatus.Expired)]
    [TestCase(OfferStatus.Archived)]
    public async Task Expiration_ignores_offers_that_are_not_published(string status)
    {
        var id = await Offers.GivenOfferAsync(status: status);

        var expiredCount = await ExpireDueOffersAsync();

        Assert.That(expiredCount, Is.Zero);
        Assert.That(await StatusOfAsync(id), Is.EqualTo(status));
        Assert.That(PublishedExpiredEvents(), Is.Empty);
    }

    [Test]
    public async Task Expired_offer_leaves_public_list_but_is_still_reachable_by_link()
    {
        var id = await Offers.GivenOfferAsync(publishedAt: Time.GetUtcNow().AddDays(-30));

        await ExpireDueOffersAsync();

        var list = await (await Api.ListOffersAsync()).ReadJsonAsync<OfferListResponse>();
        Assert.That(list.Items, Is.Empty);
        var offer = await (await Api.GetOfferAsync(id)).ReadJsonAsync<OfferDetails>();
        Assert.That(offer.Status, Is.EqualTo("expired"));
    }

    [Test]
    public async Task Expiration_job_runs_right_after_start_and_then_every_interval()
    {
        var now = Time.GetUtcNow();
        var dueAtStart = await Offers.GivenOfferAsync(publishedAt: now.AddDays(-31));
        var dueWithinMinute = await Offers.GivenOfferAsync(publishedAt: now.AddDays(-30).AddSeconds(30));
        using var job = ActivatorUtilities.CreateInstance<OfferExpirationJob>(Factory.Services);

        await job.StartAsync(CancellationToken.None);
        await WaitForExpiredEventAsync(dueAtStart);
        Assert.That(PublishedExpiredEvents().Select(e => e.OfferId), Is.EqualTo(new[] { dueAtStart }));

        Time.Advance(TimeSpan.FromSeconds(60));
        await WaitForExpiredEventAsync(dueWithinMinute);

        await job.StopAsync(CancellationToken.None);
    }

    private async Task<int> ExpireDueOffersAsync()
    {
        await using var scope = Factory.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<OfferExpiration>().ExpireDueOffersAsync(CancellationToken.None);
    }

    private async Task<string> StatusOfAsync(int id) =>
        (await (await Api.GetInternalOfferAsync(id)).ReadJsonAsync<InternalOfferResponse>()).Status;

    private List<OfferExpired> PublishedExpiredEvents() =>
        Harness.Published.Select<OfferExpired>().Select(message => message.Context.Message).ToList();

    private async Task WaitForExpiredEventAsync(int offerId)
    {
        var deadline = DateTime.UtcNow.AddSeconds(10);
        while (PublishedExpiredEvents().All(e => e.OfferId != offerId))
        {
            Assert.That(DateTime.UtcNow, Is.LessThan(deadline), $"OfferExpired for offer {offerId} was not published.");
            await Task.Delay(50);
        }
    }
}
