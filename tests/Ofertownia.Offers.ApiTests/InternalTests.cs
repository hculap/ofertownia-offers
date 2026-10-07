using System.Net;
using Ofertownia.Offers.ApiTests.Clients;
using Ofertownia.Offers.ApiTests.Infrastructure;
using Ofertownia.Offers.Contracts;

namespace Ofertownia.Offers.ApiTests;

public sealed class InternalTests : ApiTestBase
{
    [SetUp]
    public async Task GivenEmployers()
    {
        await Employers.GivenEmployerAsync(1, "Kotwica Software");
        await Employers.GivenEmployerAsync(2, "Szybki Kurier Północ");
    }

    [Test]
    public async Task Internal_offer_contains_employer_contact_and_accepts_applications_when_published()
    {
        var publishedAt = Time.GetUtcNow().AddDays(-2);
        var id = await Offers.GivenOfferAsync(title: "Programista .NET", city: "Warszawa", category: "it",
            publishedAt: publishedAt);

        var response = await Api.WithoutDemoUser().GetInternalOfferAsync(id);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var offer = await response.ReadJsonAsync<InternalOfferResponse>();
        Assert.That(offer, Is.EqualTo(new InternalOfferResponse
        {
            Id = id,
            Title = "Programista .NET",
            EmployerId = 1,
            EmployerName = "Kotwica Software",
            EmployerContactEmail = "kontakt@pracodawca1.example.test",
            City = "Warszawa",
            Category = "it",
            Status = "published",
            PublishedAt = publishedAt,
            ExpiresAt = publishedAt.AddDays(30),
            AcceptsApplications = true,
        }));
    }

    [TestCase(OfferStatus.Draft)]
    [TestCase(OfferStatus.Expired)]
    [TestCase(OfferStatus.Archived)]
    public async Task Internal_offer_is_returned_in_any_status_but_does_not_accept_applications(string status)
    {
        var id = await Offers.GivenOfferAsync(status: status);

        var offer = await (await Api.WithoutDemoUser().GetInternalOfferAsync(id)).ReadJsonAsync<InternalOfferResponse>();

        Assert.That(offer.Status, Is.EqualTo(status));
        Assert.That(offer.AcceptsApplications, Is.False);
    }

    [Test]
    public async Task Internal_offer_returns_404_for_missing_offer()
    {
        var response = await Api.WithoutDemoUser().GetInternalOfferAsync(999);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task Internal_employers_lists_employers_with_their_users()
    {
        var response = await Api.WithoutDemoUser().ListInternalEmployersAsync();

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var employers = await response.ReadJsonAsync<InternalEmployersResponse>();
        Assert.That(employers.Items.Select(e => (e.Id, e.Name)),
            Is.EqualTo(new[] { (1, "Kotwica Software"), (2, "Szybki Kurier Północ") }));
        Assert.That(employers.Items[1].Users.Select(u => (u.Id, u.DisplayName)),
            Is.EqualTo(new[] { (21, "Osoba 21"), (22, "Osoba 22") }));
    }
}
