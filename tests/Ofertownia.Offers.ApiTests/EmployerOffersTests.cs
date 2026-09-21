using System.Net;
using Ofertownia.Offers.ApiTests.Clients;
using Ofertownia.Offers.ApiTests.Infrastructure;
using Ofertownia.Offers.Contracts;

namespace Ofertownia.Offers.ApiTests;

public sealed class EmployerOffersTests : ApiTestBase
{
    [SetUp]
    public async Task GivenEmployers()
    {
        await Employers.GivenEmployerAsync(1);
        await Employers.GivenEmployerAsync(2);
    }

    [Test]
    public async Task List_returns_offers_of_header_employer_in_any_status_newest_first()
    {
        var now = Time.GetUtcNow();
        var expired = await Offers.GivenOfferAsync(status: OfferStatus.Expired, publishedAt: now.AddDays(-40));
        var published = await Offers.GivenOfferAsync(publishedAt: now.AddDays(-3));
        var draft = await Offers.GivenOfferAsync(status: OfferStatus.Draft);
        await Offers.GivenOfferAsync(employerId: 2);

        var response = await Api.ListEmployerOffersAsync();

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var list = await response.ReadJsonAsync<EmployerOfferListResponse>();
        Assert.That(list.Items.Select(item => item.Id), Is.EqualTo(new[] { draft, published, expired }));
    }

    [Test]
    public async Task List_filters_by_status()
    {
        await Offers.GivenOfferAsync();
        var draft = await Offers.GivenOfferAsync(status: OfferStatus.Draft);

        var list = await (await Api.ListEmployerOffersAsync("draft")).ReadJsonAsync<EmployerOfferListResponse>();

        Assert.That(list.Items.Select(item => item.Id), Is.EqualTo(new[] { draft }));
        Assert.That(list.Items.Single().PublishedAt, Is.Null);
    }

    [Test]
    public async Task List_returns_400_for_unknown_status()
    {
        var response = await Api.ListEmployerOffersAsync("deleted");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        var problem = await response.ReadProblemAsync();
        Assert.That(problem.Errors, Does.ContainKey("status"));
    }

    [Test]
    public async Task Get_returns_offer_with_description()
    {
        var id = await Offers.GivenOfferAsync(status: OfferStatus.Archived, description: "Opis stanowiska.");

        var response = await Api.GetEmployerOfferAsync(id);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var offer = await response.ReadJsonAsync<EmployerOfferDetails>();
        Assert.That(offer.Description, Is.EqualTo("Opis stanowiska."));
        Assert.That(offer.Status, Is.EqualTo("archived"));
        Assert.That(offer.ArchivedAt, Is.Not.Null);
    }

    [Test]
    public async Task Get_returns_404_for_offer_of_another_employer()
    {
        var id = await Offers.GivenOfferAsync(employerId: 2);

        var response = await Api.GetEmployerOfferAsync(id);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        var problem = await response.ReadProblemAsync();
        Assert.That(problem.Detail, Is.EqualTo("Nie znaleziono ogłoszenia."));
    }
}
