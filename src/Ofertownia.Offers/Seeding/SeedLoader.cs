using System.Globalization;
using System.Text.Json;
using Dapper;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Npgsql;
using NpgsqlTypes;

namespace Ofertownia.Offers.Seeding;

/// <summary>
/// Loads demo data from <c>offers-seed.json</c> on start, but only into an empty database
/// and only when <c>Seed:Enabled</c> is true. Everything is inserted in one transaction.
/// </summary>
public sealed class SeedLoader(
    NpgsqlDataSource dataSource,
    IOptions<SeedOptions> options,
    IHostEnvironment environment,
    ILogger<SeedLoader> logger)
{
    public const string FileName = "offers-seed.json";
    private const int SupportedFormat = 1;

    public async Task LoadAsync(CancellationToken cancellationToken)
    {
        var settings = options.Value;
        if (!settings.Enabled)
        {
            return;
        }

        var time = new SeedTime(SeedTime.ParseDataDay(settings.DataDay));

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        var hasOffers = await connection.ExecuteScalarAsync<bool>(new CommandDefinition(
            "select exists (select 1 from offers)", cancellationToken: cancellationToken));
        if (hasOffers)
        {
            logger.LogInformation("Seed skipped: database not empty");
            return;
        }

        var seed = await ReadAsync(Path.Combine(environment.ContentRootPath, settings.Path, FileName), cancellationToken);

        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        await InsertEmployersAsync(connection, transaction, seed, cancellationToken);
        await InsertOffersAsync(connection, transaction, seed, time, cancellationToken);
        await CopyOfferViewsAsync(connection, seed, time, cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        logger.LogInformation(
            "Seed loaded for data day {DataDay}: {Employers} employers, {EmployerUsers} employer users, {Offers} offers, {OfferViews} offer views",
            time.DataDay.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            seed.Employers.Count,
            seed.EmployerUsers.Count,
            seed.Offers.Count,
            seed.OfferViews.Count);
    }

    private static async Task<OffersSeedFile> ReadAsync(string path, CancellationToken cancellationToken)
    {
        await using var stream = File.OpenRead(path);
        var seed = await JsonSerializer.DeserializeAsync<OffersSeedFile>(stream, JsonSerializerOptions.Web, cancellationToken)
            ?? throw new InvalidOperationException($"Seed file '{path}' is empty.");

        return seed.Format == SupportedFormat
            ? seed
            : throw new InvalidOperationException($"Seed file '{path}' has unsupported format {seed.Format}.");
    }

    private static async Task InsertEmployersAsync(
        NpgsqlConnection connection, NpgsqlTransaction transaction, OffersSeedFile seed, CancellationToken cancellationToken)
    {
        await connection.ExecuteAsync(new CommandDefinition(
            "insert into employers (id, name, contact_email) values (@Id, @Name, @ContactEmail)",
            seed.Employers, transaction, cancellationToken: cancellationToken));

        await connection.ExecuteAsync(new CommandDefinition(
            "insert into employer_users (id, employer_id, display_name) values (@Id, @EmployerId, @DisplayName)",
            seed.EmployerUsers, transaction, cancellationToken: cancellationToken));
    }

    private static async Task InsertOffersAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        OffersSeedFile seed,
        SeedTime time,
        CancellationToken cancellationToken)
    {
        var rows = seed.Offers.Select(offer => new
        {
            offer.Id,
            offer.EmployerId,
            offer.Title,
            offer.Description,
            offer.City,
            offer.Category,
            offer.SalaryMin,
            offer.SalaryMax,
            offer.Status,
            CreatedAt = time.Resolve(offer.CreatedAt),
            UpdatedAt = LastChangeOf(offer, time),
            PublishedAt = time.ResolveOptional(offer.PublishedAt),
            ExpiresAt = time.ResolveOptional(offer.ExpiresAt),
            ArchivedAt = time.ResolveOptional(offer.ArchivedAt),
        });

        await connection.ExecuteAsync(new CommandDefinition(
            """
            insert into offers (id, employer_id, title, description, city, category, salary_min, salary_max, status,
                                created_at, updated_at, published_at, expires_at, archived_at)
            values (@Id, @EmployerId, @Title, @Description, @City, @Category, @SalaryMin, @SalaryMax, @Status,
                    @CreatedAt, @UpdatedAt, @PublishedAt, @ExpiresAt, @ArchivedAt)
            """,
            rows, transaction, cancellationToken: cancellationToken));
    }

    private static async Task CopyOfferViewsAsync(
        NpgsqlConnection connection, OffersSeedFile seed, SeedTime time, CancellationToken cancellationToken)
    {
        await using var writer = await connection.BeginBinaryImportAsync(
            "copy offer_views (offer_id, viewed_at, source) from stdin (format binary)", cancellationToken);

        foreach (var view in seed.OfferViews)
        {
            await writer.StartRowAsync(cancellationToken);
            await writer.WriteAsync(view[0].GetInt32(), NpgsqlDbType.Integer, cancellationToken);
            await writer.WriteAsync(time.Resolve(view[1].GetString()!), NpgsqlDbType.TimestampTz, cancellationToken);
            await writer.WriteAsync(view[2].GetString()!, NpgsqlDbType.Text, cancellationToken);
        }

        await writer.CompleteAsync(cancellationToken);
    }

    private static DateTimeOffset LastChangeOf(OfferSeed offer, SeedTime time)
    {
        DateTimeOffset?[] changes =
        [
            time.Resolve(offer.CreatedAt),
            time.ResolveOptional(offer.PublishedAt),
            time.ResolveOptional(offer.ArchivedAt),
            offer.Status == OfferStatus.Expired ? time.ResolveOptional(offer.ExpiresAt) : null,
        ];
        return changes.Max()!.Value;
    }
}
