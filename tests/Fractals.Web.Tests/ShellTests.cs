using System.Buffers.Binary;
using System.Globalization;
using System.Net;
using System.Reflection;
using System.Text.RegularExpressions;
using Fractals.Core.Formulas;
using Fractals.Core.Recipes;
using Fractals.Web.Client;
using Fractals.Web.Client.Localization;
using Fractals.Web.Content;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Fractals.Web.Tests;

/// <summary>
/// Runs the app as on the server, in the Production environment under /Fractals, and guards the two things that every page
/// depends on: the base path and the language in the address. What needs a browser is tested by the page /en/check itself, together
/// with tools/probe/probe.mjs.
/// </summary>
public class ShellTests
{
    private static readonly string[] StartPages = ["/Fractals/en", "/Fractals/de"];

    private static readonly string[] ChapterPages =
    [
        .. Chapters.All.Where(chapter => chapter.IsPublished)
            .SelectMany(chapter => Enum.GetValues<Lang>().Select(lang => $"/Fractals/{chapter.Href(lang)}")),
    ];

    /// <summary>The chapters that explain something: all but the generator.</summary>
    private static readonly string[] ExplainingPages = [.. ChapterPages.Where(address => !address.EndsWith("/generator", StringComparison.Ordinal))];

    private static readonly string[] GlossaryPages = ["/Fractals/en/glossary", "/Fractals/de/glossary"];

    /// <summary>The pages that somebody may share.</summary>
    private static readonly string[] VisitorPages = [.. StartPages, .. ChapterPages, .. GlossaryPages];

    /// <summary>The last chapter. It has a workbench instead of experiments, and three pictures to rebuild instead of questions.</summary>
    private static readonly string[] GeneratorPages = ["/Fractals/en/generator", "/Fractals/de/generator"];

    private static readonly string[] AllPages = [.. VisitorPages, "/Fractals/en/check", "/Fractals/de/check"];

    // Texts that need no translation: "Start", "220 px", names, and formulas such as "z 2 + c" or "2 + 3i". They contain single letters,
    // but no other words.
    private static readonly Regex Untranslatable = new(@"^(\b(px|ms|km|sin|cos|Start|Clifford Pickover|Peter de Jong|Buddhabrot|Mandelbulb|Newton|Zoom)\b|(?<!\p{L})\p{L}(?!\p{L})|\P{L})*$");

    private WebApplicationFactory<Program> _app = null!;
    private HttpClient _client = null!;

