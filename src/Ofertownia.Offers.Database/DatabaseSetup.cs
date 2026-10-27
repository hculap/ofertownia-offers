using FluentMigrator.Runner;
using FluentMigrator.Runner.VersionTableInfo;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Ofertownia.Offers.Database;

public static class DatabaseSetup
{
    public static string GetDatabaseConnectionString(this IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Database")
            ?? throw new InvalidOperationException("Connection string 'ConnectionStrings:Database' is not configured.");

        // The Alpine runtime image has no Kerberos libraries, and our Postgres does not use GSS encryption.
        return new NpgsqlConnectionStringBuilder(connectionString)
        {
            GssEncryptionMode = GssEncryptionMode.Disable,
        }.ConnectionString;
    }

    public static IServiceCollection AddDatabaseMigrations(this IServiceCollection services)
    {
        services.AddFluentMigratorCore()
            .ConfigureRunner(runner => runner
                .AddPostgres()
                .WithGlobalConnectionString(sp => sp.GetRequiredService<IConfiguration>().GetDatabaseConnectionString())
                .ScanIn(typeof(DatabaseSetup).Assembly).For.Migrations());

        services.AddScoped<IVersionTableMetaData, SchemaVersionTable>();
        return services;
    }

    public static void MigrateDatabase(this IServiceProvider services)
    {
        using var scope = services.CreateScope();
        scope.ServiceProvider.GetRequiredService<IMigrationRunner>().MigrateUp();
    }
}
