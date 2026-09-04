using Npgsql;
using Ofertownia.Offers.Contracts;

namespace Ofertownia.Offers.Api.Handlers;

public sealed class HealthHandler(NpgsqlDataSource dataSource, ILogger<HealthHandler> logger)
{
    public async Task<IResult> CheckAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var command = dataSource.CreateCommand("select 1");
            await command.ExecuteScalarAsync(cancellationToken);
            return TypedResults.Ok(new HealthResponse { Status = "ok" });
        }
        catch (NpgsqlException exception)
        {
            logger.LogWarning(exception, "Health check failed: database is not available");
            return TypedResults.Json(new HealthResponse { Status = "unavailable" },
                statusCode: StatusCodes.Status503ServiceUnavailable);
        }
    }
}
