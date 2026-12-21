using System.Globalization;
using System.Numerics;

namespace CasperMcp.Helpers;

public static class FormattingHelpers
{
    private static readonly BigInteger MotesToCsprDivisor = BigInteger.Pow(10, 9);
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    public static string MotesToCspr(ulong? motes)
    {
        if (motes is null) return "N/A";
        return FormatMotes(new BigInteger(motes.Value));
    }

    public static string MotesToCspr(string? motes)
    {
        if (string.IsNullOrEmpty(motes)) return "N/A";
        if (!BigInteger.TryParse(motes, NumberStyles.Integer, Inv, out var value)) return "N/A";
        return FormatMotes(value);
    }

    /// <summary>
    /// For amounts CSPR.cloud already reports in whole CSPR, such as /supply's total and circulating
    /// (13549811451 in its documented example, a 13.5-billion-CSPR supply). Running those through
    /// <see cref="MotesToCspr(ulong?)"/> divides them by 10^9 a second time.
    /// </summary>
    public static string FormatWholeCspr(ulong? cspr)
    {
        if (cspr is null) return "N/A";
        return string.Format(Inv, "{0:N0} CSPR", cspr.Value);
    }

    private static string FormatMotes(BigInteger motes)
    {
        var whole = BigInteger.DivRem(motes, MotesToCsprDivisor, out var fraction);
        var sign = fraction.Sign < 0 ? "-" : string.Empty;
        var absFraction = BigInteger.Abs(fraction);
        return string.Format(Inv, "{0}{1:N0}.{2:D9} CSPR", sign, whole, (long)absFraction);
    }

    /// <summary>
    /// Sums a set of mote values represented as strings without overflow.
    /// Returns the sum as a decimal-string (motes), or null if all inputs were null/empty/unparseable.
    /// </summary>
    public static string? SumMotes(params string?[] motes)
    {
        BigInteger total = 0;
        var anyParsed = false;
        foreach (var m in motes)
        {
            if (string.IsNullOrEmpty(m)) continue;
            if (!BigInteger.TryParse(m, NumberStyles.Integer, Inv, out var value)) continue;
            total += value;
            anyParsed = true;
        }
        return anyParsed ? total.ToString(Inv) : null;
    }

    public static string FormatTimestamp(DateTime? timestamp)
    {
        if (timestamp is null) return "N/A";
        return timestamp.Value.ToString("yyyy-MM-dd HH:mm:ss UTC", Inv);
    }

    public static string FormatUnixSeconds(long? seconds)
    {
        if (seconds is null) return "N/A";
        return DateTimeOffset.FromUnixTimeSeconds(seconds.Value)
            .UtcDateTime.ToString("yyyy-MM-dd HH:mm:ss UTC", Inv);
    }

    public static string FormatPercentage(float? value)
    {
        if (value is null) return "N/A";
        return string.Format(Inv, "{0:F2}%", value.Value);
    }

    /// <summary>
    /// CSPR.Cloud.Net 4.0.0 retyped every rate, fee and share from float?/double? to decimal? —
    /// money must not round-trip through binary floating point. This overload is what the tools
    /// now bind to.
    /// </summary>
    public static string FormatPercentage(decimal? value)
    {
        if (value is null) return "N/A";
        return string.Format(Inv, "{0:F2}%", value.Value);
    }

    public static string FormatPercentage(string? value)
    {
        if (string.IsNullOrEmpty(value)) return "N/A";
        if (!decimal.TryParse(value, NumberStyles.Float, Inv, out var d)) return value;
        return string.Format(Inv, "{0:F2}%", d);
    }

    public static string FormatHash(string? hash)
    {
        return string.IsNullOrEmpty(hash) ? "N/A" : hash;
    }

    public static string FormatNumber(ulong? value)
    {
        if (value is null) return "N/A";
        return value.Value.ToString("N0", Inv);
    }

    public static string FormatNumber(uint? value)
    {
        if (value is null) return "N/A";
        return value.Value.ToString("N0", Inv);
    }

    public static string FormatBool(bool value) => value ? "Yes" : "No";

    public static string FormatDouble(double? value)
    {
        if (value is null) return "N/A";
        return value.Value.ToString("F4", Inv);
    }

    /// <summary>Decimal counterpart — see <see cref="FormatPercentage(decimal?)"/>.</summary>
    public static string FormatDouble(decimal? value)
    {
        if (value is null) return "N/A";
        return value.Value.ToString("F4", Inv);
    }

    public static string FormatDecimal(decimal? value)
    {
        if (value is null) return "N/A";
        return value.Value.ToString("N9", Inv);
    }

    /// <summary>
    /// For amounts already in whole units, such as trading volumes. CSPR.cloud sends them as strings
    /// with up to 30 decimals; two are enough, except below 1, where they could all be zeros.
    /// </summary>
    public static string FormatAmount(string? value)
    {
        if (string.IsNullOrEmpty(value)) return "N/A";
        if (!decimal.TryParse(value, NumberStyles.Float, Inv, out var d)) return value;
        return d.ToString(Math.Abs(d) >= 1 ? "N2" : "0.########", Inv);
    }

    /// <summary>What an amount of motes is worth at a price per CSPR, or null when either is missing.</summary>
    public static string? MotesToUsd(string? motes, decimal? usdPerCspr)
    {
        if (usdPerCspr is null || !decimal.TryParse(motes, NumberStyles.Integer, Inv, out var value)) return null;
        return string.Format(Inv, "${0:N2}", value / 1_000_000_000m * usdPerCspr.Value);
    }

    /// <summary>CSPR.cloud identifies currencies by number; 1 is the US dollar.</summary>
    public static string CurrencyName(string? currencyId) => currencyId == "1" ? "USD" : $"currency {currencyId}";

    /// <summary>
    /// The last second of a day, for date ranges that include their last day. CSPR.cloud disagrees
    /// with itself here: a <c>to</c> of midnight includes that day for daily rates and leaves it out
    /// for daily volumes. The end of the day means the same to both.
    /// </summary>
    public static DateTime? EndOfDay(DateTime? day) => day?.Date.AddDays(1).AddSeconds(-1);
}
