using System.Globalization;
using System.Net.Http.Json;
using Microsoft.AspNetCore.WebUtilities;
using Ofertownia.Offers.Contracts;

namespace Ofertownia.Offers.ApiTests.Clients;

/// <summary>
/// Typed wrapper over the service HTTP API. Sends the employer demo headers
/// (by default employer 1, user 11) with every request.
/// </summary>
public sealed class OffersApiClient
{
    public const int DefaultEmployerId = 1;
    public const int DefaultUserId = 11;

    private readonly HttpClient _http;
    private readonly (string EmployerId, string UserId)? _demoUser;

    public OffersApiClient(HttpClient http)
        : this(http, (Format(DefaultEmployerId), Format(DefaultUserId)))
    {
    }

    private OffersApiClient(HttpClient http, (string EmployerId, string UserId)? demoUser)
    {
        _http = http;
        _demoUser = demoUser;
    }

    public OffersApiClient AsEmployer(int employerId, int userId) => new(_http, (Format(employerId), Format(userId)));

    public OffersApiClient WithDemoHeaders(string employerId, string userId) => new(_http, (employerId, userId));

    public OffersApiClient WithoutDemoUser() => new(_http, null);

    public Task<HttpResponseMessage> GetAsync(string uri) => SendAsync(HttpMethod.Get, uri);

    public Task<HttpResponseMessage> GetHealthAsync() => SendAsync(HttpMethod.Get, "/health");

    public Task<HttpResponseMessage> ListOffersAsync(string? q = null, string? city = null, string? category = null) =>
        SendAsync(HttpMethod.Get, QueryHelpers.AddQueryString("/offers", Query(("q", q), ("city", city), ("category", category))));

    public Task<HttpResponseMessage> GetOfferAsync(int id) => SendAsync(HttpMethod.Get, $"/offers/{id}");

    public Task<HttpResponseMessage> RecordViewAsync(int id, string? source) =>
        SendAsync(HttpMethod.Post, $"/offers/{id}/views", new RecordViewRequest { Source = source });

    public Task<HttpResponseMessage> ListEmployerOffersAsync(string? status = null) =>
        SendAsync(HttpMethod.Get, QueryHelpers.AddQueryString("/employer/offers", Query(("status", status))));

    public Task<HttpResponseMessage> GetEmployerOfferAsync(int id) => SendAsync(HttpMethod.Get, $"/employer/offers/{id}");

    public Task<HttpResponseMessage> CreateOfferAsync(OfferRequest request) =>
        SendAsync(HttpMethod.Post, "/employer/offers", request);

    public Task<HttpResponseMessage> UpdateOfferAsync(int id, OfferRequest request) =>
        SendAsync(HttpMethod.Put, $"/employer/offers/{id}", request);

    public Task<HttpResponseMessage> PublishOfferAsync(int id) => SendAsync(HttpMethod.Post, $"/employer/offers/{id}/publish");

    public Task<HttpResponseMessage> ArchiveOfferAsync(int id) => SendAsync(HttpMethod.Post, $"/employer/offers/{id}/archive");

    public Task<HttpResponseMessage> GetDailyViewsAsync(int id, string? from = null, string? to = null) =>
        SendAsync(HttpMethod.Get,
            QueryHelpers.AddQueryString($"/employer/offers/{id}/views/daily", Query(("from", from), ("to", to))));

    public Task<HttpResponseMessage> GetEmployerProfileAsync() => SendAsync(HttpMethod.Get, "/employer/profile");

    public Task<HttpResponseMessage> GetInternalOfferAsync(int id) => SendAsync(HttpMethod.Get, $"/internal/offers/{id}");

    public Task<HttpResponseMessage> ListInternalEmployersAsync() => SendAsync(HttpMethod.Get, "/internal/employers");

    private Task<HttpResponseMessage> SendAsync(HttpMethod method, string uri, object? body = null)
    {
        var request = new HttpRequestMessage(method, uri);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        if (_demoUser is { } user)
        {
            request.Headers.Add("X-Demo-Employer-Id", user.EmployerId);
            request.Headers.Add("X-Demo-User-Id", user.UserId);
        }

        return _http.SendAsync(request);
    }

    private static Dictionary<string, string?> Query(params (string Name, string? Value)[] parameters) =>
        parameters.Where(p => p.Value is not null).ToDictionary(p => p.Name, p => p.Value);

    private static string Format(int id) => id.ToString(CultureInfo.InvariantCulture);
}
