using Dapper;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Npgsql;
using Ofertownia.Offers.ApiTests.Clients;

namespace Ofertownia.Offers.ApiTests.Infrastructure;

public abstract class ApiTestBase
{
    protected ApiFactory Factory { get; private set; } = null!;
    protected OffersApiClient Api { get; private set; } = null!;
    protected FakeTimeProvider Time => Factory.Time;
    protected NpgsqlDataSource Database => Factory.Services.GetRequiredService<NpgsqlDataSource>();

    [SetUp]
    public async Task StartApiAsync()
    {
        Factory = new ApiFactory();
        Api = new OffersApiClient(Factory.CreateClient());
        await TruncateAllTablesAsync();
    }

    [TearDown]
    public async Task StopApiAsync()
    {
        await Factory.DisposeAsync();
    }

    private async Task TruncateAllTablesAsync()
    {
        await using var connection = await Database.OpenConnectionAsync();
        var tables = (await connection.QueryAsync<string>(
            """
            select quote_ident(tablename)
            from pg_tables
            where schemaname = 'public' and tablename <> 'schema_versions'
            """)).ToList();

        if (tables.Count > 0)
        {
            await connection.ExecuteAsync($"truncate {string.Join(", ", tables)} restart identity cascade");
        }
    }
}
