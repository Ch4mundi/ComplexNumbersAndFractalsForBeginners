using System.Numerics;
using System.Text.RegularExpressions;
using Fractals.Core;
using Fractals.Core.Formulas;
using Fractals.Core.Recipes;
using Fractals.Web.Client.Generator;
using Fractals.Web.Client.Interop;
using Fractals.Web.Client.Localization;

namespace Fractals.Web.Tests;

/// <summary>What the workbench makes of a formula that somebody types. Reading and calculating is tested with the library.</summary>
public class OwnFormulaTests
{
    private static readonly PictureSize Desktop = new(1000, 600);
    private static readonly Complex Ring = new(-0.8, 0.156);

    // ---------------------------------------------------------------- how a formula is written

    [TestCase("z^2+c", "z2 + c")]
    [TestCase("2zz+c", "2·z·z + c")]
    [TestCase("z^c^2", "zc2")]
    [TestCase("(z^c)^2", "(zc)2")]
    [TestCase("(z+c)^2", "(z + c)2")]
    [TestCase("z^(c+1)", "zc + 1")]
    [TestCase("sin(z)^2", "sin(z)2")]
    [TestCase("ln((z+1))", "log(z + 1)")]
    [TestCase("a-(b-c)", "a − (b − c)")]
    [TestCase("(a-b)-c", "a − b − c")]
    [TestCase("a+(b*c)", "a + b·c")]
    [TestCase("(a+b)*c", "(a + b)·c")]
    [TestCase("a*(b*c)", "a·(b·c)")]
    [TestCase("1/2z", "(1/2)·z")]
    [TestCase("1/(2z)", "1/(2·z)")]
    [TestCase("a/(b/c)", "a/(b/c)")]
    [TestCase("a/b/c", "(a/b)/c")]
    [TestCase("a/b+c", "a/b + c")]
    [TestCase("-z^2", "−z2")]
    [TestCase("(-z)^2", "(−z)2")]
    [TestCase("-z*c+a", "−z·c + a")]
    [TestCase("a+(-z*c)", "a + (−z·c)")]
    [TestCase("a--b", "a − (−b)")]
    [TestCase("--b", "−(−b)")]
    [TestCase("-(a+b)", "−(a + b)")]
    [TestCase("a*-b", "a·(−b)")]
    [TestCase("e^(pi*i)", "eπ·i")]
    [TestCase("0.00001z", "0.00001·z")]
    [TestCase("1000000z", "1000000·z")]
    public void AFormulaIsWrittenAsItHasBeenUnderstood(string typed, string expected) => Assert.That(TextOf(typed, Lang.En), Is.EqualTo(expected));

    [Test]
    public void NumbersAndLettersLookAsEverywhere()
    {
        Assert.That(FormulaLine.Of(Read("1,5z^2.5"), Lang.De), Is.EqualTo("1,5·<var>z</var><sup>2,5</sup>"));
        Assert.That(FormulaLine.Of(Read("1,5z^2.5"), Lang.En), Is.EqualTo("1.5·<var>z</var><sup>2.5</sup>"));
        Assert.That(FormulaLine.Of(Read("i*sin(e)"), Lang.En), Is.EqualTo("<var>i</var>·sin(<var>e</var>)"));
    }

    // The line is made from the tree alone, and reading it once more leads to the same tree.
    [Test]
    public void WhatIsWrittenMeansTheSame()
    {
        string[] formulas =
        [
            "z^2+c", "2zz+c", "a-(b-c)", "a-b-c", "a*(b*c)", "1/2z", "1/(2z)", "a/(b/c)", "a/b/c", "-z^2", "(-z)^2", "-z*c+a", "a+(-z*c)", "a--b", "--b", "a*-b", "-(a+b)",
            "z^c^2", "(z^c)^2", "z^(c+1)", "sin(z)^2", "(a/b)^c", "-a/b*c", "(-a)*b", "-(a*b)", "2^-z", "a-(-b)/c", "(a-b)/c-z", "conj(z)^2*abs(z)", "z^(1/2)", "(z^3+c)/(z+a)",
        ];
        foreach (string formula in formulas)
        {
            string line = FormulaLine.Of(Read(formula), Lang.En);
            string typed = line.Replace("<var>", "").Replace("</var>", "").Replace("<sup>", "^(").Replace("</sup>", ")").Replace("·", "*").Replace("−", "-").Replace("π", "pi");
            Formula again = Formula.Read(typed).Formula!;
            Complex z = new(0.3, 0.7), c = new(-0.4, 1.1);
            Settings settings = new(new Complex(1.3, -0.2), new Complex(0.6, 0.9));
            Assert.That((again.Next(z, c, settings) - Formula.Read(formula).Formula!.Next(z, c, settings)).Magnitude, Is.LessThan(1e-12), $"{formula}: {typed}");
        }
    }

