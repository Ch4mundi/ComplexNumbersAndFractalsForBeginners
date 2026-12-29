using System.Globalization;
using System.Numerics;
using System.Text;

namespace Fractals.Core.Recipes;

/// <summary>A recipe that has been read from a link.</summary>
/// <param name="Recipe">It can always be drawn, whatever the link says.</param>
/// <param name="IsExact">False if something in the link was unknown or impossible, and the usual value has taken its place.</param>
public sealed record ReadRecipe(Recipe Recipe, bool IsExact);

/// <summary>
/// Writes a recipe as the part of an address behind the #, and reads it: "1&amp;kind=newton&amp;solutions=1,0,-1,0&amp;step=1.7".
/// </summary>
/// <remarks>
/// The first number is the version. Whoever changes how a value is written, or what is usual, has to raise it and still read the old one:
/// links lie in messages for years. Only values that are not the usual ones are written.
/// </remarks>
public static class RecipeLink
{
    private const string Version = "1";

    // The longest link that is written has five solutions or a formula with 100 signs, and stays below 700.
    private const int LongestText = 2000;

    // For numbers that do not lie in the plane: sliders have two decimals at most.
    private const int Decimals = 4;

    private const string Bands = ",bands";

    private static readonly Names<Kind> s_kinds =
        new((Kind.Mandelbrot, "mandelbrot"), (Kind.Newton, "newton"), (Kind.Copies, "copies"), (Kind.Clouds, "clouds"), (Kind.Space, "space"), (Kind.Own, "own"));

    private static readonly Names<Family> s_families = new(
    [
        .. Enumerable.Range(2, Family.HighestPower - 1).Select(power => (Family.WithPower(power), $"z{power}")),
        (Family.BurningShip, "ship"), (Family.Tricorn, "tricorn"),
    ]);

    private static readonly Names<Pattern> s_patterns =
        new((Pattern.Dragon, "dragon"), (Pattern.Snowflake, "snowflake"), (Pattern.Triangle, "triangle"), (Pattern.Fern, "fern"), (Pattern.Tree, "tree"));

    private static readonly Names<AttractorRule?> s_clouds = new((AttractorRule.Clifford, "clifford"), (AttractorRule.DeJong, "dejong"), (null, "buddhabrot"));

    private static readonly Names<Tone> s_tones = new((Tone.Veils, "veils"), (Tone.Glow, "glow"));

    private static readonly Names<bool> s_sides = new((false, "map"), (true, "julia"));

    private static readonly Names<bool> s_bodies = new((false, "bulb"), (true, "julia"));

    private static readonly Names<Shape> s_shapes = new([.. Shape.All.Select(shape => (shape, shape.Key))]);

