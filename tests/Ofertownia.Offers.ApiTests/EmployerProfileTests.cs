using System.Net;
using Ofertownia.Offers.ApiTests.Clients;
using Ofertownia.Offers.ApiTests.Infrastructure;
using Ofertownia.Offers.Contracts;

namespace Ofertownia.Offers.ApiTests;

public sealed class EmployerProfileTests : ApiTestBase
{
    [SetUp]
    public async Task GivenEmployers()
    {
        await Employers.GivenEmployerAsync(1, "Kotwica Software");
        await Employers.GivenEmployerAsync(2);
    }

    [Test]
    public async Task Profile_returns_employer_and_user_from_demo_headers()
    {
        var response = await Api.AsEmployer(1, 12).GetEmployerProfileAsync();

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var profile = await response.ReadJsonAsync<EmployerProfileResponse>();
        Assert.That(profile, Is.EqualTo(new EmployerProfileResponse
        {
            EmployerId = 1,
            EmployerName = "Kotwica Software",
            UserId = 12,
            UserDisplayName = "Osoba 12",
        }));
    }

    [Test]
    public async Task Profile_returns_404_when_user_belongs_to_another_employer()
    {
        var response = await Api.AsEmployer(1, 21).GetEmployerProfileAsync();

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        var problem = await response.ReadProblemAsync();
        Assert.That(problem.Title, Is.EqualTo("Nie znaleziono"));
    }

    [Test]
    public async Task Employer_endpoints_return_401_without_demo_headers()
    {
        var response = await Api.WithoutDemoUser().GetEmployerProfileAsync();

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That(response.Content.Headers.ContentType?.MediaType, Is.EqualTo("application/problem+json"));
        var problem = await response.ReadProblemAsync();
        Assert.That(problem.Title, Is.EqualTo("Brak użytkownika demo"));
    }

    [TestCase("abc", "11")]
    [TestCase("1", "")]
    public async Task Employer_endpoints_return_401_for_non_numeric_demo_headers(string employerId, string userId)
    {
        var response = await Api.WithDemoHeaders(employerId, userId).GetEmployerProfileAsync();

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        var problem = await response.ReadProblemAsync();
        Assert.That(problem.Title, Is.EqualTo("Brak użytkownika demo"));
    }
}
