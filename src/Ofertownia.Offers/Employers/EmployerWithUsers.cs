namespace Ofertownia.Offers.Employers;

public sealed record EmployerWithUsers(int Id, string Name, IReadOnlyList<EmployerUser> Users);

public sealed record EmployerUser(int Id, int EmployerId, string DisplayName);
