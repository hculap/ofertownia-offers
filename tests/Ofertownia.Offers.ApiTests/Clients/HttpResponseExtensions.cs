using System.Net.Http.Json;
using System.Text.Json;

namespace Ofertownia.Offers.ApiTests.Clients;

public static class HttpResponseExtensions
{
    public static async Task<T> ReadJsonAsync<T>(this HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<T>(JsonSerializerOptions.Web)
        ?? throw new InvalidOperationException("Response body is empty.");

    public static Task<ProblemResponse> ReadProblemAsync(this HttpResponseMessage response) =>
        response.ReadJsonAsync<ProblemResponse>();
}

public sealed record ProblemResponse(
    string? Type,
    string? Title,
    int? Status,
    string? Detail,
    Dictionary<string, string[]>? Errors);
