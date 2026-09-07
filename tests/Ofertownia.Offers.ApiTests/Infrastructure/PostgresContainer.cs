using Testcontainers.PostgreSql;

// NUnit runs a [SetUpFixture] only for tests in its namespace and below, so it lives in the root namespace.
namespace Ofertownia.Offers.ApiTests;

[SetUpFixture]
public sealed class PostgresContainer
{
    private const string DefaultImage = "postgres:17-alpine";

    private static PostgreSqlContainer? _container;

    public static string ConnectionString =>
        _container?.GetConnectionString() ?? throw new InvalidOperationException("Postgres container is not running.");

    [OneTimeSetUp]
    public async Task StartAsync()
    {
        var image = Environment.GetEnvironmentVariable("OFERTOWNIA_TEST_POSTGRES_IMAGE");
        _container = new PostgreSqlBuilder(string.IsNullOrWhiteSpace(image) ? DefaultImage : image).Build();
        await _container.StartAsync();
    }

    [OneTimeTearDown]
    public async Task StopAsync()
    {
        if (_container is not null)
        {
            await _container.DisposeAsync();
        }
    }
}
