using Dapper;
using Npgsql;
using Ofertownia.Offers.Api.Endpoints;
using Ofertownia.Offers.Api.Handlers;
using Ofertownia.Offers.Database;

DefaultTypeMap.MatchNamesWithUnderscores = true;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton(sp =>
    NpgsqlDataSource.Create(sp.GetRequiredService<IConfiguration>().GetDatabaseConnectionString()));
builder.Services.AddDatabaseMigrations();

builder.Services.AddScoped<HealthHandler>();

var app = builder.Build();

app.Services.MigrateDatabase();

app.MapHealthEndpoints();

app.Run();

public partial class Program;
