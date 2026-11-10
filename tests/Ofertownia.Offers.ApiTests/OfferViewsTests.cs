using System.Net;
using Ofertownia.Offers.ApiTests.Clients;
using Ofertownia.Offers.ApiTests.Infrastructure;
using Ofertownia.Offers.Contracts;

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

    [Test]
    public async Task Daily_views_list_every_day_from_publication_until_today_including_days_without_views()
    {
        var today = DateOnly.FromDateTime(Time.GetUtcNow().UtcDateTime);
        var publishedAt = At(today.AddDays(-3), 10, 0);
        var id = await Offers.GivenOfferAsync(publishedAt: publishedAt);
        await Offers.GivenViewsAsync(id,
            (At(today.AddDays(-3), 11, 0), "list"),
            (At(today.AddDays(-3), 12, 30), "search"),
            (At(today.AddDays(-1), 9, 15), "direct"));

        var response = await Api.GetDailyViewsAsync(id);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var daily = await response.ReadJsonAsync<DailyViewsResponse>();
        Assert.That(daily.OfferId, Is.EqualTo(id));
        Assert.That(daily.From, Is.EqualTo(today.AddDays(-3)));
        Assert.That(daily.To, Is.EqualTo(today));
        Assert.That(daily.Days.Select(day => (day.Date, day.Views)), Is.EqualTo(new[]
        {
            (today.AddDays(-3), 2),
            (today.AddDays(-2), 0),
            (today.AddDays(-1), 1),
            (today, 0),
        }));
    }

    [Test]
    public async Task Daily_views_are_grouped_by_utc_date_within_the_given_range()
    {
        var id = await Offers.GivenOfferAsync(publishedAt: At(new DateOnly(2026, 11, 1), 8, 0));
        await Offers.GivenViewsAsync(id,
            (At(new DateOnly(2026, 11, 9), 23, 59), "list"),
            (At(new DateOnly(2026, 11, 10), 0, 0), "list"),
            (At(new DateOnly(2026, 11, 11), 23, 59), "search"),
            (At(new DateOnly(2026, 11, 12), 0, 0), "direct"));

        var daily = await (await Api.GetDailyViewsAsync(id, from: "2026-11-10", to: "2026-11-11"))
            .ReadJsonAsync<DailyViewsResponse>();

        Assert.That(daily.Days.Select(day => (day.Date, day.Views)), Is.EqualTo(new[]
        {
            (new DateOnly(2026, 11, 10), 1),
            (new DateOnly(2026, 11, 11), 1),
        }));
    }

    [Test]
    public async Task Daily_views_write_dates_without_time()
    {
        var id = await Offers.GivenOfferAsync();

        var json = await (await Api.GetDailyViewsAsync(id, from: "2026-11-18", to: "2026-11-18")).Content.ReadAsStringAsync();

        Assert.That(json, Is.EqualTo(
            $$"""{"offerId":{{id}},"from":"2026-11-18","to":"2026-11-18","days":[{"date":"2026-11-18","views":0}]}"""));
    }

    [Test]
    public async Task Daily_views_of_never_published_draft_are_empty()
    {
        var id = await Offers.GivenOfferAsync(status: OfferStatus.Draft);

        var daily = await (await Api.GetDailyViewsAsync(id)).ReadJsonAsync<DailyViewsResponse>();

        Assert.That(daily.From, Is.Null);
        Assert.That(daily.To, Is.Null);
        Assert.That(daily.Days, Is.Empty);
    }

    [TestCase("2026-11-10", "2026-11-09")]
    [TestCase("2025-11-01", "2026-11-02")]
    [TestCase("10.11.2026", null)]
    public async Task Daily_views_return_400_for_invalid_range(string from, string? to)
    {
        var id = await Offers.GivenOfferAsync();

        var response = await Api.GetDailyViewsAsync(id, from, to);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        var problem = await response.ReadProblemAsync();
        Assert.That(problem.Title, Is.EqualTo("Nieprawidłowe dane"));
        Assert.That(problem.Errors, Does.ContainKey("from"));
    }

    [Test]
    public async Task Daily_views_return_404_for_offer_of_another_employer()
    {
        var id = await Offers.GivenOfferAsync(employerId: 2);

        var response = await Api.GetDailyViewsAsync(id);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    private static DateTimeOffset At(DateOnly day, int hour, int minute) =>
        new(day.ToDateTime(new TimeOnly(hour, minute)), TimeSpan.Zero);
}