    /// <summary>The part of the address behind the #.</summary>
    public static string Write(Recipe recipe)
    {
        Writer writer = new(recipe.Seen.Width);
        writer.Add("kind", s_kinds.Of(recipe.Motif.Kind));
        switch (recipe.Motif)
        {
            case FamilyMotif family:
                writer.Add("rule", s_families.Of(family.Family), family.Family == Family.Mandelbrot);
                writer.Add("side", s_sides.Of(family.IsJulia), !family.IsJulia);
                writer.AddPlaces("c", family.C);
                writer.AddWhole("steps", family.Steps);
                break;
            case NewtonMotif newton:
                writer.AddPlaces("solutions", [.. newton.Solutions], newton.Solutions.SequenceEqual(NewtonMotif.Evenly(3)));
                writer.AddNumbers("step", [newton.StepLength], newton.StepLength == 1);
                break;
            case CopiesMotif copies:
                writer.Add("pattern", s_patterns.Of(copies.Pattern));
                writer.AddPlaces("numbers", [.. copies.Numbers], copies.Numbers.SequenceEqual(CopiesMotif.UsualNumbers(copies.Pattern)));
                writer.AddWhole("steps", copies.Steps);
                break;
            case CloudMotif cloud:
                writer.Add("rule", s_clouds.Of(cloud.Attractor?.Rule));
                if (cloud.Attractor is { } attractor)
                {
                    writer.AddNumbers("settings", [attractor.A, attractor.B, attractor.C, attractor.D], attractor == CloudMotif.UsualAttractor(attractor.Rule));
                }

                writer.Add("tone", s_tones.Of(cloud.Tone), cloud.Tone == CloudMotif.UsualTone(cloud.Attractor));
                break;
            case BodyMotif body:
                writer.Add("body", s_bodies.Of(body.Body is JuliaBody));
                if (body.Body is JuliaBody julia)
                {
                    writer.AddPlaces("c", julia.C);
                }
                else
                {
                    writer.AddWhole("power", body.Body.Power);
                }

                writer.AddWhole("steps", body.Steps, body.Steps == BodyMotif.UsualSteps(body.Body));
                writer.AddNumbers("knife", [body.Knife ?? 0], body.Knife is null);
                break;
            case OwnMotif own:
                // Some messengers end a link at a bracket, or read * as bold. So everything but letters and digits is written as %28.
                writer.Add("formula", Uri.EscapeDataString(own.Formula));
                writer.Add("side", s_sides.Of(own.IsJulia), !own.IsJulia);
                writer.AddPlaces("c", own.C);
                writer.AddPlaces("start", own.Start);
                writer.AddPlaces("a", own.A);
                writer.AddPlaces("b", own.B);
                writer.AddWhole("steps", own.Steps);
                break;
            default:
                throw new NotSupportedException($"A link cannot describe {recipe.Motif.GetType().Name} yet.");
        }

        writer.Add("shape", s_shapes.Of(recipe.Shape), recipe.Shape == Shape.Usual);
        writer.AddView(recipe.View);
        writer.AddColours(recipe.Colours, recipe.Colours == recipe.Motif.UsualColours);
        return writer.ToString();
    }

    /// <summary>Reads what <see cref="Write"/> has written.</summary>
    /// <param name="text">The part of an address behind the #, with or without it. It may come from anyone.</param>
    /// <returns>Null if this is no recipe at all, such as "main", the name of a place on the page.</returns>
    public static ReadRecipe? Read(string? text)
    {
        text = (text ?? "").TrimStart('#');
        string version = text.Split('&', 2)[0];
        if (version.Length == 0 || !version.All(char.IsAsciiDigit))
        {
            return null;
        }

        // A later version may have something that is unknown here. What can be understood is shown.
        Reader reader = new(text.Length <= LongestText ? text[version.Length..] : "", isExact: version == Version && text.Length <= LongestText);
        Motif motif = ReadMotif(reader);
        if (!motif.IsPossible)
        {
            motif = reader.Replace(Usual(motif));
        }

        Recipe recipe = new(motif, reader.Colours(motif.UsualColours), reader.Choose("shape", s_shapes, Shape.Usual), reader.View());
        if (recipe.View is { } view && !motif.Allows(view, recipe.Home))
        {
            recipe = reader.Replace(recipe with { View = null });
        }

        return new ReadRecipe(recipe, reader.IsExact);
    }

    private static Motif ReadMotif(Reader reader)
    {
        switch (reader.Choose("kind", s_kinds, Kind.Mandelbrot))
        {
            case Kind.Newton:
                return new NewtonMotif(reader.Places("solutions") ?? NewtonMotif.Evenly(3), reader.Number("step") ?? 1);
            case Kind.Copies:
                Pattern pattern = reader.Choose("pattern", s_patterns, Pattern.Dragon);
                return new CopiesMotif(pattern, reader.Places("numbers") ?? CopiesMotif.UsualNumbers(pattern), reader.Whole("steps"));
            case Kind.Clouds:
                Attractor? attractor = reader.Choose("rule", s_clouds, AttractorRule.Clifford) is { } rule
                    ? reader.Numbers("settings", 4) is [double a, double b, double c, double d] ? new Attractor(rule, a, b, c, d) : CloudMotif.UsualAttractor(rule)
                    : null;
                return new CloudMotif(attractor, reader.Choose("tone", s_tones, CloudMotif.UsualTone(attractor)));
            case Kind.Space:
                Body body = reader.Choose("body", s_bodies, false) ? new JuliaBody(reader.Place("c") ?? 0) : new Mandelbulb(reader.Whole("power") ?? UsualPower);
                return new BodyMotif(body, reader.Whole("steps") ?? BodyMotif.UsualSteps(body), reader.Number("knife"));
            case Kind.Own:
                return new OwnMotif(
                    reader.Formula() ?? OwnMotif.UsualFormula, reader.Choose("side", s_sides, false), reader.Place("c"), reader.Place("start"), reader.Place("a"), reader.Place("b"),
                    reader.Whole("steps"));
            default:
                return new FamilyMotif(
                    reader.Choose("rule", s_families, Family.Mandelbrot), reader.Choose("side", s_sides, false), reader.Place("c"), reader.Whole("steps"));
        }
    }

