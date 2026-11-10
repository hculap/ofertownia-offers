namespace Ofertownia.Offers.Views;

public sealed record DayViews(DateOnly Date, int Views);

public static class DailyViews
{
    public const int MaxDays = 366;

    /// <summary>Returns <c>null</c> when the range is valid, otherwise a message for the user.</summary>
    public static string? ValidateRange(DateOnly from, DateOnly to)
    {
        if (from > to)
        {
            return "Data początkowa nie może być późniejsza niż data końcowa.";
        }

        return to.DayNumber - from.DayNumber + 1 > MaxDays
            ? $"Zakres może obejmować najwyżej {MaxDays} dni."
            : null;
    }

    /// <summary>Every day from <paramref name="from"/> to <paramref name="to"/> (inclusive), days without views as 0.</summary>
    public static IReadOnlyList<DayViews> Fill(DateOnly from, DateOnly to, IReadOnlyDictionary<DateOnly, int> viewsPerDay)
    {
        var days = new List<DayViews>(to.DayNumber - from.DayNumber + 1);
        for (var day = from; day <= to; day = day.AddDays(1))
        {
            days.Add(new DayViews(day, viewsPerDay.GetValueOrDefault(day)));
        }

        return days;
    }
}
