namespace Ofertownia.Offers.Employers;

public sealed record EmployerUserRow
{
    public int EmployerId { get; init; }
    public required string EmployerName { get; init; }
    public int UserId { get; init; }
    public required string UserDisplayName { get; init; }
}
