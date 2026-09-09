using Dapper;
using Npgsql;

namespace Ofertownia.Offers.ApiTests.Steps;

public sealed class EmployerSteps(NpgsqlDataSource database)
{
    /// <summary>Inserts an employer with two users: <c>id * 10 + 1</c> and <c>id * 10 + 2</c>.</summary>
    public async Task GivenEmployerAsync(int id, string? name = null)
    {
        await using var connection = await database.OpenConnectionAsync();
        await connection.ExecuteAsync(
            "insert into employers (id, name, contact_email) values (@id, @name, @contactEmail)",
            new { id, name = name ?? $"Pracodawca {id}", contactEmail = $"kontakt@pracodawca{id}.example.test" });
        await connection.ExecuteAsync(
            "insert into employer_users (id, employer_id, display_name) values (@id, @employerId, @displayName)",
            new[] { id * 10 + 1, id * 10 + 2 }.Select(userId =>
                new { id = userId, employerId = id, displayName = $"Osoba {userId}" }));
    }
}
