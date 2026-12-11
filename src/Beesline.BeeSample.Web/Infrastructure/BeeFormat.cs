using System.Globalization;

namespace Beesline.BeeSample.Web.Infrastructure;

/// <summary>
/// The one place for display formats (LOOK_AND_FEEL §5): dates dd-MMM-yyyy, weights with 2 decimals,
/// an em dash for missing values.
/// </summary>
public static class BeeFormat
{
    public const string Missing = "—";
    private const string DateFormat = "dd-MMM-yyyy";

    public static string Date(DateOnly? value) =>
        value?.ToString(DateFormat, CultureInfo.InvariantCulture) ?? Missing;

    public static string Date(DateTime? value) =>
        value?.ToString(DateFormat, CultureInfo.InvariantCulture) ?? Missing;

    /// <summary>A stored UTC time shown as a local date (audit fields).</summary>
    public static string DateFromUtc(DateTime? utc) =>
        utc is null ? Missing : Date(DateTime.SpecifyKind(utc.Value, DateTimeKind.Utc).ToLocalTime());

    /// <summary>Grams with 2 decimals; the unit goes in the column header ("Remaining (g)").</summary>
    public static string Weight(decimal? grams) => Number(grams, 2);

    public static string Number(decimal? value, int decimals) =>
        value?.ToString("N" + decimals.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture) ?? Missing;

    public static string Count(int value) => value.ToString("N0", CultureInfo.InvariantCulture);
}
