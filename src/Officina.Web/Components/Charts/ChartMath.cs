using System.Globalization;

namespace Officina.Web.Components.Charts;

/// <summary>Axis helpers shared by the SVG charts.</summary>
public static class ChartMath
{
    /// <summary>A round axis maximum and step (1, 2, 2.5 or 5 × 10ⁿ) giving about <paramref name="ticks"/> ticks.</summary>
    public static (double Max, double Step) Nice(double max, int ticks = 4)
    {
        if (max <= 0 || double.IsNaN(max))
        {
            return (1, 0.25);
        }

        var raw = max / ticks;
        var mag = Math.Pow(10, Math.Floor(Math.Log10(raw)));
        var norm = raw / mag;
        var step = norm switch
        {
            <= 1 => 1,
            <= 2 => 2,
            <= 2.5 => 2.5,
            <= 5 => 5,
            _ => 10,
        } * mag;
        return (Math.Ceiling(max / step) * step, step);
    }

    /// <summary>Invariant number for SVG attributes.</summary>
    public static string N(double v) => Math.Round(v, 2).ToString(CultureInfo.InvariantCulture);
}
