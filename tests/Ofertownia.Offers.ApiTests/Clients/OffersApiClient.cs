namespace Ofertownia.Offers.ApiTests.Clients;

public sealed class OffersApiClient(HttpClient http)
{
    public Task<HttpResponseMessage> GetHealthAsync() => http.GetAsync("/health");
}
