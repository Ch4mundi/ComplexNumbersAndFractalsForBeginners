# Phase 1 Plan 02: Bilingual Web Shell Summary

**ASP.NET Core 10 host with a Blazor WebAssembly client under `/Fractals`, taken over from the Fourier project, with a look of its own, a start page on which a plant grows out of one arrow, all eleven chapters announced in English and German, and 90 tests**

## Accomplishments
- The published app works at `/Fractals` in Production and at the root in Development. All 15 addresses that the pages load (styles, scripts, import map) answer 200
- Every page has an address per language. A missing German text stops the build with RZ2012, and a test finds texts that are the same in both languages
- The start page shows the idea of the whole course: every arrow carries two smaller ones, one turned 15° to the right (80 %), one 70° to the left (55 %). Yellow and blue show which of the two moves has made an arrow. Calculated on the server from `Fractals.Core`, no WebAssembly
- A throwaway copy with two published chapters, a word in the glossary and a WebAssembly part showed that everything the empty shell cannot show works as well: the buttons on the start page, previous and next, the glossary links, and `Escape.Count` in the browser (3140 steps) with German numbers

## How to write a page

```razor
@page "/{LangCode:regex(^(en|de)$)}/plane"
@inherits LocalizedPage

<PageHead Lang="Lang" Title="@Lang.Pick("The plane of numbers", "Die Ebene der Zahlen")" Description="@Lang.Pick("...", "...")" />
<h1>@Lang.Pick("The plane of numbers", "Die Ebene der Zahlen")</h1>
<p><L Lang="Lang"><En>...</En><De>...</De></L></p>
<Demo Lang="Lang"><ArrowDemo Lang="Lang" @rendermode="InteractiveWebAssembly" /></Demo>
<Fold Title="@Lang.Pick("Formula", "Formel")">...</Fold>
<ChapterPager Lang="Lang" Slug="plane" />
```

- `Lang.Format(0.5, "0.0")` for every number, `Lang.Count` for whole ones, `Lang.Rough` and `Lang.Duration` for measured ones
- Direct children of the page are as wide as the text; `wide` uses the full column, `full` the whole window
- A chapter goes online with `IsPublished: true` in `Chapters.cs`. Chapter 1 brings the button "Start with chapter 1" with it, the generator the link next to it
- The first entry in `Glossary.All` switches on all links to the glossary
- With the first demo, bring back `@using Fractals.Web.Client.Demos` and `.Controls` in the two `_Imports.razor`

## What differs from the Fourier shell

| | Fourier | Here |
|---|---|---|
| Board | dark teal | slate `#25282d`, nearly without colour, but clearly lighter than the black inside of a fractal |
| Links, marks | teal | deep blue, amber |
| Colours in drawings | `--wave-1` to `-3` | `--arrow-1` yellow, `--arrow-2` blue, `--arrow-3` pink. Where two arrows make a third, it is the last one |
| Chapters | all published | `IsPublished` is back, "coming soon" / "demnächst" |
| Preview picture, icon for phones | yes | not yet, 06-02 |
| Styles for controls and plots | in `app.css` | left out until 01-03 needs them |
| Development port | 5235 | 5245 |

## Files Created/Modified
- `src/Fractals.Web/` - Host: `Program.cs`, `SiteOptions.cs`, settings, `Components/` (frame, layout, pages, `Demo`, `Fold`, `ChapterPager`, `PageHead`, `ArrowPlant`), `Content/` (`Chapters.cs`, `Glossary.cs`), `Localization/`, `wwwroot/` (`app.css`, `favicon.svg`, `menu.js`, `fold.js`)
- `src/Fractals.Web.Client/` - Client: `Lang.cs`, `L.razor`, `AppVersion.cs`
- `src/Fractals.Core/Branches.cs` - Grows a plant out of one arrow and any number of factors; chapter 4 (03-01) can use it
- `tests/Fractals.Web.Tests/ShellTests.cs` - 90 tests; `tests/Fractals.Core.Tests/BranchesTests.cs` - 5 tests
- `ComplexNumbersAndFractalsForBeginners.slnx` - Three new projects

