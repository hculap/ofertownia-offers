using Ofertownia.Offers.Seeding;

namespace Ofertownia.Offers.UnitTests;

public sealed class SeedTimeTests
{
    private readonly SeedTime _time = new(new DateOnly(2026, 11, 20));

    [TestCase("D-18T10:15", "2026-11-02T10:15:00+00:00")]
    [TestCase("D+12T10:15", "2026-12-02T10:15:00+00:00")]
    [TestCase("D+0T08:00", "2026-11-20T08:00:00+00:00")]
    [TestCase("D-0T00:00", "2026-11-20T00:00:00+00:00")]
    [TestCase("D-75T23:59", "2026-09-06T23:59:00+00:00")]
    public void Resolves_timestamp_relative_to_data_day_in_utc(string value, string expected)
    {
        Assert.That(_time.Resolve(value), Is.EqualTo(DateTimeOffset.Parse(expected)));
    }

    [Test]
    public void Null_stays_null()
    {
        Assert.That(_time.ResolveOptional(null), Is.Null);
    }

    [TestCase("D-18")]
    [TestCase("D18T10:15")]
    [TestCase("2026-11-02T10:15")]
    [TestCase("D-1T24:00")]
    [TestCase("D-1T10:60")]
    [TestCase("D-1T9:15")]
    public void Rejects_invalid_timestamp(string value)
    {
        Assert.That(() => _time.Resolve(value), Throws.InstanceOf<FormatException>());
    }

    [Test]
    public void Parses_data_day_in_iso_format()
    {
        Assert.That(SeedTime.ParseDataDay("2026-11-20"), Is.EqualTo(new DateOnly(2026, 11, 20)));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("20.11.2026")]
    [TestCase("2026-11-31")]
    public void Missing_or_invalid_data_day_is_a_configuration_error(string? value)
    {
        Assert.That(() => SeedTime.ParseDataDay(value),
            Throws.InstanceOf<InvalidOperationException>().With.Message.Contains("Seed:DataDay"));
    }
}
