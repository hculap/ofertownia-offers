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
}
