# Phase 3 Plan 03: Chapter 6, Julia sets Summary

**Chapter 6 in English and German, the first one with pictures from the graphics card: the visitor colours single starts, then all of them, drags c in a large Julia picture, and finds out that the path from 0 decides between one piece and dust.**

## Accomplishments
- `/en/julia` and `/de/julia` with three experiments, three questions with closed answers, and two closed formula sections: how steps become colours, and why the path from 0 decides
- The question at the end of chapter 5, what the border between staying and fleeing looks like with c, is answered by the visitor's own dots, which become smaller until a fractal appears
- The words pixel, graphics card, Julia set, set and dust are explained and in the glossary. The Mandelbrot set is neither named nor shown; the yellow and blue dots of the third experiment are the beginning of its map
- A wrong sentence in chapter 5 is corrected (see deviations)
- The user read the chapter and tried the experiments, and approved it on 2026-12-26

## New parts for the next chapters and the generator

| Part | Use |
|------|-----|
| `JuliaSet.StepsUntilZeroFlees(family, c)`, `IsDust` | Whether a Julia set is in one piece. Follows the path from 0 for 25,000 steps, which is enough for every c with two decimals |
| `FractalFrame` with content, and `class="plane above"` | A plane with rings on top of a fractal. It follows with `plane.Show(view.Area)` in `Ready` and `Changed`; the wheel also zooms above a ring |
| `FractalFrame.Broken` | Tells the experiment that there is no graphics card and only a still picture |
| `Plane.DrawMosaic` | A picture made of square dots whose width is given in the plane, tens of thousands at once |
| `Starts.Colouring` | The colours of this chapter, also for dots (`HasBands`) |
| `.pair`, `.key` in `app.css` | Two drawings that belong together, and a row of colours with their numbers |

- Julia pictures get 700 steps more than `View.StepLimit`. Where the card gives up in a picture that is dust, it shows the colour for "at least so many steps" and not black: next to the border of the map, starts need tens of thousands of steps, and every fixed limit would show black areas that do not exist
- Numbers of steps are exact up to about 280, after that rounding decides. The sentences name them up to 200

## Files Created/Modified
- `src/Fractals.Core/JuliaSet.cs`
- `src/Fractals.Web.Client/Demos/` - `StartsDemo.razor` and `Starts.cs`, `JuliaDemo.razor`, `PiecesDemo.razor` and `Pieces.cs`, `Journey.cs` (late flights), `CardCheck.cs`
- `src/Fractals.Web.Client/Interop/` - `FractalView.cs`, `StillPicture.cs`, `Plane.cs`; `Controls/FractalFrame.razor`
- `src/Fractals.Web/wwwroot/` - `js/fractal.js`, `js/plane.js`, `app.css`
- `src/Fractals.Web/Components/Pages/JuliaSets.razor`, `Content/Chapters.cs`, `Content/Glossary.cs` (five words)
- `tests/` - `JuliaSetTests.cs`, `ChapterSixTests.cs`, more cases in `ChapterFiveTests.cs` and `FractalRuleTests.cs`

## Decisions Made
- For c = 0, starts are judged with decimal numbers. 0.6 + 0.8i lies exactly on the unit circle, but with doubles its path flees after 55 steps
- All pictures of the chapter have the same colours, chosen so that the picture for c = 0.26 is bright inside, right after everything was black for 0.25
- The text says that two, three or five pieces meet only for the examples. It is not true for every c with a loop of that length
- The self-check keeps comparing Julia pictures with a limit of 300 steps. Beyond that, only the last digit decides how many steps a point takes, and card and C# cannot agree

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] A wrong sentence in chapter 5**
- **Found during:** Planning (all c with two decimals calculated with exact numbers)
- **Issue:** For c = −1.10 ± 0.23i the third experiment said that the path does not flee. It does, after 11,711 steps, and the search ended at 10,000. For a few other c the number of steps was wrong because of rounding
- **Fix:** 25,000 steps before "does not flee"; above 200 steps the sentence says "more than 200"

**2. [Rule 1 - Bug] The picture for c = 0.26 looked black**
- **Found during:** Task 2 (screenshots)
- **Issue:** The text says that nothing is black any more, but the inside was dark brown
- **Fix:** Other colours, and a test for them

**3. [Rule 1 - Bug] The self-check failed**
- **Found during:** Verification (probe)
- **Issue:** With 1,000 steps, card and library agreed in only 93 % of the pixels of the Julia picture; 95 % are needed
- **Fix:** The check sets the limit it was made for. The threshold is unchanged

**4. [Rule 1 - Bug] Sentences that were not true everywhere**
- **Found during:** Task 3 (reading as a beginner)
- **Issue:** "Left" and "right" are above and below on a phone, one finger scrolls the page instead of moving the picture, and pixel and graphics card were not explained
- **Fix:** Reworded, two more glossary entries

---

**Total deviations:** 4 auto-fixed (4 bugs), 0 deferred
**Impact on plan:** None.

## Verification

| Check | Result |
|-------|--------|
| `dotnet build -c Release --no-incremental` | 0 warnings, 0 errors |
| `dotnet test` | 675 passed (181 library, 494 web), 0 failed |
| Probe on the published build | Passed for six chapters and the check page in both languages, the check page also with the real graphics card |
| Everything the text asks for, done by a script in both languages | 126 checks passed, three times in a row. The script calculates the steps itself and compares them with the pixels |
| The complete scripts of chapters 1 to 5 again | Passed. Chapters 1 to 4 ran before the last changes to the text and the self-check |
| Dragging c | As many pictures per second as the browser shows when nothing moves (60, or 30 with a low battery), in Chrome on this Mac |
| Longest task on the page | None above 50 ms |
| Keys only, finger on a simulated phone, less movement, leaving and coming back 40 times at different speeds | Works, no errors |
| Without a graphics card | The first experiment works, the other two show a still picture and say why |
| Screenshots, 1280 and 375 px, light and dark | Looked at |
| Words without folds and experiments | About 1,010 English, 940 German |

Planted faults: 15 for the unit tests, all found; 11 for the browser script, all found. For one of them the script first stopped with an error instead of reporting it, and was corrected. The script is not part of the repository.

## Next Phase Readiness
- Ready for 03-04, "The Mandelbrot set": "In short" leads there with the question what the map looks like that shows for every c whether its Julia set is one piece or dust
- `PiecesDemo` already has c and its Julia picture side by side. In chapter 7 the map takes the place of the dots
- Only tested in Chrome on this Mac. Safari, Firefox and a real phone follow in 06-01

---
*Phase: 03-repetition*
*Completed: 2026-12-26*
