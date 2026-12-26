using System.Globalization;

namespace Fractals.Web.Client.Localization;

/// <summary>The two languages of the site.</summary>
public enum Lang
{
    En,
    De,
}

/// <summary>Everything that depends on the language, except long texts: those are written with <see cref="L"/>.</summary>
public static class LangExtensions
{
    private static readonly CultureInfo English = WithMinusSign("en-US");
    private static readonly CultureInfo German = WithMinusSign("de-DE");

    /// <summary>
    /// Chooses between two values. For short texts that cannot be elements, such as page titles and
    /// attributes: <c>Lang.Pick("Chapters", "Kapitel")</c>. Both are required, so none can be forgotten.
    /// </summary>
    public static T Pick<T>(this Lang lang, T en, T de) => lang == Lang.De ? de : en;

    /// <summary>The code used in addresses and in the HTML: "en" or "de".</summary>
    public static string Code(this Lang lang) => lang.Pick("en", "de");

    /// <summary>The language that is not this one.</summary>
    public static Lang Other(this Lang lang) => lang.Pick(Lang.De, Lang.En);

    /// <summary>The culture for numbers and dates.</summary>
    public static CultureInfo Culture(this Lang lang) => lang.Pick(English, German);

    /// <summary>
    /// Writes a number the way readers of this language expect it: 0.5 in English, 0,5 in German.
    /// </summary>
    /// <remarks>
    /// Always use this instead of putting a number straight into the page. Otherwise the number follows
    /// the settings of the browser or the server, which need not match the language of the page.
    /// </remarks>
    /// <param name="lang">The language of the page.</param>
    /// <param name="value">The number.</param>
    /// <param name="format">A .NET number format, for example "0.0" for exactly one decimal.</param>
    public static string Format<T>(this Lang lang, T value, string? format = null) where T : IFormattable =>
        value.ToString(format, lang.Culture());

    /// <summary>
    /// Writes a whole number as the chapters do: 4096 without a separator, but 16,384 with one, in German 16.384.
    /// </summary>
    public static string Count(this Lang lang, long value) => lang.Format(value, Math.Abs(value) < 10_000 ? "0" : "N0");

    /// <summary>
    /// Writes how often something is done or fits: "10.7 times", in German "10,7-mal". It always stays on one line: a browser would
    /// tear it apart after the hyphen, and an invisible character prevents that.
    /// </summary>
    public static string Times(this Lang lang, double value) =>
        lang.Pick($"{lang.Format(value, "0.##")}\u00A0times", $"{lang.Format(value, "0.##")}-\u2060mal");

    /// <summary>
    /// Writes a measured or estimated number with two digits: 0.071, 1.7, 15, 640. More would only look precise.
    /// </summary>
    public static string Rough(this Lang lang, double value)
    {
        if (value == 0 || !double.IsFinite(value))
        {
            return lang.Format(value);
        }

        // 9.96 becomes 10 and then needs no decimal, so round before counting the digits.
        double unit = Math.Pow(10, Math.Floor(Math.Log10(Math.Abs(value))) - 1);
        double rounded = Math.Round(value / unit) * unit;
        int decimals = Math.Max(0, 1 - (int)Math.Floor(Math.Log10(Math.Abs(rounded)) + 1e-9));
        return decimals == 0 ? lang.Count((long)Math.Round(rounded)) : lang.Format(rounded, "F" + decimals);
    }

    /// <summary>Writes a very large number with two digits and a word: 830, 25,000, 2.5 million, 10 trillion, in German 10 Billionen.</summary>
    public static string Large(this Lang lang, double value)
    {
        // 999,600 is written as 1.0 million, so round before choosing the word.
        double unit = Math.Pow(10, Math.Floor(Math.Log10(Math.Max(1, value))) - 1);
        double rounded = Math.Round(value / unit) * unit * (1 + 1e-12);
        (double size, string word) = rounded switch
        {
            < 1e6 => (1, ""),
            < 1e9 => (1e6, lang.Pick("million", "Millionen")),
            < 1e12 => (1e9, lang.Pick("billion", "Milliarden")),
            _ => (1e12, lang.Pick("trillion", "Billionen")),
        };
        return size == 1 ? lang.Rough(value) : $"{lang.Rough(value / size)}\u00A0{word}";
    }

    /// <summary>Writes a time with two digits, in the unit that suits it: 0.071 ms, 250 ms, 4.1 seconds, 11 days.</summary>
    public static string Duration(this Lang lang, double milliseconds)
    {
        double seconds = milliseconds / 1000;
        (double value, string unit) = seconds switch
        {
            < 0.995 => (milliseconds, "ms"),
            < 2 * 60 => (seconds, lang.Pick("seconds", "Sekunden")),
            < 2 * 60 * 60 => (seconds / 60, lang.Pick("minutes", "Minuten")),
            < 2 * 24 * 60 * 60 => (seconds / (60 * 60), lang.Pick("hours", "Stunden")),
            _ => (seconds / (24 * 60 * 60), lang.Pick("days", "Tage")),
        };
        return $"{lang.Rough(value)}\u00A0{unit}";
    }

    /// <summary>
    /// Reads "en" or "de" from an address. Everything else is rejected. Capital letters are accepted,
    /// because the addresses of ASP.NET Core ignore them as well: "/EN" is a valid address.
    /// </summary>
    public static bool TryParse(string? code, out Lang lang)
    {
        bool isGerman = string.Equals(code, "de", StringComparison.OrdinalIgnoreCase);
        lang = isGerman ? Lang.De : Lang.En;
        return isGerman || string.Equals(code, "en", StringComparison.OrdinalIgnoreCase);
    }

    // .NET writes a hyphen, which is shorter than a plus, and which many screen readers leave out: -2 would become 2.
    private static CultureInfo WithMinusSign(string name)
    {
        var culture = (CultureInfo)CultureInfo.GetCultureInfo(name).Clone();
        culture.NumberFormat.NegativeSign = "\u2212";
        return CultureInfo.ReadOnly(culture);
    }
}
