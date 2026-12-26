# Phase 3 Plan 02: Chapter 5, Again and again Summary

**Chapter 5 in English and German with the rule behind the next two chapters: square, then add c, again and again. The visitor sees both halves of a step, finds paths that rest, loop and flee, and collects loops whose dots look like the beginning of a map.**

## Accomplishments
- `/en/again` and `/de/again` with three experiments, a table for calculating along, three questions with closed answers, and two closed formula sections
- The question at the end of chapter 4, what happens when each number is multiplied by itself, is answered: inside the unit circle the path leads to 0, outside it flees, on it it jumps around
- Why 2 is the limit is said in the text, calculated with numbers in a question, and shown for every number in a fold
- The words squaring, chaos and period are explained and in the glossary. The Mandelbrot set is neither named nor shown; only the link to chapter 7 leads there
- The user read the chapter and tried the experiments, and approved it on 2026-12-26

## New parts for the next chapters and the generator

| Part | Use |
|------|-----|
| `Orbit.Circle(family, start, c)` | The stops of the loop in which a path ends, in their order. Null if it flees or no loop can be seen after 10,000 steps |
| `Journey.Of(start, c, most)` | Everything about one path: `Fate` (rests, loops, flees, wanders), `Way`, `Loop`, `FleesAfter`, and the sentences |
| `Finds` | Collects places by number of stops, with an example for each number from 1 to 8 |
| `--lines`, `--lines-narrow` on `.reading` | Room for long sentences, so that nothing below an experiment moves |
| `table.words` | A table with words or lists of numbers, aligned on the left |

- At the border between two periods, 10,000 steps are not enough for a path to settle. Nearly equal stops are only merged while the path still moves (difference of at least 1e-12), or real loops with neighbouring stops are lost
- Some paths return exactly although their neighbours leave. `Journey` calculates the first steps with decimal numbers, because a double would drift away

## Files Created/Modified
- `src/Fractals.Core/Orbit.cs` - the stops of a loop, not only their number
- `src/Fractals.Web.Client/Demos/` - `SquareDemo.razor` and `Squares.cs`, `RuleDemo.razor` and `Journey.cs`, `LoopsDemo.razor` and `Finds.cs`
- `src/Fractals.Web/Components/Pages/AgainAndAgain.razor`, `Content/Chapters.cs`, `Content/Glossary.cs` (three words), `wwwroot/app.css`
- `tests/` - `ChapterFiveTests.cs`, more cases in `OrbitTests.cs`

## Decisions Made
- The noun for a periodic path is "loop" ("Schleife") and not "circle", because grey circles are drawn in the same pictures
- The first experiment calculates with length and whole degrees. With two parts, squaring doubles every rounding error, and after 50 steps the path would leave the unit circle
- The second experiment starts at 0.7i with c = −0.4 − 0.4i: the first step is easy to see, the path spirals to rest, and there are loops around −1
- Loops with up to 8 stops can be collected: each number belongs to at least 45 places that the ring can reach

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] The first values of the second experiment**
- **Found during:** Task 2 and verification (screenshots, counting the loops for each start)
- **Issue:** The path fled at once, later the arrows lay on top of each other, and for the start 0.5 + 0.5i there was hardly a c with a loop
- **Fix:** Other values, found by a search; the text says where to look for a loop

**2. [Rule 1 - Bug] Sentences that were not exact**
- **Found during:** Task 3 (reading as a beginner)
- **Issue:** "Every c whose path does not flee leaves a dot" is wrong for c = −1.9; "the loop is above 0" is true for its c
- **Fix:** Both reworded

**3. [Rule 1 - Bug] The page moved on the phone**
- **Found during:** Verification (measured heights)
- **Issue:** The sentences needed between one and four lines
- **Fix:** Shorter sentences and reserved room

---

**Total deviations:** 3 auto-fixed (3 bugs), 0 deferred
**Impact on plan:** None. The third experiment is called `loops` and not `circles`.

## Verification

| Check | Result |
|-------|--------|
| `dotnet build -c Release --no-incremental` | 0 warnings, 0 errors |
| `dotnet test` | 605 passed (172 library, 433 web), 0 failed |
| Probe on the published build | Passed for five chapters and the check page in both languages |
| Everything the text asks for, done by a script in both languages | Found what the text says. The script calculates the paths itself and compares them with the drawings |
| The complete scripts of chapters 1 to 4 again | Passed |
| Dragging c where a path needs 10,000 steps | 60 pictures per second (median and 95 %), in Chrome on this Mac |
| Longest task on the page | None above 50 ms |
| Keys only, finger on a simulated phone, less movement, leaving in the middle of a movement eight times | Works, no errors |
| While WebAssembly loads; links between chapters; glossary links | Works |
| Screenshots, 1280 and 375 px, light and dark | Looked at |
| Words without folds and experiments | About 1,090 English, 1,060 German |

Planted faults: 14 for the unit tests, all found; 9 for the browser script, 7 found at first. The script did not notice when every start had the number of steps of the first one, and when the animation ran although less movement was wanted. After two better checks it finds both. The script is not part of the repository.

## Next Phase Readiness
- Ready for 03-03, "Julia sets": "In short" leads there with the question what the border between staying and fleeing looks like with c
- Chapters 6 and 7 can begin with "colour every start" and "colour every c" without explaining the rule again
- Only tested in Chrome on this Mac. Safari, Firefox and a real phone follow in 06-01

---
*Phase: 03-repetition*
*Completed: 2026-12-26*
