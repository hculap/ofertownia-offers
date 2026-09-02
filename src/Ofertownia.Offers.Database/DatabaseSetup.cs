using FluentMigrator.Runner;
using FluentMigrator.Runner.VersionTableInfo;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Ofertownia.Offers.Database;

public static class DatabaseSetup
{
    public static string GetDatabaseConnectionString(this IConfiguration configuration) =>
        configuration.GetConnectionString("Database")
        ?? throw new InvalidOperationException("Connection string 'ConnectionStrings:Database' is not configured.");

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
