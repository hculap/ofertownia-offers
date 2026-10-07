using Dapper;
using Npgsql;

namespace Ofertownia.Offers.Employers;

public sealed class EmployersRepository(NpgsqlDataSource dataSource)
{
    public async Task<EmployerUserRow?> FindUserAsync(int employerId, int userId, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        return await connection.QuerySingleOrDefaultAsync<EmployerUserRow>(new CommandDefinition(
            """
            select e.id as employer_id, e.name as employer_name, u.id as user_id, u.display_name as user_display_name
            from employer_users u
            join employers e on e.id = u.employer_id
            where u.id = @userId and u.employer_id = @employerId
            """,
            new { employerId, userId },
            cancellationToken: cancellationToken));
    }

    public async Task<IReadOnlyList<EmployerWithUsers>> ListWithUsersAsync(CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        var employers = await connection.QueryAsync<(int Id, string Name)>(new CommandDefinition(
            "select id, name from employers order by id",
            cancellationToken: cancellationToken));
        var users = (await connection.QueryAsync<EmployerUser>(new CommandDefinition(
            "select id, employer_id, display_name from employer_users order by id",
            cancellationToken: cancellationToken))).ToLookup(user => user.EmployerId);

        return employers
            .Select(employer => new EmployerWithUsers(employer.Id, employer.Name, users[employer.Id].ToList()))
            .ToList();
    }
}
