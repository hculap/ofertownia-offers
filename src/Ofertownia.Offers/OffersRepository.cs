using Dapper;
using Npgsql;

namespace Ofertownia.Offers;

public sealed class OffersRepository(NpgsqlDataSource dataSource)
{
    private const string PublicOfferColumns =
        """
        o.id, o.employer_id, e.name as employer_name, o.title, o.description, o.city, o.category,
        o.salary_min, o.salary_max, o.status, o.published_at, o.expires_at
        """;

    public async Task<IReadOnlyList<PublicOfferRow>> ListPublishedAsync(CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        var rows = await connection.QueryAsync<PublicOfferRow>(new CommandDefinition(
            $"""
            select {PublicOfferColumns}
            from offers o
            join employers e on e.id = o.employer_id
            where o.status = @published
            order by o.published_at desc, o.id desc
            """,
            new { published = OfferStatus.Published },
            cancellationToken: cancellationToken));
        return rows.AsList();
    }

    public async Task<PublicOfferRow?> FindPublicAsync(int id, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        return await connection.QuerySingleOrDefaultAsync<PublicOfferRow>(new CommandDefinition(
            $"""
            select {PublicOfferColumns}
            from offers o
            join employers e on e.id = o.employer_id
            where o.id = @id and o.status in (@published, @expired)
            """,
            new { id, published = OfferStatus.Published, expired = OfferStatus.Expired },
            cancellationToken: cancellationToken));
    }
}
