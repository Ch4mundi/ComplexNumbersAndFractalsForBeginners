# Phase 2 Plan 02: Chapter 2, The plane of numbers Summary

**Chapter 2 in English and German: the visitor finds places by their names, says the same place as a length with a direction, and adds two numbers by walking along one arrow after the other.**

## Accomplishments
- `/en/plane` and `/de/plane` with three experiments, three questions with closed answers, and two closed formula sections
- Every example and every answer in the text can be set in an experiment. The rings move in steps of 0.5, so the numbers are exact
- The plus in 3 + 2i is explained as the same plus as in a sum: first along 3, then along 2i
- Eight new words in the glossary; chapters 1 and 2 link to each other
- The user read the chapter and tried the experiments, and approved it on 2026-12-26

## New parts for the next chapters

| Part | Use |
|------|-----|
| `Polar.At(degrees, length)` (library) | The number with this direction and length. Quarter turns are exact |
| `Track.Free(snap, within: area)` | A ring that stays in a part of the picture, for example so that every sum can be seen |
| `Track.Disc(radius, snap)` | Everywhere inside a circle around 0. Together with a slider for the length, the two can never disagree |
| `PlaneNumber.WriteInside(lang, number, isFirst)` | Brackets where a calculation needs them: (2 + i) + (−1 + 2i), but 2 + i |
| `Places.Sum(lang, a, b)`, `Places.Way(lang, place)` | "2 − 1 = 1" and "3 to the right and 2 up" |

- The names of steep arrows move to the right by themselves, away from the numbers of the upright axis. This holds for chapter 1 as well
- Where arrows can end at the same place, give them one common name (`AddDemo`: "z = w"). Two names would lie on top of each other
- Put every calculation in the text into `<span class="keep">`, otherwise it breaks at "2 / − 1"
- After `cos` and `sin`, MathML needs `<mspace width="0.17em" />`

## Files Created/Modified
- `src/Fractals.Core/Polar.cs`
- `src/Fractals.Web.Client/Demos/` - `PlaceDemo.razor`, `LengthDemo.razor`, `AddDemo.razor`, `Places.cs`; `StepTwice.cs` uses `Polar`
- `src/Fractals.Web.Client/Interop/Track.cs`, `Controls/PlaneNumber.cs`, `src/Fractals.Web/wwwroot/js/plane.js`
- `src/Fractals.Web/Components/Pages/PlaneOfNumbers.razor`, `TurningNumbers.razor` (link), `Content/Chapters.cs`, `Content/Glossary.cs`
- `tests/` - `PolarTests.cs`, `ChapterTwoTests.cs`, more cases in `TrackTests.cs` and `PlaneNumberTests.cs`

## Decisions Made
- "Find the place" does not show the goal before it is reached: looking for it is the task
- The direction stays as it was when the length becomes 0. The sentence then says that the arrow of 0 points nowhere
- Letters z and w are introduced in the text, because the numbers of experiment 3 change

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] Names covered each other or the axis**
- **Found during:** Task 1 (screenshots)
- **Issue:** "3i" on half of "4i", "z + w" on the yellow arrow when the sum is 0, two names at one place when z = w
- **Fix:** See "New parts" above; a sum of 0 has no name in the picture

**2. [Rule 1 - Bug] A statement was not true**
- **Found during:** Task 2 (reading)
- **Issue:** "For fractals, the question is always the same" does not hold for all of them
- **Fix:** "For many fractals"

**3. [Rule 1 - Bug] Two examples could not be tried**
- **Found during:** Task 2 (play-through)
- **Issue:** (−1 + 3i) and (−3 + 2i) lie outside of where the rings can go
- **Fix:** Other numbers

---

**Total deviations:** 3 auto-fixed (3 bugs), 0 deferred
**Impact on plan:** None.

## Verification

| Check | Result |
|-------|--------|
| `dotnet build -c Release --no-incremental` | 0 warnings, 0 errors |
| `dotnet test` | 430 passed (143 library, 287 web), 0 failed |
| Probe on the published build | Passed for both chapters and the check page in both languages |
| Everything the text asks for, done by a script in both languages | Found what the text says |
| The complete script of chapter 1 again | Passed |
| Longest task on the page | None above 50 ms |
| Keys only, finger on a simulated phone, less movement, leaving in the middle of a movement eight times | Works, no errors. One open point, see below |
| While WebAssembly loads; links between chapters; glossary links into closed sections | Works |
| Screenshots, 1280 and 375 px, light and dark | Looked at |
| Words without folds and experiments | 1,101 English, 1,038 German |

Planted faults: 17 of 17 found, 11 by the unit tests and 6 by the browser script. A first run of the browser script counted for nothing: one check depended on the number of pictures per second and failed by itself. The script is not part of the repository.

## Issues Encountered

**Open: a finger drag that scrolled the page.** In three of the six runs with planted faults, the simulated finger did not move the ring of "Find the place"; the page scrolled instead. The Mac was busy with builds and other browsers at that time. About 115 further drags on the real chapter all worked, with a slowed processor, under load, and while the page was busy for 0.9 seconds. The cause is not known. To be tried on a real phone in 06-01.

## Next Phase Readiness
- Ready for 02-03, "Turning and stretching". "In short" ends with its question: what does times 1 + i do?
- Only tested in Chrome on this Mac. Safari, Firefox and a real phone follow in 06-01

---
*Phase: 02-complex-numbers*
*Completed: 2026-12-26*
