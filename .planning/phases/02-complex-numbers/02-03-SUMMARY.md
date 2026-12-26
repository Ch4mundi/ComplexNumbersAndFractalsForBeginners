# Phase 2 Plan 03: Chapter 3, Turning and stretching Summary

**Chapter 3 in English and German: the visitor multiplies two arrows and sees one turn and stretch the other, follows the powers of a number outwards or inwards, and finds the numbers that come back to 1 as triangles, stars and nets. Phase 2 is complete.**

## Accomplishments
- `/en/multiplying` and `/de/multiplying` with three experiments, three questions with closed answers, and two closed formula sections
- The question at the end of chapter 2, what times 1 + i does, is answered twice: by turning and stretching, and by calculating
- The text says why multiplying turns and stretches (2 · w + i · w is the same walk as to 2 + i, with w as the step), and why minus times minus is plus
- "Does it run away or not?" is named as the question behind the most famous fractals
- The user read the chapter and tried the experiments, and approved it on 2026-12-26

## New parts for the next chapters

| Part | Use |
|------|-----|
| `Track.Polar(shortest, longest, snap, snapInDegrees)` | A ring in steps of length and direction. Then both calculations can be checked, and nothing is rounded |
| `NamedArrow.Draw(plane, arrows)` | Several arrows from 0 with names. One name for arrows with the same end; the name stands beside the point if a longer arrow goes on in the same direction |
| `Powers.Way(w, steps)`, `Powers.CompareWithOne(w)` | The powers of w; whether w is longer than, shorter than or exactly 1, decided with whole numbers |
| `Powers.Return(degrees)` | After how many steps and rounds a number on the circle is back at 1 |
| `.stations` with three numbers | One line on a phone, so nothing below jumps while dragging |

- Decide "exactly 1" with whole numbers and not with rounded lengths: 1 + 0.1i is 1.005 long, and with two decimals it would say 1
- "⁴" and "ⁿ" come from another font than "²" and "³". In texts, use `<sup>`, or write "and so on"

## Files Created/Modified
- `src/Fractals.Web.Client/Demos/` - `TurnAndStretchDemo.razor`, `PowersDemo.razor`, `ComeBackDemo.razor`, `Powers.cs`, `NamedArrow.cs`; `AddDemo.razor` uses `NamedArrow`
- `src/Fractals.Web.Client/Interop/Track.cs`, `Controls/PlaneNumber.cs`, `src/Fractals.Core/Polar.cs`
- `src/Fractals.Web/Components/Pages/TurningAndStretching.razor`, `Content/Chapters.cs`, `Content/Glossary.cs` (three words), `wwwroot/app.css`
- `tests/Fractals.Web.Tests/` - `ChapterThreeTests.cs`, more cases in `TrackTests.cs` and `PlaneNumberTests.cs`; `ShellTests.cs` also accepts long formulas

## Decisions Made
- Steps of 0.5 and 15° in experiment 1. With z and w in steps of 0.5 to the right and up, the sentence would have said "1.41 · 2 = 2.83"
- "Back to 1" keeps the visitor's w. "Start again" as in chapter 1 would have thrown it away
- Steps of 3° in experiment 3: 3, 4, 5, 6, 8, 10 and 12 steps can be found and hit with a finger. 7 and 9 cannot be found

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] "3 at −0°"**
- **Found during:** Task 1 (screenshots), in the case that the text asks for
- **Fix:** No direction and no place on a quarter turn has a minus zero

**2. [Rule 1 - Bug] Sentences that were wrong or not exact**
- **Found during:** Task 2 (reading as a beginner)
- **Issue:** "multiply each part by itself" means squaring; "halfway between 1 and i" is only right on the circle
- **Fix:** "separately"; "on the circle halfway"

**3. [Rule 1 - Bug] Names and values got in each other's way**
- **Found during:** Task 1 (screenshots)
- **Issue:** The name of w lay on the ring of z; on a phone the third value went to the next line now and then
- **Fix:** See "New parts" above. Both also apply to the adding experiment of chapter 2

---

**Total deviations:** 3 auto-fixed (3 bugs), 0 deferred
**Impact on plan:** None.

## Verification

| Check | Result |
|-------|--------|
| `dotnet build -c Release --no-incremental` | 0 warnings, 0 errors |
| `dotnet test` | 484 passed (143 library, 341 web), 0 failed |
| Probe on the published build | Passed for three chapters and the check page in both languages |
| Everything the text asks for, done by a script in both languages | Found what the text says. It also measures the drawn arrows, triangles, angles and paths |
| The complete scripts of chapters 1 and 2 again | Passed |
| 0.6 + 0.8i never comes back | Proved in a test with whole numbers |
| Longest task on the page | None above 50 ms |
| Keys only, finger on a simulated phone, less movement, leaving in the middle of a movement eight times | Works, no errors. The open point of 02-02 (finger drag) did not occur again |
| While WebAssembly loads; links between chapters; glossary links | Works |
| Screenshots, 1280 and 375 px, light and dark | Looked at |
| Words without folds and experiments | 1,114 English, 1,077 German |

Planted faults: 18 of 18 found, 12 by the unit tests and 6 by the browser script. The script first missed that the arrow did not grow on the way; it now compares length and direction in every picture of the movement. The script is not part of the repository.

## Next Phase Readiness
- Phase 2 is complete. Ready for 03-01, "Copies of copies": "In short" leads there with the question what happens when a whole picture is turned and shrunk again and again
- The roots of unity come back in 04-01 (z³ = 1). The text promises that each of the three has a colour of its own there
- Only tested in Chrome on this Mac. Safari, Firefox and a real phone follow in 06-01

---
*Phase: 02-complex-numbers*
*Completed: 2026-12-26*
