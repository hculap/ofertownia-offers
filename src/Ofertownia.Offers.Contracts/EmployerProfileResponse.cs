namespace Ofertownia.Offers.Contracts;

public sealed record EmployerProfileResponse
{
    public int EmployerId { get; init; }
    public required string EmployerName { get; init; }
    public int UserId { get; init; }
    public required string UserDisplayName { get; init; }
}
