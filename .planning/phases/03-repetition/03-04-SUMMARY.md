# Phase 3 Plan 04: Chapter 7, The Mandelbrot set Summary

**Chapter 7 in English and German: the visitor drags c across the map of all Julia sets, finds the number of every bulb, flies down to 10 trillion times, where the whole shape appears again, and meets the digits of π in the notch of the heart. Phase 3 is complete.**

## Accomplishments
- `/en/mandelbrot` and `/de/mandelbrot` with four experiments, three questions with closed answers, and three closed formula sections: the whole set in two lines, how a computer gets so deep, where pi comes from
- The promise of chapter 6 is kept: the map shows for every c whether its Julia set is one piece or dust, and both can be seen together
- The deepest zoom, 10 trillion times, ends in a small copy of the whole set that stands almost upright
- The words Mandelbrot set and π are explained and in the glossary
- The user read the chapter and tried the experiments, and approved it on 2026-12-27

## New parts for the next chapters and the generator

| Part | Use |
|------|-----|
| `MapPicture` and `tools/map/map.cs` | A fractal calculated in advance as a WebP picture with a plane on top. It needs no graphics card and leaves the two WebGL drawings of a page free |
| `Track.Among(places)` | A handle that jumps between a few places, also with the keys |
| `FractalView.LookAt(view, towards)`, `Home` | Moves the picture from C#, for flights |
| `Dive` | A flight to a fixed place that enlarges by the same factor in every second |
| `palette.Name(lang)`, `palette.Ribbon()`, `.ribbon` in `app.css` | The five palettes as a choice with names and colours |

- A path on a plane of the class `above` has a dark edge, because every colour can lie below it

## Files Created/Modified
- `tools/map/map.cs`, `src/Fractals.Web/wwwroot/images/` - `mandelbrot.webp`, `bulbs.webp` (about 90 KB each)
- `src/Fractals.Web.Client/Controls/MapPicture.razor` and `.razor.css`
- `src/Fractals.Web.Client/Demos/` - `MapDemo.razor`, `BulbsDemo.razor` and `Bulbs.cs`, `DeepDemo.razor` and `Dive.cs`, `PiDemo.razor` and `Gap.cs`, `PaletteNames.cs`, `Pieces.cs`
- `src/Fractals.Web.Client/Interop/` - `FractalView.cs`, `Track.cs`
- `src/Fractals.Web/wwwroot/` - `js/plane.js`, `app.css`
- `src/Fractals.Web/Components/Pages/MandelbrotSet.razor`, `Content/Chapters.cs`, `Content/Glossary.cs` (two words)
- `tests/` - `ChapterSevenTests.cs`, one more case in `TrackTests.cs`

## Decisions Made
- The map and the bulbs are pictures calculated in advance. A page may have at most two drawings on the graphics card, and here the Julia set and the deep zoom need them
- The destination of the flights was chosen from 480 copies found by a search. The path from 0 there is a loop of 288 stops. Its place needs more digits than a `double` has, so it is stored as `TwoDoubles`
- 0.25 is called the notch of the heart. The plan and the roadmap said "tip"
- The numbers of steps are 30, 312 and 3,140 and not 31, 314 and 3,141. The formula section says why: the path begins at 0 and not infinitely far on the left

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] Statements about the bulbs that were not true for all of them**
- **Found during:** Task 3 (reading as a beginner)
- **Issue:** The sum of two neighbours and the star of lines were promised for every bulb. Both hold for the bulbs on the heart, and out of the large circle grows a needle, not a star
- **Fix:** Reworded in the text, in the second question and in "In short"

**2. [Rule 1 - Bug] The ring gave away an answer**
- **Found during:** Verification (browser script)
- **Issue:** On the way from the bulb with 3 stops to the one with 4, the ring wrote the 7 that the visitor is asked to guess
- **Fix:** A number appears only when its loop is closed

**3. [Rule 1 - Bug] Drawings that could not be read**
- **Found during:** Task 2 and verification (screenshots)
- **Issue:** The yellow path disappeared on orange, two numbers were crossed by the path or covered by the ring, the dots of the π drawing ran together on a phone, and π in a sans-serif title looked like an n
- **Fix:** Dark edge, other places for the numbers, larger drawing with smaller dots, "Pi" as a word in titles

### Changed

**4. Longer than planned**
- About 1,300 words in English and 1,210 in German instead of 1,150, because the chapter has four experiments. The user was told and approved it

---

**Total deviations:** 3 auto-fixed (3 bugs), 1 change, 0 deferred
**Impact on plan:** None.

## Verification

| Check | Result |
|-------|--------|
| `dotnet build -c Release --no-incremental` | 0 warnings, 0 errors |
| `dotnet test` | 726 passed (181 library, 545 web), 0 failed |
| Probe on the published build | Passed for seven chapters and the check page in both languages, the check page also with the real graphics card. Ran before the last small changes to the text and the numbers |
| Everything the text asks for, done by a script in both languages | 138 checks passed, also after the last change. The map and the Julia pictures are compared with the script's own calculation, the bottom of the zoom with one that has 45 digits |
| The complete scripts of chapters 1 to 6 again | Passed, before the last small changes to chapter 7 |
| Dragging c, the flight, thousands of dots | 60 pictures per second in Chrome on this Mac |
| Keys only, finger on a simulated phone, less movement, stopping a flight, leaving in the middle of it, coming back 40 times | Works, no errors |
| Without a graphics card | The bulbs and π work, the other two show a still picture and say why |
| Screenshots, 1280 and 375 px, light and dark | Looked at |

Planted faults: 15 for the unit tests and 12 for the browser script, all found. One of them did not start at first and was planted in another way. The script is not part of the repository.

Sources for the history: Scientific American 1990 (Horgan) and Robert Munafo's history page for Mandelbrot, Douady and Hubbard; Aaron Klebanoff, "Pi in the Mandelbrot set" (2001), and Gerald Edgar's page for David Boll 1991.

## Next Phase Readiness
- Ready for 04-01, "Newton fractals": "In short" leads there with paths that look for the solutions of an equation
- Idea for the generator (phase 5): pictures from the graphics card are a little grainy where the detail is finer than a pixel. Several samples per pixel, once the picture is at rest, would smooth them
- Only tested in Chrome on this Mac. Safari, Firefox and a real phone follow in 06-01

---
*Phase: 03-repetition*
*Completed: 2026-12-27*