    // A link brings the formula of a stranger into the page.
    [TestCase("<script>alert(1)</script>")]
    [TestCase("z\" onload=\"x")]
    [TestCase("z&lt;c")]
    [TestCase("sin(z)<var>")]
    public void NothingThatHasBeenTypedGetsIntoThePage(string typed)
    {
        ReadRecipe read = RecipeLink.Read($"1&kind=own&formula={Uri.EscapeDataString(typed)}")!;
        Assert.That(read.IsExact, Is.False);
        Assert.That(((OwnMotif)read.Recipe.Motif).Formula, Is.EqualTo(OwnMotif.UsualFormula));
    }

    // ---------------------------------------------------------------- what the visitor reads about a mistake

    private static readonly Dictionary<MistakeKind, string> s_wrong = new()
    {
        [MistakeKind.Empty] = "", [MistakeKind.NothingAfter] = "z*", [MistakeKind.NothingBefore] = "/z", [MistakeKind.NothingBetween] = "sin()", [MistakeKind.NotClosed] = "(z",
        [MistakeKind.NotOpened] = "z)", [MistakeKind.NoBracketAfterFunction] = "sin z", [MistakeKind.NoSignBefore] = "z2", [MistakeKind.UnknownWord] = "x+z",
        [MistakeKind.UnknownSign] = "z=c", [MistakeKind.NoNumber] = "1.2.3", [MistakeKind.NumberTooLarge] = "2000000", [MistakeKind.TooLong] = new string('z', 200),
        [MistakeKind.TooManyOperations] = new string('z', 80), [MistakeKind.TooManyBrackets] = new string('(', 50),
    };

    [Test]
    public void EveryMistakeHasASentence([Values] MistakeKind kind)
    {
        Mistake mistake = Formula.Read(s_wrong[kind]).Mistake!;
        Assert.That(mistake.Kind, Is.EqualTo(kind));
        foreach (Lang lang in Enum.GetValues<Lang>())
        {
            string sentence = mistake.Sentence(lang);
            Assert.That(sentence, Does.EndWith(".").And.Not.Contain("\"").And.Not.Contain("'"));
            Assert.That(sentence, Has.Length.LessThan(130), "it has to fit into its place");
        }

        Assert.That(mistake.Sentence(Lang.En), Is.Not.EqualTo(mistake.Sentence(Lang.De)));
    }

    [TestCase("z^2 + c*", "After the * a number, a letter or a bracket is missing.", "Nach dem * fehlt eine Zahl, ein Buchstabe oder eine Klammer.")]
    [TestCase("sin(", "After the ( a number, a letter or a bracket is missing.", "Nach der ( fehlt eine Zahl, ein Buchstabe oder eine Klammer.")]
    [TestCase("z2", "Before the 2 a sign is missing. Write ^2 for a power, and *2 for a product.", "Vor der 2 fehlt ein Zeichen. Schreib ^2 für eine Potenz und *2 für ein Produkt.")]
    [TestCase("2000000", "This number is too large. 1,000,000 is the limit.", "Diese Zahl ist zu groß. Möglich ist höchstens 1.000.000.")]
    public void TheSentenceSaysWhatToDo(string typed, string english, string german)
    {
        Mistake mistake = Formula.Read(typed).Mistake!;
        Assert.That((mistake.Sentence(Lang.En), mistake.Sentence(Lang.De)), Is.EqualTo((english, german)));
    }

    // The sentences name everything that can be used, and nothing else.
    [Test]
    public void EveryFunctionIsNamedAndEveryNameIsAFunction()
    {
        foreach (Lang lang in Enum.GetValues<Lang>())
        {
            string sentence = Formula.Read("foo(z)").Mistake!.Sentence(lang);
            string[] named = [.. Regex.Matches(sentence[sentence.LastIndexOf(lang.Pick("use", "sind"), StringComparison.Ordinal)..], "[a-z]+").Select(match => match.Value)];
            Assert.That(named.Except(["use", "sind", "und", "and"]), Is.EquivalentTo(Enum.GetValues<Function>().Select(Formula.NameOf)));
            Assert.That(Enum.GetValues<Function>().Select(Formula.NameOf).Except(Regex.Matches(Mistakes.Possible(lang), "[a-z]+").Select(match => match.Value)), Is.Empty);
        }
    }

