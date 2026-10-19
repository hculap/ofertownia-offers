using Dapper;
using Npgsql;

namespace Ofertownia.Offers;

public sealed class OffersRepository(NpgsqlDataSource dataSource)
{
    private const string OfferColumns =
        """
        id, employer_id, title, description, city, category, salary_min, salary_max, status,
        created_at, updated_at, published_at, expires_at, archived_at
        """;

    private const string PublicOfferColumns =
        """
        o.id, o.employer_id, e.name as employer_name, o.title, o.description, o.city, o.category,
        o.salary_min, o.salary_max, o.status, o.published_at, o.expires_at
        """;

    public async Task<IReadOnlyList<PublicOfferRow>> ListPublishedAsync(OfferSearch search, CancellationToken cancellationToken)
    {
        var conditions = new List<string> { "o.status = @published" };
        if (search.Keyword is not null)
        {
            conditions.Add("(o.title ilike @keywordPattern or o.description ilike @keywordPattern)");
        }

        if (search.City is not null)
        {
            conditions.Add("lower(o.city) = lower(@city)");
        }

        if (search.Category is not null)
        {
            conditions.Add("o.category = @category");
        }

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        var rows = await connection.QueryAsync<PublicOfferRow>(new CommandDefinition(
            $"""
            select {PublicOfferColumns}
            from offers o
            join employers e on e.id = o.employer_id
            where {string.Join(" and ", conditions)}
            order by o.published_at desc, o.id desc
            """,
            new
            {
                published = OfferStatus.Published,
                keywordPattern = search.Keyword is null ? null : $"%{EscapeLikePattern(search.Keyword)}%",
                city = search.City,
                category = search.Category,
            },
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

    public async Task<InternalOfferRow?> FindWithEmployerAsync(int id, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        return await connection.QuerySingleOrDefaultAsync<InternalOfferRow>(new CommandDefinition(
            """
            select o.id, o.title, o.employer_id, e.name as employer_name, e.contact_email as employer_contact_email,
                   o.city, o.category, o.status, o.published_at, o.expires_at
            from offers o
            join employers e on e.id = o.employer_id
            where o.id = @id
            """,
            new { id },
            cancellationToken: cancellationToken));
    }

    public async Task<IReadOnlyList<OfferRow>> ListForEmployerAsync(
        int employerId, string? status, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        var rows = await connection.QueryAsync<OfferRow>(new CommandDefinition(
            $"""
            select {OfferColumns}
            from offers
            where employer_id = @employerId and (@status::text is null or status = @status)
            order by coalesce(published_at, created_at) desc, id desc
            """,
            new { employerId, status },
            cancellationToken: cancellationToken));
        return rows.AsList();
    }

    public async Task<OfferRow?> FindForEmployerAsync(int employerId, int id, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        return await connection.QuerySingleOrDefaultAsync<OfferRow>(new CommandDefinition(
            $"select {OfferColumns} from offers where id = @id and employer_id = @employerId",
            new { id, employerId },
            cancellationToken: cancellationToken));
    }

    public async Task<OfferRow> InsertDraftAsync(
        int employerId, OfferContent content, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        return await connection.QuerySingleAsync<OfferRow>(new CommandDefinition(
            $"""
            insert into offers (employer_id, title, description, city, category, salary_min, salary_max, status,
                                created_at, updated_at)
            values (@employerId, @Title, @Description, @City, @Category, @SalaryMin, @SalaryMax, @draft, @now, @now)
            returning {OfferColumns}
            """,
            new
            {
                employerId, content.Title, content.Description, content.City, content.Category,
                content.SalaryMin, content.SalaryMax, draft = OfferStatus.Draft, now,
            },
            cancellationToken: cancellationToken));
    }

    /// <summary>
    /// Updates the editable fields when the offer still has <paramref name="expectedStatus"/>.
    /// Returns <c>null</c> when the status changed in the meantime.
    /// </summary>
    public async Task<OfferRow?> UpdateContentAsync(
        int employerId, int id, string expectedStatus, OfferContent content, DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        return await connection.QuerySingleOrDefaultAsync<OfferRow>(new CommandDefinition(
            $"""
            update offers
            set title = @Title, description = @Description, city = @City, category = @Category,
                salary_min = @SalaryMin, salary_max = @SalaryMax, updated_at = @now
            where id = @id and employer_id = @employerId and status = @expectedStatus
            returning {OfferColumns}
            """,
            new
            {
                id, employerId, expectedStatus, content.Title, content.Description, content.City,
                content.Category, content.SalaryMin, content.SalaryMax, now,
            },
            cancellationToken: cancellationToken));
    }

    public async Task<OfferRow?> PublishDraftAsync(
        int employerId, int id, DateTimeOffset publishedAt, DateTimeOffset expiresAt, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        return await connection.QuerySingleOrDefaultAsync<OfferRow>(new CommandDefinition(
            $"""
            update offers
            set status = @published, published_at = @publishedAt, expires_at = @expiresAt, updated_at = @publishedAt
            where id = @id and employer_id = @employerId and status = @draft
            returning {OfferColumns}
            """,
            new
            {
                id, employerId, publishedAt, expiresAt,
                published = OfferStatus.Published, draft = OfferStatus.Draft,
            },
            cancellationToken: cancellationToken));
    }

    public async Task<OfferRow?> ArchiveAsync(
        int employerId, int id, string expectedStatus, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        return await connection.QuerySingleOrDefaultAsync<OfferRow>(new CommandDefinition(
            $"""
            update offers
            set status = @archived, archived_at = @now, updated_at = @now
            where id = @id and employer_id = @employerId and status = @expectedStatus
            returning {OfferColumns}
            """,
            new { id, employerId, expectedStatus, now, archived = OfferStatus.Archived },
            cancellationToken: cancellationToken));
    }

    /// <summary>
    /// Marks every published offer with <c>expires_at &lt;= now</c> as expired in a single statement,
    /// so each offer is returned (and announced) exactly once even with several instances running.
    /// </summary>
    public async Task<IReadOnlyList<ExpiredOfferRow>> ExpireDueAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        var rows = await connection.QueryAsync<ExpiredOfferRow>(new CommandDefinition(
            """
            update offers
            set status = @expired, updated_at = @now
            where status = @published and expires_at <= @now
            returning id, employer_id, expires_at
            """,
            new { now, expired = OfferStatus.Expired, published = OfferStatus.Published },
            cancellationToken: cancellationToken));
        return rows.AsList();
    }

    private static string EscapeLikePattern(string value) =>
        value.Replace(@"\", @"\\").Replace("%", @"\%").Replace("_", @"\_");
}