    // The same thing as it is known, for a motif with impossible numbers.
    private static Motif Usual(Motif motif) => motif switch
    {
        FamilyMotif family => new FamilyMotif(family.Family, family.IsJulia),
        NewtonMotif => new NewtonMotif(NewtonMotif.Evenly(3)),
        CopiesMotif copies => new CopiesMotif(copies.Pattern),
        CloudMotif cloud => new CloudMotif(cloud.Attractor is null ? null : CloudMotif.UsualAttractor(cloud.Attractor.Rule)),
        BodyMotif body => new BodyMotif(body.Body is JuliaBody ? new JuliaBody(0) : new Mandelbulb(UsualPower)),
        // If only a number was impossible, the formula stays.
        OwnMotif own when new OwnMotif(own.Formula, own.IsJulia) is { IsPossible: true } readable => readable,
        OwnMotif => new OwnMotif(OwnMotif.UsualFormula),
        _ => throw new NotSupportedException($"Nobody knows what is usual for {motif.GetType().Name}."),
    };

    private const int UsualPower = 8;

    /// <summary>What a few values are called in links.</summary>
    private sealed class Names<T>(params (T Value, string Name)[] all)
    {
        public string Of(T value) => all.First(pair => Equals(pair.Value, value)).Name;

        public bool TryFind(string name, out T value)
        {
            int index = Array.FindIndex(all, pair => pair.Name == name);
            value = all[Math.Max(index, 0)].Value;
            return index >= 0;
        }
    }

    /// <summary>Puts the parts together.</summary>
    /// <param name="width">How much of the plane can be seen. The less it is, the more digits a place needs.</param>
    private sealed class Writer(double width)
    {
        private readonly StringBuilder _text = new(Version);

        // The error is at most half a millionth of the width: a five-hundredth of a pixel, if the picture has 4096.
        private readonly int _decimals = Math.Max(3, 6 - (int)Math.Floor(Math.Log10(width)));

        public void Add(string name, string value, bool isUsual = false)
        {
            if (!isUsual)
            {
                _text.Append('&').Append(name).Append('=').Append(value);
            }
        }

        public void AddWhole(string name, int? number, bool isUsual = false) =>
            Add(name, (number ?? 0).ToString(CultureInfo.InvariantCulture), isUsual || number is null);

        public void AddNumbers(string name, IEnumerable<double> numbers, bool isUsual) =>
            Add(name, string.Join(',', numbers.Select(number => new TwoDoubles(number).ToText(Decimals))), isUsual);

        public void AddPlaces(string name, Complex? place) => AddPlaces(name, [place ?? 0], place is null);

        public void AddPlaces(string name, Complex[] places, bool isUsual) => Add(
            name, string.Join(',', places.Select(place => $"{new TwoDoubles(place.Real).ToText(_decimals)},{new TwoDoubles(place.Imaginary).ToText(_decimals)}")), isUsual);

        public void AddView(View? view)
        {
            if (view is not null)
            {
                Add("x", view.X.ToText(_decimals));
                Add("y", view.Y.ToText(_decimals));

                // With five digits, the edge of a picture with 4096 pixels is right to a fiftieth of a pixel.
                Add("w", view.Width.ToString("G5", CultureInfo.InvariantCulture).Replace('E', 'e'));
            }
        }

