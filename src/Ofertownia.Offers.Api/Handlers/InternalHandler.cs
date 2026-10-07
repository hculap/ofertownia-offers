using Ofertownia.Offers.Api.Http;
using Ofertownia.Offers.Contracts;
using Ofertownia.Offers.Employers;

namespace Ofertownia.Offers.Api.Handlers;

public sealed class InternalHandler(OffersRepository offers, EmployersRepository employers)
{
    public async Task<IResult> GetOfferAsync(int id, CancellationToken cancellationToken)
    {
        var row = await offers.FindWithEmployerAsync(id, cancellationToken);
        if (row is null)
        {
            return ApiProblems.NotFound("Nie znaleziono ogłoszenia.");
        }

        return TypedResults.Ok(new InternalOfferResponse
        {
            Id = row.Id,
            Title = row.Title,
            EmployerId = row.EmployerId,
            EmployerName = row.EmployerName,
            EmployerContactEmail = row.EmployerContactEmail,
            City = row.City,
            Category = row.Category,
            Status = row.Status,
            PublishedAt = row.PublishedAt,
            ExpiresAt = row.ExpiresAt,
            AcceptsApplications = OfferRules.AcceptsApplications(row.Status),
        });
    }

    public async Task<IResult> ListEmployersAsync(CancellationToken cancellationToken)
    {
        var rows = await employers.ListWithUsersAsync(cancellationToken);
        return TypedResults.Ok(new InternalEmployersResponse
        {
            Items = rows.Select(employer => new InternalEmployer
            {
                Id = employer.Id,
                Name = employer.Name,
                Users = employer.Users
                    .Select(user => new InternalEmployerUser { Id = user.Id, DisplayName = user.DisplayName })
                    .ToList(),
            }).ToList(),
        });
    }
}
