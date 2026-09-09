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
}