        public void AddColours(Colouring colours, bool isUsual) => Add(
            "colours",
            $"{colours.Palette.Key},{new TwoDoubles(colours.Density).ToText(Decimals)},{new TwoDoubles(colours.Shift).ToText(Decimals)}{(colours.HasBands ? Bands : "")}",
            isUsual);

        public override string ToString() => _text.ToString();
    }

    /// <summary>Takes one part after the other out of a link, and notices whether something was not as it should be.</summary>
    private sealed class Reader
    {
        private readonly Dictionary<string, string> _values = new(StringComparer.Ordinal);
        private bool _isExact;

        public Reader(string text, bool isExact)
        {
            _isExact = isExact;
            foreach (string part in text.Split('&', StringSplitOptions.RemoveEmptyEntries))
            {
                string[] pair = part.Split('=', 2);
                _isExact &= pair.Length == 2 && _values.TryAdd(pair[0], pair[^1]);
            }
        }

        /// <summary>True if everything has been understood, and nothing is left over.</summary>
        public bool IsExact => _isExact && _values.Count == 0;

        /// <summary>Something could not be used, and this takes its place.</summary>
        public T Replace<T>(T usual)
        {
            _isExact = false;
            return usual;
        }

        public T Choose<T>(string name, Names<T> names, T usual) =>
            Take(name) is not { } text ? usual : names.TryFind(text, out T value) ? value : Replace(usual);

        public int? Whole(string name) =>
            Take(name) is not { } text ? null
            : int.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int number) ? number : Replace<int?>(null);

        public double? Number(string name) => Numbers(name, 1) is [double number] ? number : null;

        public Complex? Place(string name) => Numbers(name, 2) is [double x, double y] ? new Complex(x, y) : null;

        public Complex[]? Places(string name) => Numbers(name) is { } numbers ? [.. numbers.Chunk(2).Select(pair => new Complex(pair[0], pair[1]))] : null;

        /// <summary>So many numbers, or, without a count, any even number of them.</summary>
        public double[]? Numbers(string name, int? count = null)
        {
            if (Take(name) is not { } text)
            {
                return null;
            }

            TwoDoubles?[] numbers = [.. text.Split(',').Select(ReadNumber)];
            return numbers.All(number => number is not null) && (count is null ? numbers.Length % 2 == 0 : numbers.Length == count)
                ? [.. numbers.Select(number => number!.Value.High)]
                : Replace<double[]?>(null);
        }

        /// <summary>The formula as the app would write it. If it cannot be read, it stays as it is, and the motif is not possible.</summary>
        public string? Formula() =>
            Take("formula") is not { } text ? Replace<string?>(null)
            : Uri.UnescapeDataString(text) is var formula && Formulas.Formula.Read(formula).Formula is { } read ? read.Text : formula;

        public View? View()
        {
            string?[] texts = [Take("x"), Take("y"), Take("w")];
            return texts.All(text => text is null) ? null
                : ReadNumber(texts[0]) is { } x && ReadNumber(texts[1]) is { } y && ReadNumber(texts[2]) is { } width ? new View(x, y, width.High)
                : Replace<View?>(null);
        }

        public Colouring Colours(Colouring usual)
        {
            if (Take("colours") is not { } text)
            {
                return usual;
            }

            bool hasBands = text.EndsWith(Bands, StringComparison.Ordinal);
            return (hasBands ? text[..^Bands.Length] : text).Split(',') is [var key, var first, var second] && Palette.Find(key) is { } palette
                && ReadNumber(first)?.High is >= -Colouring.Densest and <= Colouring.Densest and var density && ReadNumber(second)?.High is >= -1 and <= 1 and var shift
                ? new Colouring(palette, density, shift, hasBands)
                : Replace(usual);
        }

        private static TwoDoubles? ReadNumber(string? text) => TwoDoubles.TryParse(text, out TwoDoubles number) ? number : null;

        private string? Take(string name) => _values.Remove(name, out string? text) ? text : null;
    }
}
