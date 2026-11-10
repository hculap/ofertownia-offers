using System.Globalization;
using Ofertownia.Offers.Views;

namespace Ofertownia.Offers.UnitTests;

public sealed class DailyViewsTests
{
    [Test]
    public void Fill_returns_every_day_in_ascending_order_with_zeros_for_missing_days()
    {
        var from = new DateOnly(2026, 11, 1);
        var viewsPerDay = new Dictionary<DateOnly, int> { [from] = 5, [from.AddDays(2)] = 3 };

        var days = DailyViews.Fill(from, from.AddDays(3), viewsPerDay);

        Assert.That(days, Is.EqualTo(new[]
        {
            new DayViews(new DateOnly(2026, 11, 1), 5),
            new DayViews(new DateOnly(2026, 11, 2), 0),
            new DayViews(new DateOnly(2026, 11, 3), 3),
            new DayViews(new DateOnly(2026, 11, 4), 0),
        }));
    }

    [Test]
    public void Fill_for_single_day_returns_one_entry()
    {
        var day = new DateOnly(2026, 11, 20);

        Assert.That(DailyViews.Fill(day, day, new Dictionary<DateOnly, int>()), Is.EqualTo(new[] { new DayViews(day, 0) }));
    }

    [TestCase("2026-11-20", "2026-11-20")]
    [TestCase("2025-11-21", "2026-11-21")]
    public void Range_up_to_366_days_is_valid(string from, string to)
    {
        Assert.That(DailyViews.ValidateRange(
            DateOnly.Parse(from, CultureInfo.InvariantCulture), DateOnly.Parse(to, CultureInfo.InvariantCulture)), Is.Null);
    }

    [Test]
    public void Range_longer_than_366_days_is_rejected()
    {
        Assert.That(DailyViews.ValidateRange(new DateOnly(2025, 11, 20), new DateOnly(2026, 11, 21)),
            Is.EqualTo("Zakres może obejmować najwyżej 366 dni."));
    }

    [Test]
    public void Start_after_end_is_rejected()
    {
        Assert.That(DailyViews.ValidateRange(new DateOnly(2026, 11, 21), new DateOnly(2026, 11, 20)),
            Is.EqualTo("Data początkowa nie może być późniejsza niż data końcowa."));
    }
}
