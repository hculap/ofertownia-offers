namespace Ofertownia.Offers.Contracts;

public sealed record InternalEmployersResponse
{
    public required IReadOnlyList<InternalEmployer> Items { get; init; }
}

public sealed record InternalEmployer
{
    public int Id { get; init; }
    public required string Name { get; init; }
    public required IReadOnlyList<InternalEmployerUser> Users { get; init; }
}

public sealed record InternalEmployerUser
{
    public int Id { get; init; }
    public required string DisplayName { get; init; }
}
