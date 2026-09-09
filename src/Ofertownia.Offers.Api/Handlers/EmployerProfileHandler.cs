using Ofertownia.Offers.Api.Http;
using Ofertownia.Offers.Contracts;
using Ofertownia.Offers.Employers;

namespace Ofertownia.Offers.Api.Handlers;

public sealed class EmployerProfileHandler(EmployersRepository employers)
{
    public async Task<IResult> GetAsync(DemoEmployer employer, CancellationToken cancellationToken)
    {
        var user = await employers.FindUserAsync(employer.EmployerId, employer.UserId, cancellationToken);
        if (user is null)
        {
            return ApiProblems.NotFound("Nie znaleziono użytkownika pracodawcy.");
        }

        return TypedResults.Ok(new EmployerProfileResponse
        {
            EmployerId = user.EmployerId,
            EmployerName = user.EmployerName,
            UserId = user.UserId,
            UserDisplayName = user.UserDisplayName,
        });
    }
}
