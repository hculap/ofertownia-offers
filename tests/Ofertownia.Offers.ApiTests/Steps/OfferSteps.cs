using Dapper;
using Npgsql;

namespace Ofertownia.Offers.ApiTests.Steps;

public sealed class OfferSteps(NpgsqlDataSource database, TimeProvider time)
{
    private static readonly TimeSpan PublicationPeriod = TimeSpan.FromDays(30);

    /// <summary>
    /// Inserts an offer directly into the database. Dates that are not given are derived from the
    /// status and the current (fake) time, e.g. an expired offer was published 40 days ago.
    /// </summary>
    public async Task<int> GivenOfferAsync(
        int employerId = 1,
        string status = OfferStatus.Published,
        string title = "Programista .NET",
        string description = "Szukamy osoby do zespołu produktowego.",
        string city = "Warszawa",
        string category = "it",
        int? salaryMin = 9000,
        int? salaryMax = 12000,
        DateTimeOffset? publishedAt = null)
    {
        var now = time.GetUtcNow();
        if (status != OfferStatus.Draft)
        {
            publishedAt ??= status switch
            {
                OfferStatus.Expired => now.AddDays(-40),
                OfferStatus.Archived => now.AddDays(-60),
                _ => now.AddDays(-1),
            };
        }

        var createdAt = (publishedAt ?? now).AddDays(-1);
        DateTimeOffset? archivedAt = status == OfferStatus.Archived ? now.AddDays(-1) : null;

        await using var connection = await database.OpenConnectionAsync();
        return await connection.ExecuteScalarAsync<int>(
            """
            insert into offers (employer_id, title, description, city, category, salary_min, salary_max, status,
                                created_at, updated_at, published_at, expires_at, archived_at)
            values (@employerId, @title, @description, @city, @category, @salaryMin, @salaryMax, @status,
                    @createdAt, @createdAt, @publishedAt, @expiresAt, @archivedAt)
            returning id
            """,
            new
            {
                employerId, title, description, city, category, salaryMin, salaryMax, status,
                createdAt, publishedAt, expiresAt = publishedAt + PublicationPeriod, archivedAt,
            });
    }

    public async Task GivenViewsAsync(int offerId, params (DateTimeOffset ViewedAt, string Source)[] views)
    {
        await using var connection = await database.OpenConnectionAsync();
        await connection.ExecuteAsync(
            "insert into offer_views (offer_id, viewed_at, source) values (@offerId, @viewedAt, @source)",
            views.Select(view => new { offerId, viewedAt = view.ViewedAt, source = view.Source }));
    }

    public async Task<IReadOnlyList<(DateTimeOffset ViewedAt, string Source)>> ViewsOfAsync(int offerId)
    {
        await using var connection = await database.OpenConnectionAsync();
        var views = await connection.QueryAsync<(DateTimeOffset, string)>(
            "select viewed_at, source from offer_views where offer_id = @offerId order by viewed_at, id",
            new { offerId });
        return views.AsList();
    }
}
