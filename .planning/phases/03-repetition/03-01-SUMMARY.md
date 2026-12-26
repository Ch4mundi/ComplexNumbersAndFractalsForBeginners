# Phase 3 Plan 01: Chapter 4, Copies of copies Summary

**Chapter 4 in English and German with the first fractals: snowflake and dragon line by line, a triangle and a fern by a jumping point, and a coast without a length. Lines and copies are the second drawing technique, and it needs no graphics card.**

## Accomplishments
- `/en/copies` and `/de/copies` with four experiments, three questions with closed answers, and two closed formula sections
- The question at the end of chapter 3, what happens when a whole picture is turned and shrunk again and again, is answered: each colour in the pictures is a smaller copy of the whole
- A copy is explained with what the visitor knows: times a number, plus a number. The stem of the fern is the spiral of chapter 3
- The words self-similar, dimension and fractal are explained and in the glossary
- The user read the chapter and tried the experiments, and approved it on 2026-12-26

## New parts for the next chapters and the generator

| Part | Use |
|------|-----|
| `Copy` | z becomes Turn · z + Shift. `Mirrored` is only for copies that are mirrored or squashed, `FromParts` takes the six numbers from books |
| `LineRule(corners, isBackwards)` | Any rule that puts lines in the place of a line. `Draw(steps, share)` also shows a step that is still growing |
| `Jumps(count, weights, random)` | A point that jumps by lot. The lots are kept, so a picture bends while dragging and does not flicker |
| `Plane.DrawDots(...)` | Tens of thousands of dots, each in the colour of its copy |
| `Plane.Show(area)`, `Grid.None` | Another part of the plane at runtime; a picture without grid and numbers |
| `Track.Disc(..., centre, keySteps, magnet, within)` | A disc anywhere, larger steps for keys, and one exact place that can be found again |
| `Lang.Times(value)` | "10.7 times", "10,7-mal", never torn at the end of a line |

- A ring on top of a picture has to be white. In the colour of the picture it cannot be seen
- A magnet must reach less far than an arrow key leads, or the key cannot leave it

## Files Created/Modified
- `src/Fractals.Core/` - `Copy.cs`, `LineRule.cs`, `Jumps.cs`
- `src/Fractals.Web.Client/Demos/` - `LinesDemo.razor` and `Growth.cs`, `TriangleDemo.razor` and `Corners.cs`, `FernDemo.razor` and `Fern.cs`, `CoastDemo.razor` and `Coast.cs`; `SelfCheck.razor` also draws dots
- `src/Fractals.Web.Client/Interop/Plane.cs`, `Track.cs`, `Localization/Lang.cs`, `src/Fractals.Web/wwwroot/js/plane.js`
- `src/Fractals.Web/Components/Pages/CopiesOfCopies.razor`, `Content/Chapters.cs`, `Content/Glossary.cs` (three words)
- `tests/` - `CopyTests.cs`, `ChapterFourTests.cs`, one more case in `TrackTests.cs`; `ShellTests.cs` accepts "km" in both languages

## Decisions Made
- Canvas and not WebGL for lines and dots: 65,536 lines or 300,000 dots with 60 pictures per second were measured before
- The second half of the dragon is a copy that runs backwards, not a mirrored one. So all copies in the first two experiments are a multiplication and an addition
- The tip stays inside the circle through both ends of the line. Further out, a copy of the dragon could be larger than the whole
- The stem of the fern fills its first piece exactly for every w (0.1606 instead of 0.16 in Barnsley's table). Otherwise it would have gaps when the fern bends
- The island is 81 km wide, because 81 can be divided by 3 four times: every number of the snowflake coast is exact

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] Sentences that were wrong or not exact**
- **Found during:** Tasks 2 and 3 (screenshots, reading as a beginner)
- **Issue:** "You would hardly see another step" with a slanted tip, whose lines are still long; "The last column is a power of 3"; "a copy is a multiplication and an addition", which is not true for the leaves of the fern
- **Fix:** The sentence depends on the longest line; the other two are reworded

**2. [Rule 1 - Bug] Things that could not be seen**
- **Found during:** Task 2 (screenshots)
- **Issue:** A yellow ring on yellow leaves, "Start" on top of its ring, the spiral of the fern cut off, the snowflake too small
- **Fix:** White ring, more room for names beside rings, own sections of the plane

---

**Total deviations:** 2 auto-fixed (2 bugs), 0 deferred
**Impact on plan:** None. The user had been told three experiments; the plan split the jumping point into triangle and fern.

## Verification

| Check | Result |
|-------|--------|
| `dotnet build -c Release --no-incremental` | 0 warnings, 0 errors |
| `dotnet test` | 548 passed (160 library, 388 web), 0 failed |
| Probe on the published build | Passed for four chapters and the check page in both languages |
| Everything the text asks for, done by a script in both languages | Found what the text says. It also measures lines, dots, jumps and the ruler on the drawings |
| The complete scripts of chapters 1 to 3 again | Passed, before the last changes, which only touched texts of chapter 4 and the ring of the fern |
| 16,384 lines and 40,000 dots while dragging | 60 pictures per second (median and 95 %), in Chrome on this Mac |
| Longest task on the page | None above 50 ms |
| Keys only, finger on a simulated phone, less movement, leaving in the middle of a movement eight times | Works, no errors |
| While WebAssembly loads; links between chapters; glossary links | Works |
| Screenshots, 1280 and 375 px, light and dark | Looked at |
| Words without folds and experiments | 1,157 English, 1,093 German |

Planted faults: 23 of 23 found, 15 by the unit tests and 8 by the browser script. The script is not part of the repository.

Sources for the history in the text: von Koch 1904 describes the line and not the snowflake (arXiv 2308.15093); Mandelbrot 1967, Science 156, 636, dimension 1.25 for the west coast of Britain; the word fractal 1975.

## Next Phase Readiness
- Ready for 03-02, "Again and again": "In short" leads there with the question what happens when each number is multiplied by itself instead
- Only tested in Chrome on this Mac. Safari, Firefox and a real phone follow in 06-01, also the speed with many lines and dots

---
*Phase: 03-repetition*
*Completed: 2026-12-26*