    [TestCase("c*sin(z", "c*sin", "(", "z")]
    [TestCase("z + * c", "z +", "", " * c")]
    [TestCase("z^2 + c*sin(z) + 3x + z^4 - c*cos(z)", "…z) + 3", "x", " + z^4 - c…", 11)]
    [TestCase("abcdefghijklmnopq", "", "abcdefghijkl…", "")]
    [TestCase("z😀z", "z", "😀", "z")]
    public void ThePlaceOfTheMistakeIsCutOut(string typed, string before, string marked, string after, int ending = 0)
    {
        (string Before, string Marked, string After) cut = Mistakes.Cut(typed, Formula.Read(typed).Mistake!);
        if (ending > 0)
        {
            Assert.That(cut.Before, Has.Length.EqualTo(ending).And.StartsWith("…").And.EndsWith("+ 3"));
            Assert.That(cut.After, Has.Length.EqualTo(ending).And.EndsWith("…").And.StartsWith(" + z"));
            Assert.That(cut.Marked, Is.EqualTo(marked));
            return;
        }

        Assert.That(cut, Is.EqualTo((before, marked, after)));
    }

    [Test]
    public void AnyMistakeCanBeCutOut()
    {
        string[] parts = ["z", "+", "(", ")", "2", " ", "sin", "x", "😀", "\ud83d", "²", "."];
        Random random = new(1);
        for (int i = 0; i < 20_000; i++)
        {
            string typed = string.Concat(Enumerable.Range(0, random.Next(0, 60)).Select(_ => parts[random.Next(parts.Length)]));
            if (Formula.Read(typed).Mistake is { } mistake)
            {
                (string before, string marked, string after) = Mistakes.Cut(typed, mistake);
                Assert.That(before.Length + marked.Length + after.Length, Is.LessThan(40), typed);
                Assert.That(marked == "", Is.EqualTo(mistake.Length == 0), typed);
                Assert.That(typed, Does.Contain(before.TrimStart('…')).And.Contain(after.TrimEnd('…')).And.Contain(marked.TrimEnd('…')));
            }
        }
    }

    // ---------------------------------------------------------------- the picture

    [Test]
    public void WhateverChangesNothingIsLeftOut()
    {
        OwnMotif map = new("z^2 + a*c", C: Ring, A: 2, Steps: 300), julia = map with { IsJulia = true, Start = Ring };
        Assert.That(Drawing.RuleFor(map), Is.EqualTo(Drawing.RuleFor(map with { C = 1, Steps = null })), "the ring and the steps on a map");
        Assert.That(Drawing.RuleFor(map), Is.Not.EqualTo(Drawing.RuleFor(map with { A = 3 })));
        Assert.That(Drawing.RuleFor(map), Is.Not.EqualTo(Drawing.RuleFor(map with { Start = 0 })));
        Assert.That(Drawing.RuleFor(julia), Is.EqualTo(Drawing.RuleFor(julia with { Start = null })), "every point is a start");
        Assert.That(Drawing.RuleFor(julia), Is.Not.EqualTo(Drawing.RuleFor(julia with { C = 1 })));
        Assert.That(((OwnRule)Drawing.RuleFor(julia with { C = null })).Motif.C, Is.EqualTo(Complex.Zero));
        Assert.That(Drawing.StepsOf(map), Is.EqualTo(300));
        Assert.That(Drawing.RuleFor(map).IsLike(Drawing.RuleFor(map with { Formula = "sin(z)" })));
        Assert.That(Drawing.RuleFor(map).IsLike(Drawing.RuleFor(julia)), Is.False);
    }

    [Test]
    public void TheStillPictureHasTheColoursOfThePath()
    {
        OwnRule rule = (OwnRule)Drawing.RuleFor(new OwnMotif("z^2 + c"));
        Colouring colours = new(Palette.Classic);
        Assert.That(rule.ColourAt(0, 300, colours), Is.Null);
        Fled fled = Formula.Read("z^2 + c").Formula!.Flee(1, 1, default, 300)!.Value;
        Assert.That(rule.ColourAt(1, 300, colours), Is.EqualTo(colours.At(fled.Steps, fled.Smooth)));
        Assert.That(rule.ColourAt(1, 300, colours with { HasBands = true }), Is.EqualTo((colours with { HasBands = true }).At(fled.Steps, fled.Smooth)).And.Not.EqualTo(rule.ColourAt(1, 300, colours)));
    }

