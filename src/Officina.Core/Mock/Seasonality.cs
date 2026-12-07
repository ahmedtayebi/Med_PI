using Officina.Core.Domain;

namespace Officina.Core.Mock;

/// <summary>Demand multipliers by date: weather seasons, Ramadan, and the Algerian week.</summary>
public static class Seasonality
{
    /// <summary>
    /// First day of Ramadan (approximate civil dates for Algeria, ±1 day depending on moon sighting).
    /// Hard-coded so the generator needs no calendar data in WebAssembly.
    /// </summary>
    private static readonly (DateOnly Start, int Days)[] Ramadans =
    [
        (new DateOnly(2023, 3, 23), 29),
        (new DateOnly(2024, 3, 11), 30),
        (new DateOnly(2025, 3, 1), 30),
        (new DateOnly(2026, 2, 18), 30),
        (new DateOnly(2027, 2, 8), 29),
        (new DateOnly(2028, 1, 28), 30),
        (new DateOnly(2029, 1, 16), 30),
        (new DateOnly(2030, 1, 6), 30),
    ];

    public static bool IsRamadan(DateOnly date)
    {
        foreach (var (start, days) in Ramadans)
        {
            if (date >= start && date < start.AddDays(days))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Next Ramadan start on or after the date, if known.</summary>
    public static DateOnly? NextRamadan(DateOnly from)
    {
        foreach (var (start, _) in Ramadans)
        {
            if (start >= from)
            {
                return start;
            }
        }

        return null;
    }

    /// <summary>Bell centred on a day of year, 1 at the centre, ~0 at ±width days.</summary>
    private static double Bell(DateOnly date, int centreDayOfYear, double width)
    {
        var d = Math.Abs(date.DayOfYear - centreDayOfYear);
        d = Math.Min(d, 365 - d);
        var x = d / width;
        return Math.Exp(-x * x);
    }

    /// <summary>Weekly rhythm. The Algerian weekend is Friday and Saturday.</summary>
    public static double Weekday(DayOfWeek day) => day switch
    {
        DayOfWeek.Friday => 0.55,
        DayOfWeek.Saturday => 0.86,
        DayOfWeek.Sunday => 1.12,
        DayOfWeek.Monday => 1.06,
        DayOfWeek.Tuesday => 1.02,
        DayOfWeek.Wednesday => 1.0,
        _ => 0.96,
    };

    /// <summary>Seasonal multiplier for a profile on a date (before weekday effect).</summary>
    public static double Factor(SeasonProfile profile, DateOnly date)
    {
        var ramadan = IsRamadan(date);
        var f = profile switch
        {
            SeasonProfile.Winter => 0.7 + (1.15 * Bell(date, 15, 55)),
            SeasonProfile.Summer => 0.6 + (1.0 * Bell(date, 205, 50)),
            SeasonProfile.Spring => 0.75 + (0.9 * Bell(date, 120, 35)),
            SeasonProfile.Ramadan => 0.95,
            _ => 1.0,
        };

        if (ramadan)
        {
            f *= profile switch
            {
                SeasonProfile.Ramadan => 1.75,
                SeasonProfile.Flat => 1.05,
                _ => 0.88,
            };
        }

        return f;
    }

    /// <summary>Share of a day's revenue per hour (0..23). Ramadan moves trade to after iftar.</summary>
    public static double[] HourProfile(DateOnly date, bool onDuty)
    {
        var p = new double[24];
        if (IsRamadan(date))
        {
            // Quiet morning, a peak before iftar, then the busy evening.
            double[] day = [0, 0, 0, 0, 0, 0, 0, 0, 0, 0.02, 0.05, 0.07, 0.07, 0.06, 0.07, 0.08, 0.08, 0.05, 0.01, 0.02, 0.1, 0.13, 0.12, 0.07];
            day.CopyTo(p, 0);
        }
        else
        {
            double[] day = [0, 0, 0, 0, 0, 0, 0, 0.01, 0.06, 0.1, 0.11, 0.1, 0.08, 0.05, 0.06, 0.08, 0.09, 0.09, 0.08, 0.06, 0.03, 0, 0, 0];
            day.CopyTo(p, 0);
        }

        if (onDuty)
        {
            // Night duty: the shop stays open through the night with a thin, steady trickle.
            double[] night = [0.03, 0.02, 0.015, 0.01, 0.01, 0.01, 0.01, 0.01, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0.02, 0.035, 0.035, 0.03];
            for (var h = 0; h < 24; h++)
            {
                p[h] += night[h];
            }
        }

        var sum = p.Sum();
        for (var h = 0; h < 24; h++)
        {
            p[h] /= sum;
        }

        return p;
    }
}
