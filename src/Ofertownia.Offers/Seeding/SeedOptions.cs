namespace Ofertownia.Offers.Seeding;

public sealed class SeedOptions
{
    public const string SectionName = "Seed";

    public bool Enabled { get; init; }

    /// <summary>Day D (<c>yyyy-MM-dd</c>) that relative seed timestamps are resolved against.</summary>
    public string? DataDay { get; init; }

    /// <summary>Seed directory, relative to the content root.</summary>
    public string Path { get; init; } = "seed";
}
