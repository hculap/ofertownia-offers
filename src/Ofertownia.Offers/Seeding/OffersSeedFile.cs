using System.Text.Json;

namespace Ofertownia.Offers.Seeding;

/// <summary>Shape of <c>offers-seed.json</c>. Timestamps are relative, see <see cref="SeedTime"/>.</summary>
public sealed record OffersSeedFile
{
    public int Format { get; init; }
    public required IReadOnlyList<EmployerSeed> Employers { get; init; }
    public required IReadOnlyList<EmployerUserSeed> EmployerUsers { get; init; }
    public required IReadOnlyList<OfferSeed> Offers { get; init; }

    /// <summary>Compact rows: <c>[offerId, viewedAt, source]</c>.</summary>
    public required IReadOnlyList<JsonElement[]> OfferViews { get; init; }
}

public sealed record EmployerSeed(int Id, string Name, string ContactEmail);

public sealed record EmployerUserSeed(int Id, int EmployerId, string DisplayName);

public sealed record OfferSeed(
    int Id,
    int EmployerId,
    string Title,
    string Description,
    string City,
    string Category,
    int? SalaryMin,
    int? SalaryMax,
    string Status,
    string CreatedAt,
    string? PublishedAt,
    string? ExpiresAt,
    string? ArchivedAt);