## Decisions Made
- The header says "Fractals for Beginners" / "Fraktale für Einsteiger", because the full name does not fit next to the menu on a phone. The title of the start page has the full name
- The colours of the arrows were chosen by calculation: at least 15 units apart (OKLab x 100) for normal vision and all three kinds of colour blindness, contrast on the board at least 4.9:1. Text on paper has at least 6.5:1
- The plant grows round by round once, about two seconds, and not at all for visitors who prefer reduced motion
- The rule of the plant is in `Fractals.Core` and tested there, not in the component

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] Numbers 10 and 11 stuck out of the chapter list**
- **Found during:** Task 3 (screenshots)
- **Issue:** The Fourier list has nine chapters, and its indentation has room for one digit
- **Fix:** More room, so that numbers with two digits begin at the left edge
- **Files modified:** Home.razor.css
- **Verification:** Screenshots
- **Commit:** this plan's commit

**2. [Rule 1 - Bug] A new test would have failed with the first word of the glossary**
- **Found during:** The throwaway copy
- **Issue:** The German glossary names the English word on purpose, which the test for forgotten translations took for a mistake
- **Fix:** The test leaves out what is marked as English
- **Files modified:** ShellTests.cs
- **Verification:** All 114 tests pass in the copy
- **Commit:** this plan's commit

### Not used from the skill

`aspnetcore-baseline` asks for health check endpoints and a default sign-in policy. As in the Fourier project, there is no database, no account and no load balancer, so both were left out.

### Deferred Enhancements

None.

---

**Total deviations:** 2 auto-fixed (2 bugs), 0 deferred
**Impact on plan:** None on structure or scope.

## Verification

| Check | Result |
|-------|--------|
| `dotnet build -c Release --no-incremental` | 0 warnings, 0 errors |
| `dotnet test` | 203 passed (113 library, 90 web), 0 failed |
| Published app, Production, `/Fractals/` | 302 to `/Fractals/de` with `Vary: Accept-Language`, then 200, `<base href="/Fractals/" />`, all 15 addresses 200 |
| `PathBase=/Fractals/` | Stops: "PathBase must be empty or look like "/Fractals", without a slash at the end" |
| One `<De>` removed | Build fails with RZ2012 |
| Package | `icudt_EFIGS` is the only culture data, no Development settings |
| Screenshots at 1280, 960, 768, 375 and 320 px, light and dark, both languages, menu open | No horizontal scrolling, nothing cut off, no request to another server. Not every combination was looked at |
| `grep -ri fourier src tests` | nothing |
| Fourier project | unchanged |

14 copies with one deliberate fault each were tested. All were caught:

| Fault | Failing tests |
|-------|---------------|
| Language switch with a leading slash | 11 |
| `Vary` header missing | 9 |
| Redirect without the base path | 10 |
| Language constraint removed | 3 |
| Stylesheet from another server | 4 |
| Capital letters rejected | 1 |
| Unpublished chapters linked in the menu, on the start page | 6, 4 |
| Empty glossary linked | 4 |
| A sentence forgotten in English | 1 |
| Plant above the edge | 2 |
| Wrong language in the preview | 4 |
| Branches begin at the wrong end, or are too short | 2, 2 |

## Issues Encountered
- Headless Chrome sometimes draws a single letter wrongly while the plant grows. The same page is right when it is loaded again, so this comes from the screenshots
- Framework files and scoped styles are only served from a published build in Production. The tests cannot check them; the publish script of 01-05 has to

## Next Phase Readiness
- Ready for 01-03: colours are CSS variables, demos go into `<Demo>`
- The start page has 68,000 characters, most of them the plant; compressed 19 KB. The app does not compress pages itself. Whether the server does is to be seen in 01-05
- Only looked at in Chrome on this Mac. Firefox, Safari, Windows and a real phone follow in 06-01

---
*Phase: 01-foundation*
*Completed: 2026-12-25*
