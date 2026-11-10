using Dapper;
using Npgsql;

namespace Ofertownia.Offers.Views;

public sealed class OfferViewsRepository(NpgsqlDataSource dataSource)
{
    public async Task InsertAsync(int offerId, DateTimeOffset viewedAt, string source, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await connection.ExecuteAsync(new CommandDefinition(
            "insert into offer_views (offer_id, viewed_at, source) values (@offerId, @viewedAt, @source)",
            new { offerId, viewedAt, source },
            cancellationToken: cancellationToken));
    }

    /// <summary>Number of views per UTC date between <paramref name="from"/> and <paramref name="to"/> (inclusive).</summary>
    public async Task<IReadOnlyDictionary<DateOnly, int>> CountPerDayAsync(
        int offerId, DateOnly from, DateOnly to, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        var rows = await connection.QueryAsync<(DateTime Day, int Views)>(new CommandDefinition(
            """
            select (viewed_at at time zone 'UTC')::date as day, count(*)::int as views
            from offer_views
            where offer_id = @offerId and viewed_at >= @start and viewed_at < @end
            group by day
            """,
            new { offerId, start = StartOfDay(from), end = StartOfDay(to.AddDays(1)) },
            cancellationToken: cancellationToken));

        return rows.ToDictionary(row => DateOnly.FromDateTime(row.Day), row => row.Views);
    }

    private static DateTimeOffset StartOfDay(DateOnly day) => new(day.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
}