    [OneTimeSetUp]
    public void StartApp()
    {
        _app = new WebApplicationFactory<Program>().WithWebHostBuilder(host => host.UseEnvironment("Production"));
        _client = _app.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("https://localhost"),
        });
    }

    [OneTimeTearDown]
    public void StopApp()
    {
        _client.Dispose();
        _app.Dispose();
    }

    [TestCase("de-DE,de;q=0.9,en;q=0.8", "de")]
    [TestCase("de-AT", "de")]
    [TestCase("en-GB,en;q=0.9,de;q=0.8", "en")]
    [TestCase("en;q=0.3,de;q=0.8", "de", TestName = "Redirect: the weight counts, not the order")]
    [TestCase("fr-FR,fr;q=0.9,de;q=0.5", "de", TestName = "Redirect: German before the default")]
    [TestCase("de;q=0,fr", "en", TestName = "Redirect: q=0 means \"not this one\"")]
    [TestCase("fr", "en")]
    [TestCase("*", "en")]
    [TestCase(null, "en")]
    public async Task BareAddressRedirectsToTheBrowsersLanguage(string? acceptLanguage, string expected)
    {
        using HttpResponseMessage response = await Get("/Fractals/", acceptLanguage);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Found));
        Assert.That(response.Headers.Location?.OriginalString, Is.EqualTo($"/Fractals/{expected}"));
        Assert.That(response.Headers.Vary, Is.EqualTo(new[] { "Accept-Language" }));
    }

    [Test]
    public async Task AddressWithoutTheLastSlashRedirectsToo()
    {
        using HttpResponseMessage response = await Get("/Fractals");

        Assert.That(response.Headers.Location?.OriginalString, Is.EqualTo("/Fractals/en"));
    }

    [TestCase("/Fractals/en", "en", "Turn an arrow, shrink it, and do it again")]
    [TestCase("/Fractals/de", "de", "Drehen, verkleinern und wieder von vorn")]
    [TestCase("/Fractals/DE", "de", "Drehen, verkleinern und wieder von vorn")]
    public async Task StartPageHasItsLanguage(string address, string lang, string heading)
    {
        // The address decides, whatever the browser prefers.
        using HttpResponseMessage response = await Get(address, lang == "en" ? "de" : "en");
        string html = await ReadHtml(response);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(html, Does.Contain($"<html lang=\"{lang}\">"));
        Assert.That(html, Does.Contain("<base href=\"/Fractals/\" />"));
        Assert.That(Texts(html, "h1"), Is.EqualTo(new[] { heading }));
    }

    [TestCase("/Fractals/fr", "de", "de")]
    [TestCase("/Fractals/fr", null, "en")]
    [TestCase("/Fractals/de/no-such-chapter", "en", "de")]
    [TestCase("/Fractals/en/no-such-chapter", "de", "en")]
    public async Task UnknownAddressIsNotFoundInTheRightLanguage(string address, string? acceptLanguage, string lang)
    {
        using HttpResponseMessage response = await Get(address, acceptLanguage);
        string html = await ReadHtml(response);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That(html, Does.Contain($"<html lang=\"{lang}\">"));
        Assert.That(html, Does.Contain(lang == "de" ? "Unter dieser Adresse" : "There is no page at this address"));
        Assert.That(html, Does.Not.Contain("hreflang=\"en\" href=\"http"), "no alternates for a page that does not exist");
    }

    [TestCaseSource(nameof(AllPages))]
    [TestCase("/Fractals/fr")]
    [TestCase("/Fractals/de/no-such-chapter")]
    public async Task NoLinkLeavesTheBasePath(string address)
    {
        using HttpResponseMessage response = await Get(address);
        string html = await ReadHtml(response);
        string withoutBase = Regex.Replace(html, "<base [^>]*>", "");

        // "/en/plane" would leave /Fractals. "//server/..." is a complete address and handled below.
        string[] leaving = Matches(withoutBase, "(?:href|src|srcset|action)\\s*=\\s*[\"']?(/(?!/)[^\"'\\s>]*)");

        Assert.That(Matches(html, "<base [^>]*>"), Has.Length.EqualTo(1));
        Assert.That(Matches(withoutBase, "(?:href|src)=\"([^\"]+)\""), Is.Not.Empty);
        Assert.That(leaving, Is.Empty);
    }

    [TestCaseSource(nameof(AllPages))]
    public async Task NothingIsLoadedFromAnotherServer(string address)
    {
        using HttpResponseMessage response = await Get(address);
        string html = await ReadHtml(response);

        // Everything a browser loads by itself, which excludes <a> and the alternates for search engines.
        string[] loaded =
        [
            .. Matches(html, "<(?:script|img|iframe|source|audio|video)\\b[^>]*\\ssrc=\"([^\"]+)\""),
            .. Matches(html, "<link\\b(?![^>]*rel=\"alternate\")[^>]*\\shref=\"([^\"]+)\""),
        ];

        Assert.That(loaded, Is.Not.Empty);
        Assert.That(loaded.Where(url => url.Contains("//", StringComparison.Ordinal)), Is.Empty);
    }

    [TestCase("/Fractals/en", "de")]
    [TestCase("/Fractals/de", "en")]
    [TestCase("/Fractals/en/glossary", "de/glossary")]
    [TestCase("/Fractals/en/check", "de/check")]
    [TestCase("/Fractals/en/generator", "de/generator")]
    [TestCase("/Fractals/en/no-such-chapter", "de/no-such-chapter")]
    [TestCase("/Fractals/fr", "de")]
    public async Task LanguageSwitchStaysOnThePage(string address, string target)
    {
        using HttpResponseMessage response = await Get(address);
        string html = await ReadHtml(response);

        string link = Matches(html, "(<a class=\"language\"[^>]*>)").Single();

        Assert.That(link, Does.Contain($"href=\"{target}\""));
        Assert.That(link, Does.Contain("data-enhance-nav=\"false\""));
    }

    [TestCaseSource(nameof(AllPages))]
    public async Task AllOtherLinksLeadToPagesInTheSameLanguage(string address)
    {
        using HttpResponseMessage response = await Get(address);
        string language = address.Split('/')[2];

        // "Reload" in the error message is no way to another page.
        string html = Regex.Replace(await ReadHtml(response), "<a (?:class=\"language\"|[^>]*class=\"reload\")[^>]*>", "");

        string[] links = [.. Matches(html, "<a\\b[^>]*\\shref=\"([^\"]*)\"")
            .Where(link => !link.StartsWith("https://", StringComparison.Ordinal))
            .Select(link => "/Fractals/" + link.Split('#')[0])
            .Distinct()];

        Assert.That(links, Is.Not.Empty);
        Assert.That(links, Is.SubsetOf(VisitorPages.Where(page => page.Split('/')[2] == language)), "and never to the self-check");
    }

    [TestCaseSource(nameof(StartPages))]
    public async Task SearchEnginesFindBothLanguages(string address)
    {
        using HttpResponseMessage response = await Get(address);
        string html = await ReadHtml(response);

        Assert.That(html, Does.Contain("<link rel=\"alternate\" hreflang=\"en\" href=\"https://localhost/Fractals/en\" />"));
        Assert.That(html, Does.Contain("<link rel=\"alternate\" hreflang=\"de\" href=\"https://localhost/Fractals/de\" />"));
    }

    [TestCaseSource(nameof(VisitorPages))]
    public async Task SearchEnginesMayIndexThePage(string address)
    {
        using HttpResponseMessage response = await Get(address);

        Assert.That(await ReadHtml(response), Does.Not.Contain("noindex"));
    }

    [TestCase("/Fractals/en/check", "en", "Self-check", "Speed", "One deep picture")]
    [TestCase("/Fractals/de/check", "de", "Selbsttest", "Geschwindigkeit", "Ein tiefes Bild")]
    public async Task CheckPageHasItsLanguageAndStaysOutOfSearchEngines(string address, string lang, string heading, params string[] measured)
    {
        using HttpResponseMessage response = await Get(address, lang == "en" ? "de" : "en");
        string html = await ReadHtml(response);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(html, Does.Contain($"<html lang=\"{lang}\">"));
        Assert.That(Texts(html, "h1"), Is.EqualTo(new[] { heading }));
        Assert.That(Texts(html, "dt"), Is.EqualTo(measured));
        Assert.That(html, Does.Match("<meta name=\"robots\" content=\"noindex\" ?/?>"));
    }

    // The page arrives with its first picture described, and nothing can be pressed before the browser is ready for it.
    [TestCaseSource(nameof(GeneratorPages))]
    public async Task TheWorkbenchWaitsForTheBrowser(string address)
    {
        using HttpResponseMessage response = await Get(address);
        string html = await ReadHtml(response);

        Assert.That(Matches(html, "(<fieldset[^>]*data-demo=\"generator\"[^>]*>)").Single(), Does.Contain("data-ready=\"false\"").And.Match(@"\bdisabled\b(?!=""false"")"));
        Assert.That(Matches(html, "<button[^>]*aria-pressed=\"true\"[^>]*id=\"(kind-[^\"]*)\"|<button[^>]*id=\"(kind-[^\"]*)\"[^>]*aria-pressed=\"true\""), Has.Length.EqualTo(1));
        Assert.That(Matches(html, "(<noscript\\b)"), Is.Not.Empty);

        string[] images = Matches(html, "<img[^>]*\\ssrc=\"(images/generator/[^\"]*)\"");
        Assert.That(images, Has.Length.EqualTo(6 + 5));
        foreach (string image in images.Distinct())
        {
            using HttpResponseMessage picture = await Get($"/Fractals/{image}");
            Assert.That(picture.StatusCode, Is.EqualTo(HttpStatusCode.OK), image);
        }
    }

    [Test]
    public async Task CheckPageShowsNoResultBeforeTheBrowserHasRunTheTest()
    {
        using HttpResponseMessage response = await Get("/Fractals/en/check");
        string html = await ReadHtml(response);

        Assert.That(Matches(html, "data-result=\"([^\"]*)\""), Is.EqualTo(new[] { "running" }));
        Assert.That(Matches(html, "data-check=\"([^\"]*)\""), Is.EqualTo(new[] { "numbers", "plane", "card", "deep", "speed", "version" }));
        Assert.That(Matches(html, "data-state=\"([^\"]*)\""), Has.All.EqualTo("waiting"));
    }

    [TestCaseSource(nameof(VisitorPages))]
    public async Task ASharedLinkHasAPreviewInTheLanguageOfThePage(string address)
    {
        using HttpResponseMessage response = await Get(address);
        string html = await ReadHtml(response);
        bool isGerman = address.Split('/')[2] == "de";

        Assert.That(Property("title"), Is.EqualTo(Texts(html, "title").Single()));
        Assert.That(Property("description"), Is.EqualTo(Matches(html, "<meta name=\"description\" content=\"([^\"]*)\"").Single()).And.Length.InRange(50, 300));
        Assert.That(Property("locale"), Is.EqualTo(isGerman ? "de_DE" : "en_GB"));
        Assert.That(Property("site_name"), Is.EqualTo(isGerman ? "Fraktale für Einsteiger" : "Fractals for Beginners"));
        string picture = address.EndsWith("/generator", StringComparison.Ordinal) ? "preview-generator" : "preview";
        Assert.That(Property("image"), Is.EqualTo($"https://localhost/Fractals/{picture}-{(isGerman ? "de" : "en")}.jpg"));
        Assert.That(Property("image:alt"), Does.Contain(isGerman ? "und daneben: " : "and beside it: "));

        string Property(string name) => Matches(html, $"<meta property=\"og:{name}\" content=\"([^\"]*)\"").Single();
    }

    [TestCaseSource(nameof(VisitorPages))]
    public async Task ThePreviewIsOnTheServerThatWasAskedForThePage(string address)
    {
        using HttpClient visitor = _app.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://www.example.org") });
        string html = WebUtility.HtmlDecode(await visitor.GetStringAsync(new Uri(address, UriKind.Relative)));
        string[] complete = Matches(html, "<(?:meta|link)\\b[^>]*(?:content|href)=\"([a-z]+://[^\"]*)\"");

        Assert.That(complete, Has.Length.EqualTo(3), "both languages for search engines, and the picture");
        Assert.That(complete, Has.All.StartsWith("https://www.example.org/Fractals/"));
    }

    [TestCase("/Fractals/en/check")]
    [TestCase("/Fractals/de/check")]
    [TestCase("/Fractals/fr")]
    [TestCase("/Fractals/de/no-such-chapter")]
    [TestCase("/Fractals/Error")]
    public async Task WhatNobodyShouldShareHasNoPreview(string address)
    {
        using HttpResponseMessage response = await Get(address);

        Assert.That(await ReadHtml(response), Does.Not.Contain("og:"));
    }

    [TestCase("preview-en.jpg", 1200, 630)]
    [TestCase("preview-de.jpg", 1200, 630)]
    [TestCase("preview-generator-en.jpg", 1200, 630)]
    [TestCase("preview-generator-de.jpg", 1200, 630)]
    [TestCase("icon-180.png", 180, 180)]
    public async Task ThePicturesExistInTheRightSize(string file, int width, int height)
    {
        using HttpResponseMessage response = await Get($"/Fractals/{file}");
        byte[] picture = await response.Content.ReadAsByteArrayAsync();

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(response.Content.Headers.ContentType?.MediaType, Is.EqualTo(file.EndsWith("png", StringComparison.Ordinal) ? "image/png" : "image/jpeg"));
        Assert.That(SizeOf(picture), Is.EqualTo((width, height)));
        Assert.That(picture, Has.Length.LessThan(150_001), "some programs show no picture if it takes too long to load");
    }

    [TestCaseSource(nameof(AllPages))]
    public async Task ThereIsAnIconForTheHomeScreenOfAPhone(string address)
    {
        using HttpResponseMessage response = await Get(address);
        string icon = Matches(await ReadHtml(response), "<link rel=\"apple-touch-icon\" href=\"([^\"]*)\"").Single();
        using HttpResponseMessage picture = await Get($"/Fractals/{icon}");

        Assert.That(picture.Content.Headers.ContentType?.MediaType, Is.EqualTo("image/png"));
    }

    /// <summary>A PNG has its size at a fixed place. In a JPEG, it is in the part that starts with FF C0 or FF C2, behind some others.</summary>
    private static (int Width, int Height) SizeOf(byte[] picture)
    {
        if (picture[0] == 0x89)
        {
            return (BinaryPrimitives.ReadInt32BigEndian(picture.AsSpan(16)), BinaryPrimitives.ReadInt32BigEndian(picture.AsSpan(20)));
        }

        int part = 2;
        while (picture[part + 1] is not (0xC0 or 0xC2))
        {
            part += 2 + BinaryPrimitives.ReadUInt16BigEndian(picture.AsSpan(part + 2));
        }

        return (BinaryPrimitives.ReadUInt16BigEndian(picture.AsSpan(part + 7)), BinaryPrimitives.ReadUInt16BigEndian(picture.AsSpan(part + 5)));
    }

    // The other tests take the chapters from the list, so without this one a missing chapter would go unnoticed.
    [Test]
    public void AllElevenChaptersAreInTheList()
    {
        string[] slugs = [.. Chapters.All.Select(chapter => chapter.Slug)];

        Assert.That(slugs, Is.EqualTo(new[]
        {
            "turning-numbers", "plane", "multiplying", "copies", "again", "julia", "mandelbrot", "newton", "clouds", "space", "generator",
        }));
        Assert.That(Chapters.Number("generator"), Is.EqualTo(11));
    }

    [TestCase(Lang.En, "coming soon")]
    [TestCase(Lang.De, "demnächst")]
    public async Task StartPageAndMenuListEveryChapterAndLinkOnlyPublishedOnes(Lang lang, string announcement)
    {
        using HttpResponseMessage response = await Get($"/Fractals/{lang.Code()}");
        string html = await ReadHtml(response);
        string menu = Matches(html, "(?s)<header[^>]*>(.*?)</header>").Single();
        string list = Matches(html, "(?s)<section class=\"chapters[^>]*>(.*?)</section>").Single();

        Assert.Multiple(() =>
        {
            foreach (Chapter chapter in Chapters.All)
            {
                Assert.That(list, Does.Contain(chapter.Summary(lang)));
                foreach (string place in new[] { menu, list })
                {
                    Assert.That(place, Does.Contain($">{chapter.Title(lang)}"));
                    Assert.That(place.Contains($"href=\"{chapter.Href(lang)}\"", StringComparison.Ordinal), Is.EqualTo(chapter.IsPublished), chapter.Slug);
                }
            }

            int announced = Chapters.All.Count(chapter => !chapter.IsPublished);
            Assert.That(Regex.Count(menu, announcement), Is.EqualTo(announced));
            Assert.That(Regex.Count(list, announcement), Is.EqualTo(announced));
        });
    }

    [Test]
    public async Task EveryPublishedChapterHasAPageInBothLanguages()
    {
        foreach (string address in ChapterPages)
        {
            using HttpResponseMessage response = await Get(address);
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), address);
        }
    }

    // The same order in every chapter: experiments, three questions with closed answers, a closed formula, and a short summary.
    [TestCaseSource(nameof(ExplainingPages))]
    public async Task EveryChapterHasExperimentsQuestionsAndAClosedFormula(string address)
    {
        using HttpResponseMessage response = await Get(address);
        string html = await ReadHtml(response);
        bool isGerman = address.Split('/')[2] == "de";
        Chapter chapter = Chapters.All.Single(chapter => address.EndsWith("/" + chapter.Slug, StringComparison.Ordinal));

        Assert.That(Texts(html, "h1"), Is.EqualTo(new[] { chapter.Title(isGerman ? Lang.De : Lang.En) }));

        string[] demos = Matches(html, "(<fieldset[^>]*data-demo[^>]*>)");
        Assert.That(demos, Is.Not.Empty);
        Assert.That(demos, Has.All.Contain("data-ready=\"false\"").And.All.Contain(" disabled"), "nothing works before WebAssembly has started");
        Assert.That(demos, Has.All.Match($"aria-label=\"Experiment: {(isGerman ? "[A-ZÄÖÜ]" : "[a-z]")}"));
        Assert.That(Matches(html, "(<noscript>)"), Has.Length.GreaterThanOrEqualTo(demos.Length));

        string main = Matches(html, "(?s)<main[^>]*>(.*)</main>").Single();
        string questions = Matches(main, "(?s)<ol class=\"questions\">(.*?)</ol>").Single();
        Assert.That(Matches(questions, "(<li>)"), Has.Length.EqualTo(3));
        Assert.That(Texts(questions, "summary"), Is.EqualTo(Enumerable.Repeat(isGerman ? "Antwort" : "Answer", 3)));
        Assert.That(main, Does.Not.Match("<details[^>]*\\sopen"));

        string open = Regex.Replace(main, "(?s)<details.*?</details>", "");
        Assert.That(main, Does.Contain("<math display=\"block\""));
        Assert.That(open, Does.Not.Contain("<math display=\"block\""), "formulas are folded up");
        Assert.That(Texts(main, "h2")[^1], Is.EqualTo(isGerman ? "Kurz gesagt" : "In short"));
    }

    // The solutions stay closed, and each of them leads to the picture that is shown. So does every other link in the text.
    [TestCaseSource(nameof(GeneratorPages))]
    public async Task TheGeneratorHasThreePicturesToRebuild(string address)
    {
        using HttpResponseMessage response = await Get(address);
        string main = Matches(await ReadHtml(response), "(?s)<main[^>]*>(.*)</main>").Single();
        bool isGerman = address.Split('/')[2] == "de";

        Assert.That(Texts(main, "h1"), Is.EqualTo(new[] { isGerman ? "Fraktal-Generator" : "Fractal generator" }));
        Assert.That(Texts(main, "h2")[^1], Is.EqualTo(isGerman ? "Kurz gesagt" : "In short"));

        string[] riddles = Matches(Matches(main, "(?s)<ol class=\"questions\"[^>]*>(.*?)</ol>").Single(), "(?s)<li\\b[^>]*>(.*?)</li>");
        Assert.That(riddles, Has.Length.EqualTo(Riddle.All.Count));
        foreach ((string text, Riddle riddle) in riddles.Zip(Riddle.All))
        {
            string open = Regex.Replace(text, "(?s)<details.*?</details>", "");
            Assert.That(Texts(text, "summary"), Is.EqualTo(new[] { isGerman ? "Lösung" : "Solution" }));
            Assert.That(text, Does.Not.Match("<details[^>]*\\sopen"));
            Assert.That(open, Does.Not.Contain("generator#"), "no link gives the solution away");
            Assert.That(RecipesIn(text), Is.EqualTo(new[] { riddle.Recipe }));
            Assert.That(open, Does.Contain($"src=\"images/rebuild/{riddle.Key}.webp\"").And.Match("alt=\"[^\"]{40,}\""));
            using HttpResponseMessage image = await Get($"/Fractals/images/rebuild/{riddle.Key}.webp");
            Assert.That(image.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        }

        string after = main[main.LastIndexOf("</ol>", StringComparison.Ordinal)..];
        Assert.That(RecipesIn(after), Is.EquivalentTo((Recipe[])[.. Suggestion.All, ReadyMade.All.Single(picture => picture.Key == "ship").Recipe]));
        Assert.That(Matches(after, "(<a href=\"[^\"]*generator#[^>]*>)"), Has.All.Contain("data-enhance-nav=\"false\""), "or the workbench would not notice");
    }

    // Whoever wants to write a formula finds everything in the table that can be read, and nothing else.
    [TestCaseSource(nameof(GeneratorPages))]
    public async Task EveryWordForAFormulaIsInTheTable(string address)
    {
        using HttpResponseMessage response = await Get(address);
        string[] rows = Texts(Matches(await ReadHtml(response), "(?s)(<table class=\"words\".*?</table>)")[0], "th");
        string[] words = [.. rows[2..].SelectMany(row => Matches(row, @"([a-z]+)(?!\w)")).Distinct()];

        Assert.That(words, Is.EquivalentTo((string[])["z", "c", "a", "b", "i", "pi", "e", .. Enum.GetValues<Function>().Select(Formula.NameOf)]));
        Assert.That(words.Except(["z"]).Select(word => Formula.Read(word is "a" or "b" or "c" or "i" or "pi" or "e" ? word : $"{word}(z)").Mistake), Has.All.Null);
    }

    // The example is taken apart in the table below it, one line for each part.
    [TestCaseSource(nameof(GeneratorPages))]
    public async Task TheExampleOfALinkIsARealOne(string address)
    {
        using HttpResponseMessage response = await Get(address);
        string html = await ReadHtml(response);
        string recipe = RecipeLink.Write(ReadyMade.All.Single(picture => picture.Key == "ship").Recipe);
        string shown = Texts(html, "code").Single().Replace(" ", "");
        string[] rows = Texts(Matches(html, "(?s)(<table class=\"words\".*?</table>)")[1], "th");

        Assert.That(shown, Is.EqualTo(recipe));
        Assert.That(string.Join('&', rows[2..]).Replace(", ", "&").Replace("= ", "="), Is.EqualTo(recipe));
        Assert.That(html, Does.Match($@"\b{recipe.Length} (characters|Zeichen)\b"));
    }

    // The experiments with a picture lead into the generator. Before WebAssembly has started, they show their first picture, and so does the link.
    [TestCase("copies")]
    [TestCase("again")]
    [TestCase("julia")]
    [TestCase("mandelbrot")]
    [TestCase("newton")]
    [TestCase("clouds")]
    [TestCase("space")]
    public async Task TheChaptersLeadIntoTheGenerator(string slug)
    {
        foreach (Lang lang in Enum.GetValues<Lang>())
        {
            using HttpResponseMessage response = await Get($"/Fractals/{lang.Code()}/{slug}");
            string html = await ReadHtml(response);
            Assert.That(RecipesIn(html), Has.Length.EqualTo(1));
            Assert.That(Matches(html, "<a href=\"([^\"#]*)#1&"), Is.EqualTo(new[] { $"{lang.Code()}/generator" }));
        }
    }

    // Nothing in this course is a matter of course, and nothing is magic. And visitors read "experiment", never "demo".
    [TestCaseSource(nameof(VisitorPages))]
    public async Task NoTextMakesTheReaderFeelSmall(string address)
    {
        using HttpResponseMessage response = await Get(address);
        string text = Regex.Replace(Matches(await ReadHtml(response), "(?s)<main[^>]*>(.*)</main>").Single(), "<[^>]*>", " ");

        Assert.That(text, Does.Not.Match(address.Split('/')[2] == "de"
            ? @"(?i)\b(einfach|natürlich|offensichtlich|selbstverständlich|bekanntlich|trivial|trick\w*|magi\w*|zauber\w*|demos?)\b"
            : @"(?i)\b(simply|obviously|of course|clearly|trivial|easy|tricks?|magic\w*|demos?)\b"));
    }

    [TestCaseSource(nameof(VisitorPages))]
    public async Task ApostrophesAreCurlyLikeTheQuotationMarks(string address)
    {
        using HttpResponseMessage response = await Get(address);
        string text = Regex.Replace(Matches(await ReadHtml(response), "(?s)<main[^>]*>(.*)</main>").Single(), "<[^>]*>", " ");

        Assert.That(Matches(text, @"(\w*\w['""]\w+)"), Is.Empty);
    }

    [Test]
    public async Task EveryNewWordIsInTheGlossaryAndTheOtherWayRound()
    {
        foreach (Lang lang in Enum.GetValues<Lang>())
        {
            var explained = new List<string>();
            foreach (Chapter chapter in Chapters.All.Where(chapter => chapter.IsPublished))
            {
                using HttpResponseMessage response = await Get($"/Fractals/{chapter.Href(lang)}");
                string html = await ReadHtml(response);
                Assert.That(Regex.Count(html, "<dfn"), Is.EqualTo(Regex.Count(html, "<dfn id=\"[a-z-]+\">")), "every word has a name to link to");
                explained.AddRange(Matches(html, "<dfn id=\"([^\"]+)\"").Select(id => $"{chapter.Slug}#{id}"));
            }

            Assert.That(Glossary.All.Select(entry => $"{entry.Slug}#{entry.Id}"), Is.EquivalentTo(explained));
            Assert.That(Glossary.All.Select(entry => entry.Text(lang).Split(' ').Length), Has.All.InRange(8, 35));
        }
    }

    // In the experiment before it, the visitor should find the quarter turn alone.
    [TestCase("/Fractals/en/turning-numbers", "Beside the number line")]
    [TestCase("/Fractals/de/turning-numbers", "Neben der Zahlengeraden")]
    public async Task ChapterOneDoesNotNameITooEarly(string address, string nextHeading)
    {
        using HttpResponseMessage response = await Get(address);
        string main = Matches(await ReadHtml(response), "(?s)<main[^>]*>(.*)</main>").Single();
        string before = main[..main.IndexOf($">{nextHeading}<", StringComparison.Ordinal)];

        Assert.That(Matches(before, "data-demo=\"([^\"]*)\""), Is.EqualTo(new[] { "multiply", "twice" }));
        Assert.That(Regex.Replace(before, "<[^>]*>", " "), Does.Not.Match(@"(?<!\p{L})i(?!\p{L})|(?i)imagin|quarter|viertel"));
    }

    [Test]
    public void EveryPageAddressStartsWithTheLanguage()
    {
        string[] errorPages = ["/not-found", "/Error"];
        string[] addresses = typeof(Program).Assembly.GetTypes()
            .SelectMany(type => type.GetCustomAttributes<RouteAttribute>())
            .Select(route => route.Template)
            .Except(errorPages)
            .ToArray();

        Assert.That(addresses, Is.Not.Empty);
        Assert.That(addresses, Has.All.Match("^" + Regex.Escape("/{LangCode:regex(^(en|de)$)}") + "(/|$)"));
    }

    [Test]
    public void ChapterAddressesAreUniqueAndSimple()
    {
        string[] slugs = Chapters.All.Select(chapter => chapter.Slug).ToArray();

        Assert.That(slugs, Is.Unique);
        Assert.That(slugs, Has.All.Match("^[a-z]+(-[a-z]+)*$"));
    }

    [Test]
    public void PreviousAndNextSkipUnpublishedChapters()
    {
        Chapter[] list = [Example("a", true), Example("b", false), Example("c", true), Example("d", false)];

        Assert.That(Chapters.Neighbour(list, "c", -1)?.Slug, Is.EqualTo("a"));
        Assert.That(Chapters.Neighbour(list, "a", +1)?.Slug, Is.EqualTo("c"));
        Assert.That(Chapters.Neighbour(list, "a", -1), Is.Null);
        Assert.That(Chapters.Neighbour(list, "c", +1), Is.Null);
        Assert.That(() => Chapters.Neighbour(list, "typo", +1), Throws.InvalidOperationException);

        static Chapter Example(string slug, bool isPublished) => new(slug, Part.Repetition, slug, slug, slug, slug, isPublished);
    }

    // An empty glossary would disappoint everybody who follows a link to it.
    [TestCaseSource(nameof(AllPages))]
    public async Task TheGlossaryIsLinkedAsSoonAsItHasWords(string address)
    {
        using HttpResponseMessage response = await Get(address);
        string html = await ReadHtml(response);
        string link = $"href=\"{address.Split('/')[2]}/glossary\"";
        bool hasWords = Glossary.All.Count > 0;

        Assert.That(Matches(html, "(?s)<header[^>]*>(.*?)</header>").Single().Contains(link, StringComparison.Ordinal), Is.EqualTo(hasWords));
        Assert.That(Matches(html, "(?s)<footer[^>]*>(.*?)</footer>").Single().Contains(link, StringComparison.Ordinal), Is.EqualTo(hasWords));
        if (StartPages.Contains(address))
        {
            Assert.That(Matches(html, "(?s)<section class=\"chapters[^>]*>(.*?)</section>").Single().Contains(link, StringComparison.Ordinal), Is.EqualTo(hasWords));
        }
    }

    [Test]
    public async Task NoTextIsTheSameInBothLanguages()
    {
        foreach (string page in AllPages.Where(address => address.Split('/')[2] == "en"))
        {
            string[] english = await ReadTexts(page);
            string[] german = await ReadTexts(page.Replace("/en", "/de"));

            Assert.That(english, Is.Not.Empty);
            Assert.That(german, Has.Length.EqualTo(english.Length), "every text exists in both languages");
            Assert.That(english.Intersect(german).Where(text => !Untranslatable.IsMatch(text)), Is.Empty, page);
            // Also a sentence in the middle of a text that is translated otherwise. One word, like "Experiment:", is no sentence.
            Assert.That(Sentences(english).Intersect(Sentences(german)).Where(text => !Untranslatable.IsMatch(text)), Is.Empty, page);
        }

        static IEnumerable<string> Sentences(string[] texts) => texts
            .SelectMany(text => Regex.Split(text, @"(?<=[.!?:])\s+")).Where(sentence => sentence.Contains(' '));

        async Task<string[]> ReadTexts(string address)
        {
            using HttpResponseMessage response = await Get(address);
            string html = Matches(await ReadHtml(response), "(?s)<main[^>]*>(.*)</main>").Single();
            html = Regex.Replace(html, "(?s)<span lang=\"en\"[^>]*>.*?</span>", ""); // the German glossary also names the English word
            string[] tags = ["h1", "h2", "h3", "p", "li", "dt", "dd", "summary", "label", "legend", "button", "figcaption", "strong", "small", "dfn"];
            return [.. tags.SelectMany(tag => Texts(html, tag)), .. Matches(html, "aria-(?:label|valuetext)=\"([^\"]*)\"")];
        }
    }

    // It is there at once because it needs nothing from WebAssembly, and it has to stay like that.
    [TestCaseSource(nameof(StartPages))]
    [TestCaseSource(nameof(GlossaryPages))]
    public async Task PagesWithoutAnExperimentNeedNoWebAssembly(string address)
    {
        using HttpResponseMessage response = await Get(address);

        Assert.That(await ReadHtml(response), Does.Not.Contain("<!--Blazor:{\"type\":\"webassembly\""));
    }

    // The first arrow begins at 0, and the plant has to stand exactly on the lower edge of the board.
    [TestCaseSource(nameof(StartPages))]
    public async Task ThePlantStandsOnTheEdgeAndIsNotTooHeavy(string address)
    {
        using HttpResponseMessage response = await Get(address);
        string html = await ReadHtml(response);
        double[] frame = [.. Matches(html, "<svg viewBox=\"([^\"]*)\"").Single().Split(' ').Select(number => double.Parse(number, CultureInfo.InvariantCulture))];

        Assert.That(frame, Has.Length.EqualTo(4));
        Assert.That(frame[1] + frame[3], Is.Zero.Within(1e-9));
        Assert.That(Matches(html, "<path class=\"first\" d=\"([^\"]*)\"").Single(), Does.StartWith("M0 0l0 -100"));
        Assert.That(Matches(html, "(<g class=\"round\")"), Has.Length.InRange(10, 30));
        Assert.That(html, Has.Length.LessThan(90_000));
    }

    [TestCase("js/menu.js")]
    [TestCase("js/card.js")]
    [TestCase("js/cloud.js")]
    [TestCase("js/file.js")]
    [TestCase("js/fold.js")]
    [TestCase("js/fractal.js")]
    [TestCase("js/keys.js")]
    [TestCase("js/motion.js")]
    [TestCase("js/plane.js")]
    [TestCase("js/scale.js")]
    [TestCase("js/shaders.js")]
    [TestCase("js/sharing.js")]
    [TestCase("js/tiles.js")]
    [TestCase("js/turn.js")]
    [TestCase("js/voice.js")]
    [TestCase("js/workbench.js")]
    public async Task ScriptsAreServedUnderTheAddressInTheImportMap(string file)
    {
        using HttpResponseMessage page = await Get("/Fractals/en");
        string html = await ReadHtml(page);

        // "./js/menu.js": "./js/menu.abc123.js". The browser looks here when C# or a script asks for the file.
        string address = Matches(html, $"\"\\./{Regex.Escape(file)}\":\\s*\"\\./([^\"]+)\"").Single();
        using HttpResponseMessage script = await Get($"/Fractals/{address}");

        Assert.That(address, Is.Not.EqualTo(file), "the name contains the hash, so that an update reaches every browser");
        Assert.That(script.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(script.Content.Headers.ContentType?.MediaType, Is.EqualTo("text/javascript"));
        Assert.That(await script.Content.ReadAsStringAsync(), Does.Not.Match("(?:from|import)\\s*\\(?[\"']https?:"));
    }

    // The menu opens without any script. The script only adds how it closes, so it must neither be missing nor hold up the page.
    [TestCaseSource(nameof(AllPages))]
    public async Task EveryPageHasTheMenuAndTheScriptsForMenuAndFolds(string address)
    {
        using HttpResponseMessage response = await Get(address);
        string html = await ReadHtml(response);

        Assert.That(Matches(html, "(?s)<header[^>]*>.*?<details[^>]*>\\s*<summary[^>]*>[^<]+</summary>\\s*(<nav)"), Has.Length.EqualTo(1));
        Assert.That(Matches(html, "<script type=\"module\" src=\"(js/menu\\.[^\"]+\\.js)\"></script>"), Has.Length.EqualTo(1));
        Assert.That(Matches(html, "<script type=\"module\" src=\"(js/fold\\.[^\"]+\\.js)\"></script>"), Has.Length.EqualTo(1));
    }

    // A sentence that changes many times a second must not be read aloud directly. The script passes on what is left when nothing changes any more.
    [TestCaseSource(nameof(AllPages))]
    public async Task ExperimentsAreReadAloudInOnePlace(string address)
    {
        using HttpResponseMessage response = await Get(address);
        string html = await ReadHtml(response);
        string[] sentences = Matches(html, "<p class=\"reading\"([^>]*)>");

        Assert.That(Matches(html, "<p id=\"voice\" class=\"[^\"]+\" role=\"status\"[^>]*>([^<]*)</p>"), Is.EqualTo((string[])[""]), "it says nothing by itself");
        Assert.That(Matches(html, "<script type=\"module\" src=\"(js/voice\\.[^\"]+\\.js)\"></script>"), Has.Length.EqualTo(1));
        Assert.That(sentences, Has.All.Not.Contain("role=").And.All.Not.Contain("aria-live"));
        Assert.That(sentences, Has.Length.AtLeast(Matches(html, "(<fieldset class=\"experiment[ \"])").Length), "every experiment has a sentence");
    }

    // The Tab key reaches rings and pictures, and nobody could see that the arrow keys move them.
    [TestCase("en", "The arrow keys move the ring.", "The arrow keys move the picture, +\u00a0and\u00a0\u2212 zoom, and 0 leads back to the start.")]
    [TestCase("de", "Die Pfeiltasten bewegen den Ring.", "Die Pfeiltasten bewegen das Bild, +\u00a0und\u00a0\u2212 zoomen, und 0 führt zurück zum Anfang.")]
    public async Task ThereIsAHintForTheKeys(string language, string ring, string picture)
    {
        foreach (string address in AllPages.Where(address => address.Split('/')[2] == language))
        {
            using HttpResponseMessage response = await Get(address);
            string html = await ReadHtml(response);

            Assert.That(Matches(html, "<p id=\"keys\" hidden data-ring=\"([^\"]+)\""), Is.EqualTo((string[])[ring]));
            Assert.That(Matches(html, "<p id=\"keys\"[^>]+ data-picture=\"([^\"]+)\""), Is.EqualTo((string[])[picture]));
            Assert.That(Matches(html, "<script type=\"module\" src=\"(js/keys\\.[^\"]+\\.js)\"></script>"), Has.Length.EqualTo(1));
        }
    }

    // On a small phone, these have more controls than fit below their picture. So it stays in view, see app.css.
    [TestCase("mandelbrot", "deep")]
    [TestCase("clouds", "cloud")]
    [TestCase("space", "bulb", "knife")]
    public async Task ThePictureStaysWhereThereAreManyControls(string chapter, params string[] experiments)
    {
        foreach (string language in (string[])["en", "de"])
        {
            using HttpResponseMessage response = await Get($"/Fractals/{language}/{chapter}");
            string html = await ReadHtml(response);

            Assert.That(Matches(html, "<fieldset class=\"experiment pinned\" data-demo=\"([^\"]+)\""), Is.EqualTo(experiments));
        }
    }

    [Test]
    public void ServerAndClientHaveTheSameVersion()
    {
        string version = AppVersion.Of(typeof(Program).Assembly);

        Assert.That(version, Does.Match(@"^\d+\.\d+\.\d+( \([0-9a-f]{7}\))?$"));
        Assert.That(AppVersion.Of(typeof(AppVersion).Assembly), Is.EqualTo(version));
    }

    [Test]
    public void NumbersFollowTheLanguageOfThePage()
    {
        Assert.That(Lang.En.Format(1234.5, "N2"), Is.EqualTo("1,234.50"));
        Assert.That(Lang.De.Format(1234.5, "N2"), Is.EqualTo("1.234,50"));
        Assert.That(Lang.En.Format(0.5), Is.EqualTo("0.5"));
        Assert.That(Lang.De.Format(0.5), Is.EqualTo("0,5"));
        Assert.That(Lang.En.Format(-2) + Lang.De.Format(-0.5, "0.0"), Is.EqualTo("\u22122\u22120,5"), "a real minus sign, not a hyphen");
    }

    [TestCase(0, "0", "0")]
    [TestCase(9_999, "9999", "9999")]
    [TestCase(10_000, "10,000", "10.000")]
    [TestCase(268_435_456, "268,435,456", "268.435.456")]
    public void OnlyNumbersWithFiveDigitsHaveASeparator(long value, string english, string german)
    {
        Assert.That(Lang.En.Count(value), Is.EqualTo(english));
        Assert.That(Lang.De.Count(value), Is.EqualTo(german));
    }

    [TestCase(0, "0")]
    [TestCase(0.0714, "0.071")]
    [TestCase(0.0996, "0.10")]
    [TestCase(0.35, "0.35")]
    [TestCase(1, "1.0")]
    [TestCase(1.449, "1.4")]
    [TestCase(9.96, "10")]
    [TestCase(15.4, "15")]
    [TestCase(99.6, "100")]
    [TestCase(1_234, "1200")]
    [TestCase(23_456, "23,000")]
    public void MeasuredNumbersHaveTwoDigits(double value, string expected) =>
        Assert.That(Lang.En.Rough(value), Is.EqualTo(expected));

    [TestCase(0.25, "0.25", "0,25")]
    [TestCase(1, "1.0", "1,0")]
    [TestCase(25_400, "25,000", "25.000")]
    [TestCase(994_000, "990,000", "990.000")]
    [TestCase(996_000, "1.0 million", "1,0 Millionen")]
    [TestCase(48_900_000, "49 million", "49 Millionen")]
    [TestCase(2.5e9, "2.5 billion", "2,5 Milliarden")]
    [TestCase(1e13, "10 trillion", "10 Billionen")]
    public void LargeNumbersGetAWord(double value, string english, string german)
    {
        Assert.That(Lang.En.Large(value), Is.EqualTo(english.Replace(' ', '\u00A0')));
        Assert.That(Lang.De.Large(value), Is.EqualTo(german.Replace(' ', '\u00A0')));
    }

    [TestCase(0.0714, "0.071 ms", "0,071 ms")]
    [TestCase(994, "990 ms", "990 ms")]
    [TestCase(996, "1.0 seconds", "1,0 Sekunden")]
    [TestCase(100_000, "100 seconds", "100 Sekunden")]
    [TestCase(180_000, "3.0 minutes", "3,0 Minuten")]
    [TestCase(17 * 3_600_000.0, "17 hours", "17 Stunden")]
    [TestCase(5.5 * 24 * 3_600_000, "5.5 days", "5,5 Tage")]
    public void TimesHaveTheUnitThatSuitsThem(double milliseconds, string english, string german)
    {
        Assert.That(Lang.En.Duration(milliseconds).Replace('\u00A0', ' '), Is.EqualTo(english));
        Assert.That(Lang.De.Duration(milliseconds).Replace('\u00A0', ' '), Is.EqualTo(german));
    }

    private async Task<HttpResponseMessage> Get(string address, string? acceptLanguage = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, address);
        if (acceptLanguage is not null)
        {
            request.Headers.TryAddWithoutValidation("Accept-Language", acceptLanguage);
        }

        return await _client.SendAsync(request);
    }

    /// <summary>The page with "&amp;#xFC;" and the like turned back into "ü".</summary>
    private static async Task<string> ReadHtml(HttpResponseMessage response) =>
        WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());

    /// <summary>The pictures to which the links into the generator lead. Each of them must be read without a loss.</summary>
    private static Recipe[] RecipesIn(string html)
    {
        ReadRecipe?[] recipes = [.. Matches(html, "<a href=\"[^\"]*generator#([^\"]*)\"").Select(RecipeLink.Read)];
        Assert.That(recipes.All(recipe => recipe is { IsExact: true }));
        return [.. recipes.Select(recipe => recipe!.Recipe)];
    }

    /// <summary>What a visitor reads in every element of this kind, without the tags inside it.</summary>
    private static string[] Texts(string html, string tag) =>
        Matches(html, $"(?s)<{tag}\\b[^>]*>(.*?)</{tag}>")
            .Select(content => Regex.Replace(Regex.Replace(content, "(?s)<!--.*?-->|<[^>]*>", " "), "\\s+", " ").Trim())
            .ToArray();

    /// <summary>The last group of every match.</summary>
    private static string[] Matches(string text, string pattern) =>
        Regex.Matches(text, pattern).Select(match => match.Groups[^1].Value).ToArray();
}
