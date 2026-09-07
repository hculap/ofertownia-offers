using System.Net.Http.Json;
using System.Text.Json;

namespace Ofertownia.Offers.ApiTests.Clients;

public static class HttpResponseExtensions
{
    public static async Task<T> ReadJsonAsync<T>(this HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<T>(JsonSerializerOptions.Web)
        ?? throw new InvalidOperationException("Response body is empty.");
}
