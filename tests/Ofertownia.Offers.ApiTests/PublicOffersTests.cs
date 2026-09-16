using System.Net;
using System.Text.Json;
using Ofertownia.Offers.ApiTests.Clients;
using Ofertownia.Offers.ApiTests.Infrastructure;
using Ofertownia.Offers.Contracts;

namespace Ofertownia.Offers.ApiTests;

public sealed class PublicOffersTests : ApiTestBase
{
    [SetUp]
    public async Task GivenEmployer()
    {
        await Employers.GivenEmployerAsync(1, "Kotwica Software");
    }

    [Test]
    public async Task List_returns_only_published_offers_newest_first()
    {
        var older = await Offers.GivenOfferAsync(publishedAt: Time.GetUtcNow().AddDays(-3));
        var newer = await Offers.GivenOfferAsync(publishedAt: Time.GetUtcNow().AddDays(-1));
        await Offers.GivenOfferAsync(status: OfferStatus.Draft);
        await Offers.GivenOfferAsync(status: OfferStatus.Expired);
        await Offers.GivenOfferAsync(status: OfferStatus.Archived);

        var response = await Api.ListOffersAsync();

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var list = await response.ReadJsonAsync<OfferListResponse>();
        Assert.That(list.Items.Select(item => item.Id), Is.EqualTo(new[] { newer, older }));
    }

    [Test]
    public async Task List_orders_offers_published_at_the_same_time_by_id_descending()
    {
        var publishedAt = Time.GetUtcNow().AddHours(-5);
        var first = await Offers.GivenOfferAsync(publishedAt: publishedAt);
        var second = await Offers.GivenOfferAsync(publishedAt: publishedAt);

        var list = await (await Api.ListOffersAsync()).ReadJsonAsync<OfferListResponse>();

        Assert.That(list.Items.Select(item => item.Id), Is.EqualTo(new[] { second, first }));
    }

    [Test]
    public async Task List_item_contains_employer_name_salary_and_dates()
    {
        var publishedAt = Time.GetUtcNow().AddDays(-2);
        var id = await Offers.GivenOfferAsync(title: "Tester oprogramowania", city: "Gdańsk", category: "it",
            salaryMin: 9500, salaryMax: 12300, publishedAt: publishedAt);

        var list = await (await Api.ListOffersAsync()).ReadJsonAsync<OfferListResponse>();

        Assert.That(list.Items.Single(), Is.EqualTo(new OfferListItem
        {
            Id = id,
            Title = "Tester oprogramowania",
            EmployerId = 1,
            EmployerName = "Kotwica Software",
            City = "Gdańsk",
            Category = "it",
            SalaryMin = 9500,
            SalaryMax = 12300,
            PublishedAt = publishedAt,
            ExpiresAt = publishedAt.AddDays(30),
        }));
    }

    [Test]
    public async Task List_filters_by_keyword_in_title_or_description_ignoring_case()
    {
        var byTitle = await Offers.GivenOfferAsync(title: "Programista .NET");
        var byDescription = await Offers.GivenOfferAsync(title: "Tester oprogramowania",
            description: "Testy aplikacji w .NET i React.");
        await Offers.GivenOfferAsync(title: "Kierowca kat. C", description: "Trasy krajowe.");

        var list = await (await Api.ListOffersAsync(q: ".net")).ReadJsonAsync<OfferListResponse>();

        Assert.That(list.Items.Select(item => item.Id), Is.EquivalentTo(new[] { byTitle, byDescription }));
    }

    [Test]
    public async Task List_treats_wildcards_in_keyword_literally()
    {
        await Offers.GivenOfferAsync(title: "Specjalista ds. płac");
        var withPercent = await Offers.GivenOfferAsync(title: "Premia 10% rocznie");

        var list = await (await Api.ListOffersAsync(q: "10%")).ReadJsonAsync<OfferListResponse>();

        Assert.That(list.Items.Select(item => item.Id), Is.EqualTo(new[] { withPercent }));
    }

    [Test]
    public async Task List_filters_by_city_ignoring_case_of_polish_letters()
    {
        var lodz = await Offers.GivenOfferAsync(city: "Łódź");
        await Offers.GivenOfferAsync(city: "Warszawa");

        var list = await (await Api.ListOffersAsync(city: "łÓDŹ")).ReadJsonAsync<OfferListResponse>();

        Assert.That(list.Items.Select(item => item.Id), Is.EqualTo(new[] { lodz }));
    }

    [Test]
    public async Task List_filters_by_category_code()
    {
        var sales = await Offers.GivenOfferAsync(category: "sprzedaz");
        await Offers.GivenOfferAsync(category: "it");

        var list = await (await Api.ListOffersAsync(category: "sprzedaz")).ReadJsonAsync<OfferListResponse>();

        Assert.That(list.Items.Select(item => item.Id), Is.EqualTo(new[] { sales }));
    }

    [Test]
    public async Task List_ignores_empty_filters()
    {
        var id = await Offers.GivenOfferAsync();

        var list = await (await Api.ListOffersAsync(q: "", city: " ", category: "")).ReadJsonAsync<OfferListResponse>();

        Assert.That(list.Items.Select(item => item.Id), Is.EqualTo(new[] { id }));
    }

    [Test]
    public async Task List_returns_400_for_unknown_category()
    {
        var response = await Api.ListOffersAsync(category: "gastronomia");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        var problem = await response.ReadProblemAsync();
        Assert.That(problem.Title, Is.EqualTo("Nieprawidłowe dane"));
        Assert.That(problem.Errors, Does.ContainKey("category"));
    }

    [Test]
    public async Task Get_returns_published_offer_with_description_and_status()
    {
        var id = await Offers.GivenOfferAsync(description: "Praca w zespole produktowym.");

        var response = await Api.GetOfferAsync(id);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var offer = await response.ReadJsonAsync<OfferDetails>();
        Assert.That(offer.Description, Is.EqualTo("Praca w zespole produktowym."));
        Assert.That(offer.Status, Is.EqualTo("published"));
    }

    [Test]
    public async Task Get_returns_expired_offer_so_direct_links_keep_working()
    {
        var id = await Offers.GivenOfferAsync(status: OfferStatus.Expired);

        var response = await Api.GetOfferAsync(id);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var offer = await response.ReadJsonAsync<OfferDetails>();
        Assert.That(offer.Status, Is.EqualTo("expired"));
    }

    [TestCase(OfferStatus.Draft)]
    [TestCase(OfferStatus.Archived)]
    public async Task Get_returns_404_for_offer_that_is_not_public(string status)
    {
        var id = await Offers.GivenOfferAsync(status: status);

        var response = await Api.GetOfferAsync(id);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        var problem = await response.ReadProblemAsync();
        Assert.That(problem.Detail, Is.EqualTo("Nie znaleziono ogłoszenia."));
    }

    [Test]
    public async Task Get_returns_404_for_missing_offer()
    {
        var response = await Api.GetOfferAsync(999);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task Get_writes_missing_salary_as_null()
    {
        var id = await Offers.GivenOfferAsync(salaryMin: null, salaryMax: null);

        var json = await (await Api.GetOfferAsync(id)).Content.ReadAsStringAsync();

        using var document = JsonDocument.Parse(json);
        Assert.That(document.RootElement.GetProperty("salaryMin").ValueKind, Is.EqualTo(JsonValueKind.Null));
        Assert.That(document.RootElement.GetProperty("salaryMax").ValueKind, Is.EqualTo(JsonValueKind.Null));
    }
}
