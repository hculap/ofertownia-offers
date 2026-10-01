using System.Net;
using Ofertownia.Events;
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

    [Test]
    public async Task Create_returns_201_with_draft_offer()
    {
        var response = await Api.CreateOfferAsync(ValidRequest());

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        var offer = await response.ReadJsonAsync<EmployerOfferDetails>();
        Assert.That(response.Headers.Location?.ToString(), Is.EqualTo($"/employer/offers/{offer.Id}"));
        Assert.That(offer, Is.EqualTo(new EmployerOfferDetails
        {
            Id = 1001,
            Title = "Specjalista ds. sprzedaży B2B",
            City = "Poznań",
            Category = "sprzedaz",
            SalaryMin = 7000,
            SalaryMax = 9500,
            Status = "draft",
            CreatedAt = Time.GetUtcNow(),
            PublishedAt = null,
            ExpiresAt = null,
            ArchivedAt = null,
            Description = "Obsługa klientów biznesowych w regionie.",
        }));
    }

    [Test]
    public async Task Create_returns_400_with_messages_for_invalid_fields()
    {
        var response = await Api.CreateOfferAsync(ValidRequest() with { Title = "Kurs", Category = "gastronomia" });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        var problem = await response.ReadProblemAsync();
        Assert.That(problem.Title, Is.EqualTo("Nieprawidłowe dane"));
        Assert.That(problem.Errors!["title"], Is.EqualTo(new[] { "Tytuł musi mieć od 5 do 120 znaków." }));
        Assert.That(problem.Errors, Does.ContainKey("category"));
    }

    [Test]
    public async Task Update_changes_content_and_keeps_publication_dates()
    {
        var publishedAt = Time.GetUtcNow().AddDays(-5);
        var id = await Offers.GivenOfferAsync(publishedAt: publishedAt);
        Time.Advance(TimeSpan.FromHours(1));

        var response = await Api.UpdateOfferAsync(id, ValidRequest() with { Title = "Starszy specjalista ds. sprzedaży" });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var offer = await response.ReadJsonAsync<EmployerOfferDetails>();
        Assert.That(offer.Title, Is.EqualTo("Starszy specjalista ds. sprzedaży"));
        Assert.That(offer.Status, Is.EqualTo("published"));
        Assert.That(offer.PublishedAt, Is.EqualTo(publishedAt));
        Assert.That(offer.ExpiresAt, Is.EqualTo(publishedAt.AddDays(30)));
    }

    [TestCase(OfferStatus.Expired)]
    [TestCase(OfferStatus.Archived)]
    public async Task Update_returns_409_for_offer_that_is_no_longer_editable(string status)
    {
        var id = await Offers.GivenOfferAsync(status: status);

        var response = await Api.UpdateOfferAsync(id, ValidRequest());

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        var problem = await response.ReadProblemAsync();
        Assert.That(problem.Title, Is.EqualTo("Konflikt"));
        Assert.That(problem.Detail, Is.EqualTo("Ogłoszenie w tym statusie nie może być edytowane."));
    }

    [Test]
    public async Task Update_returns_404_for_offer_of_another_employer()
    {
        var id = await Offers.GivenOfferAsync(employerId: 2, status: OfferStatus.Draft);

        var response = await Api.UpdateOfferAsync(id, ValidRequest());

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task Publish_sets_expiry_30_days_after_publication()
    {
        var id = await Offers.GivenOfferAsync(status: OfferStatus.Draft, title: "Kierownik sklepu", city: "Łódź",
            category: "sprzedaz");
        var now = Time.GetUtcNow();

        var response = await Api.PublishOfferAsync(id);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var offer = await response.ReadJsonAsync<EmployerOfferDetails>();
        Assert.That(offer.Status, Is.EqualTo("published"));
        Assert.That(offer.PublishedAt, Is.EqualTo(now));
        Assert.That(offer.ExpiresAt, Is.EqualTo(now.AddDays(30)));
    }

    [Test]
    public async Task Publish_announces_offer_with_OfferPublished_event()
    {
        var id = await Offers.GivenOfferAsync(status: OfferStatus.Draft, title: "Kierownik sklepu", city: "Łódź",
            category: "sprzedaz");
        var now = Time.GetUtcNow();

        await Api.PublishOfferAsync(id);

        Assert.That(await Harness.Published.Any<OfferPublished>(), Is.True);
        var message = Harness.Published.Select<OfferPublished>().Single().Context.Message;
        Assert.That(message, Is.EqualTo(new OfferPublished
        {
            OfferId = id,
            EmployerId = 1,
            Title = "Kierownik sklepu",
            City = "Łódź",
            Category = "sprzedaz",
            PublishedAt = now,
            ExpiresAt = now.AddDays(30),
        }));
    }

    [Test]
    public async Task Published_offer_appears_in_public_list()
    {
        var id = await Offers.GivenOfferAsync(status: OfferStatus.Draft);

        await Api.PublishOfferAsync(id);

        var list = await (await Api.ListOffersAsync()).ReadJsonAsync<OfferListResponse>();
        Assert.That(list.Items.Select(item => item.Id), Is.EqualTo(new[] { id }));
    }

    [TestCase(OfferStatus.Published)]
    [TestCase(OfferStatus.Expired)]
    [TestCase(OfferStatus.Archived)]
    public async Task Publish_returns_409_for_offer_that_is_not_a_draft(string status)
    {
        var id = await Offers.GivenOfferAsync(status: status);

        var response = await Api.PublishOfferAsync(id);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        var problem = await response.ReadProblemAsync();
        Assert.That(problem.Detail, Is.EqualTo("Ogłoszenie w tym statusie nie może zostać opublikowane."));
        Assert.That(await Harness.Published.Any<OfferPublished>(), Is.False);
    }

    [Test]
    public async Task Publish_returns_404_for_offer_of_another_employer()
    {
        var id = await Offers.GivenOfferAsync(employerId: 2, status: OfferStatus.Draft);

        var response = await Api.PublishOfferAsync(id);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [TestCase(OfferStatus.Published)]
    [TestCase(OfferStatus.Expired)]
    public async Task Archive_moves_offer_to_archived(string status)
    {
        var id = await Offers.GivenOfferAsync(status: status);

        var response = await Api.ArchiveOfferAsync(id);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var offer = await response.ReadJsonAsync<EmployerOfferDetails>();
        Assert.That(offer.Status, Is.EqualTo("archived"));
        Assert.That(offer.ArchivedAt, Is.EqualTo(Time.GetUtcNow()));
        Assert.That((await Api.GetOfferAsync(id)).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [TestCase(OfferStatus.Draft)]
    [TestCase(OfferStatus.Archived)]
    public async Task Archive_returns_409_for_draft_and_archived_offers(string status)
    {
        var id = await Offers.GivenOfferAsync(status: status);

        var response = await Api.ArchiveOfferAsync(id);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        var problem = await response.ReadProblemAsync();
        Assert.That(problem.Detail, Is.EqualTo("Ogłoszenie w tym statusie nie może zostać zarchiwizowane."));
    }

    [Test]
    public async Task Archive_returns_404_for_offer_of_another_employer()
    {
        var id = await Offers.GivenOfferAsync(employerId: 2);

        var response = await Api.ArchiveOfferAsync(id);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    private static OfferRequest ValidRequest() => new()
    {
        Title = "Specjalista ds. sprzedaży B2B",
        Description = "Obsługa klientów biznesowych w regionie.",
        City = "Poznań",
        Category = "sprzedaz",
        SalaryMin = 7000,
        SalaryMax = 9500,
    };
}
