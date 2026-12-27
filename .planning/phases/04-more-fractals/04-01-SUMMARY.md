# Phase 4 Plan 01: Chapter 8, Newton fractals Summary

**Chapter 8 in English and German: a rectangle becomes a square step by step, three solutions fight for every start, the visitor drags the solutions and finds starts that never arrive, and at the end the Mandelbrot set stands in the map of all these pictures.**

## Accomplishments
- `/en/newton` and `/de/newton` with four experiments, three questions with closed answers, and three closed formula sections: the rule for the next step, why the right digits double, why the middle decides
- The promise of chapter 3 is kept: the three solutions of z³ = 1 appear again, each with its own colour
- The black spot of the third example is a Julia set from chapter 6 ("3 stops"), and the small Mandelbrot set has the bulbs of chapter 7, each with three times as many stops
- The words equation, solution and Newton's method are explained and in the glossary
- The user approved the chapter on 2026-12-27

## New parts for the next chapters and the generator

| Part | Use |
|------|-----|
| `Newton` | Newton's rule for any number of solutions, which solution a path finds and after how many steps, and the length of a loop. Needs nothing but the solutions |
| `NewtonRule` beside `FractalRule`, both a `PictureRule` | The second kind of picture for `FractalFrame` and `FractalView`. A third kind derives from `PictureRule` and gets its own program in `fractal.js` |
| `Palette.ForSolutions`, `Colouring.At(Found)` | One palette for each solution, darker with more steps, never black |
| `Flight` | A flight between two views; `Dive` of chapter 7 uses it. A flight out is the flight in, reversed |
| `Track.InPicture(width)` | A ring on a fractal: the deeper the zoom, the finer its steps |
| `StartsPicture` | Dots of tried starts and a picture that grows over the last one, for chapters 6 and 8 |

## Files Created/Modified
- `src/Fractals.Core/` - `Newton.cs`, `Palette.cs`, `Colouring.cs`
- `src/Fractals.Web.Client/Demos/` - `RectangleDemo.razor` and `Rectangle.cs`, `SolutionsDemo.razor`, `OwnDemo.razor`, `SpotDemo.razor`, `Solutions.cs`, `Search.cs`, `Flight.cs`, `StartsPicture.cs`; changed: `Dive.cs`, `DeepDemo.razor`, `StartsDemo.razor`, `CardCheck.cs`, `SelfCheck.razor`
- `src/Fractals.Web.Client/Interop/` - `FractalView.cs`, `StillPicture.cs`, `Track.cs`; `Controls/FractalFrame.razor`
- `src/Fractals.Web/wwwroot/js/` - `fractal.js`, `plane.js`
- `src/Fractals.Web/Components/Pages/NewtonFractals.razor`, `Content/Chapters.cs`, `Content/Glossary.cs` (three words)
- `tests/` - `NewtonTests.cs`, `ChapterEightTests.cs`; changed: `ShellTests.cs`, `ChapterSevenTests.cs`, `PaletteTests.cs`, `FractalRuleTests.cs`, `TrackTests.cs`

## Decisions Made
- A path has found a solution when it is closer than a thousandth. After 1000 steps it counts as lost
- The example with black spots is moved so that the middle of its solutions is exactly 0. So the plus button alone leads to the black shape
- The flight ends at the small Mandelbrot set with the pink solution at 2.938i, where the loop has 3 stops

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] "Deeper is not possible here" appeared far from the end**
- **Found during:** Verification (browser script)
- **Issue:** An old fault: the first frame of a gentle zoom hardly enlarges, and that counted as "cannot go deeper". 4 false messages in 90 presses of a button
- **Fix:** `FractalView` compares with the deepest view. No false message since, and the message still comes at the real end

**2. [Rule 1 - Bug] The flight back out swung far to the side**
- **Found during:** Task 3 (unit test)
- **Fix:** A flight out is the flight in, reversed

**3. [Rule 1 - Bug] The check page called a good graphics card wrong**
- **Found during:** Verification (probe with the real card)
- **Issue:** The test picture of the new map was only 0.1 wide. There the seventh digit decides in every tenth pixel
- **Fix:** A picture 0.5 wide, with 238 of 240 pixels equal. A comment says why it must not go deeper

**4. [Rule 1 - Bug] Colours, names and sentences**
- **Issue:** Light blue and light pink were too similar for people with red-green colour blindness; names of places outside the picture stuck to its edge; on a phone, sentences of different length moved the page; "Newton's" had another apostrophe than the other chapters
- **Fix:** Stronger colours, names only for places in sight, room for three lines, and a general test for apostrophes

### Changed

**5. The last experiment shows only the map**
- It is called `SpotDemo` and not `AtlasDemo` and has no second picture beside it, because a page may have at most two drawings on the graphics card

**6. The black example shows another Julia set**
- The one called "3 stops" (a loop of 9 stops here) instead of a shape from the heart, because the reader knows it from chapter 6

---

**Total deviations:** 4 auto-fixed (4 bugs), 2 changes, 0 deferred
**Impact on plan:** None.

## Verification

| Check | Result |
|-------|--------|
| `dotnet build -c Release --no-incremental` | 0 warnings, 0 errors |
| `dotnet test` | 806 passed (192 library, 614 web), 0 failed |
| Probe on the published build | Passed for eight chapters and the check page in both languages, the check page also with the real graphics card (nine pictures) |
| Everything the text asks for, done by a script in both languages | 183 checks passed. The widths are compared with exact fractions, the pictures with the script's own calculation in the form z - f/f' |
| The complete scripts of chapters 1 to 7 again | Passed |
| Dragging a solution, the flight | 60 pictures per second in Chrome on this Mac |
| Keys, finger on a simulated phone, less movement, stopping a flight, leaving in the middle of it, coming back 40 times | Works, no errors |
| Without a graphics card | The first two experiments work, the other two show a still picture and say why |
| Screenshots, 1280 and 375 px, light and dark | Looked at. That showed "z³ = 1" broken into two lines on a phone. Equations now stay on one line (markup only, after the approval), measured at 320, 375 and 1280 px |
| Length without folds | 1,260 words in English, 1,207 in German |

Planted faults: 18 for the unit tests and 17 for the browser script. In the first run four were missed and two only stopped the build. After four more checks in the script and with these two planted in another way, all were found. The script is not part of the repository.

Sources for the history: Michael Taylor's notes on square roots for Heron; "Historical development of the Newton-Raphson method" (SIAM Review) for Newton 1669; "Generalized Julia Sets: An Extension of Cayley's Problem" for Cayley 1879; Curry, Garnett and Sullivan, Commun. Math. Phys. 91 (1983); Michael Frame's Yale pages for Fatou.

## Next Phase Readiness
- Ready for 04-02, "Clouds of points": "In short" leads there with a single point that jumps millions of times
- On a phone, the path can cross the name of a solution in the second experiment, depending on the start
- Only tested in Chrome on this Mac. Safari, Firefox and a real phone follow in 06-01

---
*Phase: 04-more-fractals*
*Completed: 2026-12-27*
