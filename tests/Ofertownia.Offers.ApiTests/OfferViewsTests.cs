using System.Net;
using Ofertownia.Offers.ApiTests.Clients;
using Ofertownia.Offers.ApiTests.Infrastructure;

namespace Ofertownia.Offers.ApiTests;

public sealed class OfferViewsTests : ApiTestBase
{
    [SetUp]
    public async Task GivenEmployers()
    {
        await Employers.GivenEmployerAsync(1);
        await Employers.GivenEmployerAsync(2);
    }

    [TestCase("list")]
    [TestCase("search")]
    [TestCase("direct")]
    public async Task Recording_view_stores_source_and_time(string source)
    {
        var id = await Offers.GivenOfferAsync();

        var response = await Api.WithoutDemoUser().RecordViewAsync(id, source);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        Assert.That(await Offers.ViewsOfAsync(id), Is.EqualTo(new[] { (Time.GetUtcNow(), source) }));
    }

    [Test]
    public async Task Recording_view_of_expired_offer_is_allowed()
    {
        var id = await Offers.GivenOfferAsync(status: OfferStatus.Expired);

        var response = await Api.WithoutDemoUser().RecordViewAsync(id, "direct");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
    }

    [TestCase(OfferStatus.Draft)]
    [TestCase(OfferStatus.Archived)]
    public async Task Recording_view_returns_404_for_offer_that_is_not_public(string status)
    {
        var id = await Offers.GivenOfferAsync(status: status);

        var response = await Api.WithoutDemoUser().RecordViewAsync(id, "list");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That(await Offers.ViewsOfAsync(id), Is.Empty);
    }

    [TestCase("facebook")]
    [TestCase(null)]
    public async Task Recording_view_returns_400_for_unknown_source(string? source)
    {
        var id = await Offers.GivenOfferAsync();

        var response = await Api.WithoutDemoUser().RecordViewAsync(id, source);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        var problem = await response.ReadProblemAsync();
        Assert.That(problem.Errors, Does.ContainKey("source"));
    }
}
