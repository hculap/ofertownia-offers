using System.Text.Json;
using System.Text.Json.Serialization;
using Dapper;
using MassTransit;
using Npgsql;
using Ofertownia.Offers;
using Ofertownia.Offers.Api.Endpoints;
using Ofertownia.Offers.Api.Handlers;
using Ofertownia.Offers.Api.Http;
using Ofertownia.Offers.Api.Messaging;
using Ofertownia.Offers.Database;
using Ofertownia.Offers.Employers;
using Ofertownia.Offers.Expiration;
using Ofertownia.Offers.Seeding;
using Ofertownia.Offers.Views;

DefaultTypeMap.MatchNamesWithUnderscores = true;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = PolishProblemTitles.Apply);
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    options.SerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.Never;
});

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton(sp =>
    NpgsqlDataSource.Create(sp.GetRequiredService<IConfiguration>().GetDatabaseConnectionString()));
builder.Services.AddDatabaseMigrations();

builder.Services.AddMassTransit(bus =>
{
    bus.SetEndpointNameFormatter(new KebabCaseEndpointNameFormatter("offers", false));
    bus.UsingRabbitMq((context, rabbit) =>
    {
        var options = context.GetRequiredService<IConfiguration>()
            .GetSection(RabbitMqOptions.SectionName).Get<RabbitMqOptions>() ?? new RabbitMqOptions();
        rabbit.Host(options.Host, "/", host =>
        {
            host.Username(options.Username);
            host.Password(options.Password);
        });
        rabbit.ConfigureEndpoints(context);
    });
});

builder.Services.AddSingleton<EmployersRepository>();
builder.Services.AddSingleton<OffersRepository>();
builder.Services.AddSingleton<OfferViewsRepository>();

builder.Services.Configure<SeedOptions>(builder.Configuration.GetSection(SeedOptions.SectionName));
builder.Services.AddSingleton<SeedLoader>();

builder.Services.Configure<ExpirationOptions>(builder.Configuration.GetSection(ExpirationOptions.SectionName));
builder.Services.AddScoped<OfferExpiration>();
builder.Services.AddHostedService<OfferExpirationJob>();

builder.Services.AddScoped<HealthHandler>();
builder.Services.AddScoped<EmployerProfileHandler>();
builder.Services.AddScoped<OffersHandler>();
builder.Services.AddScoped<OfferViewsHandler>();
builder.Services.AddScoped<EmployerOffersHandler>();
builder.Services.AddScoped<InternalHandler>();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

app.Services.MigrateDatabase();
await app.Services.GetRequiredService<SeedLoader>().LoadAsync(app.Lifetime.ApplicationStopping);

app.MapHealthEndpoints();
app.MapOffersEndpoints();
app.MapEmployerProfileEndpoints();
app.MapEmployerOffersEndpoints();
app.MapInternalEndpoints();

app.Run();

public partial class Program;