    // ---------------------------------------------------------------- the rings

    [TestCase("z^2 + c", "c")]
    [TestCase("z^2 + a*c", "c,a")]
    [TestCase("abs(z) + b", "c,b")]
    [TestCase("a*z^b + c", "c,a,b")]
    public void OnlyTheLettersOfTheFormulaHaveRings(string formula, string rings)
    {
        OwnMotif map = new(formula);
        Assert.That(string.Join(',', Drawing.RingsOf(new Recipe(map)).Keys), Is.EqualTo(rings));
        Assert.That(Drawing.RingsOf(new Recipe(map with { Start = Ring }))["z"], Is.EqualTo(Ring));
        Assert.That(Drawing.RingsOf(new Recipe(map with { Start = Ring, IsJulia = true })).Keys, Has.None.EqualTo("z").And.None.EqualTo("c"), "in a Julia picture, every point is a start");
    }

    [Test]
    public void EachRingMovesItsOwnNumber()
    {
        Recipe recipe = new(new OwnMotif("a*z^b + c", Start: 0));
        var motif = (OwnMotif)recipe.Motif;
        Assert.That(recipe.WithRing("a", Ring).Motif, Is.EqualTo(motif with { A = Ring }));
        Assert.That(recipe.WithRing("b", Ring).Motif, Is.EqualTo(motif with { B = Ring }));
        Assert.That(recipe.WithRing("c", Ring).Motif, Is.EqualTo(motif with { C = Ring }));
        Assert.That(recipe.WithRing("z", Ring).Motif, Is.EqualTo(motif with { Start = Ring }));
        foreach (string name in Drawing.RingsOf(recipe).Keys)
        {
            Assert.That(Drawing.RingsOf(recipe.WithRing(name, Ring))[name], Is.EqualTo(Ring));
        }
    }

    // The ring for c only chooses the small picture. The others are part of the large one, and nothing but the visitor may move them.
    [Test]
    public void OnlyTheRingForCComesBackIntoSight()
    {
        OwnMotif motif = new("z^2 + a*c", C: Ring, Start: Ring, A: 2);
        View far = new(1.5, 1, 0.5);
        Recipe moved = new Recipe(motif).After(far, Desktop, new Area(1.25, 0.85, 1.75, 1.15));
        Assert.That(moved.Motif, Is.EqualTo(motif with { C = null }));
        Assert.That(moved.C, Is.EqualTo(new Complex(1.5, 1)));
    }

    [Test]
    public void SwapLeadsThereAndBack()
    {
        Recipe map = new(new OwnMotif("z^2 + a*c", C: Ring, Start: Ring, A: 2));
        Recipe julia = Drawing.SmallOf(map)!;
        Assert.That(julia.Motif, Is.EqualTo((OwnMotif)map.Motif with { IsJulia = true }));
        Assert.That(julia.Swapped!.Motif, Is.EqualTo(map.Motif));
        foreach (Lang lang in Enum.GetValues<Lang>())
        {
            Assert.That(Names.SmallPicture(julia, lang), Is.Not.EqualTo(Names.SmallPicture(map, lang)));
            Assert.That(Names.SmallPicture(julia, lang), Is.EqualTo(Names.SmallPicture(new Recipe(new FamilyMotif(Family.Mandelbrot, IsJulia: true)), lang)));
        }
    }

    // ---------------------------------------------------------------- another formula

    [Test]
    public void AnotherFormulaKeepsTheViewUnlessItIsDeep()
    {
        Recipe recipe = new(new OwnMotif("z^2 + c", C: Ring, A: 2), new(Palette.Embers), Shape.Usual);
        View near = new(0.5, 0.25, 2), deep = new(0.5, 0.25, 1);
        Recipe next = (recipe with { View = near }).WithFormula("sin(z)");
        Assert.That(next, Is.EqualTo(recipe with { Motif = new OwnMotif("sin(z)", C: Ring, A: 2), View = near }));
        Assert.That((recipe with { View = deep }).WithFormula("sin(z)").View, Is.Null);
        Assert.That(recipe.WithFormula("sin(z)").View, Is.Null);
    }

    private static Term Read(string typed) => Formula.Read(typed).Formula!.Root;

    private static string TextOf(string typed, Lang lang) => Regex.Replace(FormulaLine.Of(Read(typed), lang), "<[^>]+>", "");
}
