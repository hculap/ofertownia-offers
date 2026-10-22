using System.Globalization;
using System.Text.RegularExpressions;

namespace Ofertownia.Offers.Seeding;

/// <summary>
/// Resolves seed timestamps written as <c>D&lt;±days&gt;T&lt;HH&gt;:&lt;mm&gt;</c>,
/// meaning day D 00:00 UTC plus the given days, hours and minutes (e.g. <c>D-18T10:15</c>).
/// </summary>
public sealed partial class SeedTime(DateOnly dataDay)
{
    public DateOnly DataDay { get; } = dataDay;

    public DateTimeOffset Resolve(string value)
    {
        var match = RelativeTimestamp().Match(value);
        if (!match.Success)
        {
            throw new FormatException($"Invalid seed timestamp '{value}', expected D<±days>T<HH>:<mm>.");
        }

        var days = int.Parse(match.Groups["days"].Value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
        var hours = int.Parse(match.Groups["hours"].Value, CultureInfo.InvariantCulture);
        var minutes = int.Parse(match.Groups["minutes"].Value, CultureInfo.InvariantCulture);
        if (hours > 23 || minutes > 59)
        {
            throw new FormatException($"Invalid seed timestamp '{value}', time of day out of range.");
        }

        var midnight = new DateTimeOffset(DataDay.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
        return midnight.AddDays(days).AddHours(hours).AddMinutes(minutes);
    }

    public DateTimeOffset? ResolveOptional(string? value) => value is null ? null : Resolve(value);

    public static DateOnly ParseDataDay(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidOperationException(
                "Seed:DataDay is required when Seed:Enabled is true (set Seed__DataDay=yyyy-MM-dd).");
        }

        if (!DateOnly.TryParseExact(value.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None,
                out var dataDay))
        {
            throw new InvalidOperationException($"Seed:DataDay '{value}' is not a date in format yyyy-MM-dd.");
        }

        return dataDay;
    }

    [GeneratedRegex(@"^D(?<days>[+-]\d+)T(?<hours>\d{2}):(?<minutes>\d{2})$")]
    private static partial Regex RelativeTimestamp();
}
