using System.Globalization;
using Dapper;
using Microsoft.AspNetCore.Mvc.Testing;
using Ofertownia.Offers.ApiTests.Clients;
using Ofertownia.Offers.ApiTests.Infrastructure;
using Ofertownia.Offers.Contracts;

namespace Ofertownia.Offers.ApiTests;

public sealed class SeedLoaderTests : ApiTestBase
{
    private static readonly DateOnly DataDay = new(2026, 11, 20);

    private static string SeedDirectory => Path.Combine(TestContext.CurrentContext.TestDirectory, "seed");

    [Test]
    public async Task Seed_loads_demo_data_into_empty_database()
    {
        await using var seeded = WithSeed(DataDay.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        seeded.CreateClient();

        Assert.That(await CountAsync("employers"), Is.EqualTo(4));
        Assert.That(await CountAsync("employer_users"), Is.EqualTo(8));
        Assert.That(await CountAsync("offers"), Is.EqualTo(40));
        Assert.That(await CountAsync("offer_views"), Is.EqualTo(24985));
    }

    [Test]
    public async Task Seed_resolves_timestamps_against_data_day()
    {
        await using var seeded = WithSeed(DataDay.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        var api = new OffersApiClient(seeded.CreateClient());

        var offer = await (await api.GetEmployerOfferAsync(101)).ReadJsonAsync<EmployerOfferDetails>();

        Assert.That(offer.CreatedAt, Is.EqualTo(new DateTimeOffset(2026, 11, 1, 7, 23, 0, TimeSpan.Zero)));
        Assert.That(offer.PublishedAt, Is.EqualTo(new DateTimeOffset(2026, 11, 2, 10, 15, 0, TimeSpan.Zero)));
        Assert.That(offer.ExpiresAt, Is.EqualTo(new DateTimeOffset(2026, 12, 2, 10, 15, 0, TimeSpan.Zero)));
    }

    [Test]
    public async Task Seed_keeps_identity_of_new_offers_starting_at_1001()
    {
        await using var seeded = WithSeed(DataDay.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        var api = new OffersApiClient(seeded.CreateClient());

        var created = await (await api.CreateOfferAsync(new OfferRequest
        {
            Title = "Młodszy analityk danych",
            Description = "Raporty sprzedażowe i współpraca z działem finansów.",
            City = "Wrocław",
            Category = "finanse",
        })).ReadJsonAsync<EmployerOfferDetails>();

        Assert.That(created.Id, Is.EqualTo(1001));
    }

    [Test]
    public async Task Seed_is_skipped_when_database_is_not_empty()
    {
        await Employers.GivenEmployerAsync(1);
        await Offers.GivenOfferAsync();

        await using var seeded = WithSeed(DataDay.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        seeded.CreateClient();

        Assert.That(await CountAsync("offers"), Is.EqualTo(1));
        Assert.That(await CountAsync("offer_views"), Is.Zero);
    }

    [Test]
    public async Task Start_fails_when_seed_is_enabled_without_data_day()
    {
        await using var seeded = WithSeed(dataDay: null);

        Assert.That(() => seeded.CreateClient(), Throws.Exception.With.Message.Contains("Seed:DataDay"));
    }

    private WebApplicationFactory<Program> WithSeed(string? dataDay) =>
        Factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Seed:Enabled", "true");
            builder.UseSetting("Seed:Path", SeedDirectory);
            // Always set, so a Seed__DataDay variable from the shell cannot fill in a missing value.
            builder.UseSetting("Seed:DataDay", dataDay ?? "");
        });

    private async Task<long> CountAsync(string table)
    {
        await using var connection = await Database.OpenConnectionAsync();
        return await connection.ExecuteScalarAsync<long>($"select count(*) from {table}");
    }
}
