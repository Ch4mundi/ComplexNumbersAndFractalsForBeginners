# Phase 5 Plan 01: Recipe and Link Summary

**One C# type describes every picture of all six kinds, a link behind the # leads back to the same picture even at ten trillion times, and 30 ready-made pictures, undo and "Surprise me" wait for the workbench. Nothing changes on the page yet.**

## Accomplishments
- `Recipe`: the motif (kind and numbers), the colours, the shape and the view. Two recipes are equal when they make the same picture
- `RecipeLink`: writes only what differs from the usual, and reads whatever it gets. Unknown or impossible values are replaced by the usual ones, and the reader says so
- Five ready-made pictures for each kind, undo and redo with 50 changes, "Surprise me" for five kinds
- The user looked at the sheets with the 30 ready-made pictures and 60 drawn by lot, and approved on 2026-12-28

## New parts for the workbench

| Part | Use |
|------|-----|
| `Motif` and its six kinds | The numbers of a picture, its first view, its deepest zoom, its usual colours. `IsPossible` keeps drawings from never ending |
| `Recipe.SeenIn(size)`, `MovedTo(view, size)` | From the recipe to the view of a window with another shape and back |
| `RecipeLink.Write`, `Read` | Null if the part behind the # is no recipe, for example `#main` |
| `History` | `Change(next, what)`: the same `what` within a second counts as one movement |
| `ReadyMade.All`, `Of(kind)` | The recipes come out of their own links, so that the page can tell that one is chosen |
| `Surprise.Draw(kind, shape)` | 2 to 10 ms in the browser |
| `Palette.Of(colours)`, `Palette.Find(key)` | Own palettes of 2 to 6 colours |
| `Newton.NextWith`, `FindWith` | Newton's steps with another length |
| `LineRule.SidesOfTheSnowflake`, `Patterns` | The copies of all five patterns, now in the library |
| `TwoDoubles.ToText(decimals)`, `TryParse` | Exact decimals in both directions |

## Files Created/Modified
- `src/Fractals.Core/Recipes/` - `Recipe.cs`, `Motif.cs`, `Shape.cs`, `RecipeLink.cs`, `History.cs`, `ReadyMade.cs`, `Surprise.cs`
- `src/Fractals.Core/` - `Area.cs` and `Patterns.cs`, moved from the client; changed: `Attractor.cs`, `Colouring.cs`, `Family.cs`, `LineRule.cs`, `Newton.cs`, `Palette.cs`, `Photo.cs`, `TwoDoubles.cs`, `View.cs`
- `src/Fractals.Web.Client/` - uses the moved parts, no change in behaviour
- `src/Fractals.Web/wwwroot/js/fractal.js` - one line of the light
- `tests/Fractals.Core.Tests/` - `RecipeTests.cs`, `RecipeLinkTests.cs`, `HistoryTests.cs`, `SurpriseTests.cs`, `SomeRecipes.cs`; changed: `NewtonTests.cs`, `PaletteTests.cs`, `PhotoTests.cs`, `TwoDoublesTests.cs`

## Decisions Made
- The links of the ready-made pictures and the usual values are written out in the tests. **From the first publication on, they must not change**: old links would show something else. Until then they may
- Numbers in links are read and written exactly, so "0.1" is a little different from the double 0.1. That is why the ready-made pictures go through their own link
- "Surprise me" for own formulas comes with 05-04, because only the formula reader can look at such a picture

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] The first draws by lot were often boring**
- **Found during:** Task 3 (sheets of drawn pictures)
- **Issue:** Sand, stripes, one colour only, copies in the colour of the board, dark bodies
- **Fix:** More checks. A kind now needs one to two draws for one picture

**2. [Rule 1 - Bug] A drawn picture could lie outside the allowed area, and a cloud could end in a loop**
- **Found during:** Task 3 (200 draws for each kind)
- **Fix:** The view is held near the beginning, and the check starts from the same point as the picture

**3. [Rule 1 - Bug] The light in very small 3D pictures**
- **Found during:** Task 3 (C# stopped with an error)
- **Issue:** When a pixel is larger than 0.1, the limits of the step to the lamp were the wrong way round. For the graphics card the result is undefined
- **Fix:** Minimum and maximum one after the other, in both programs

**4. [Rule 1 - Bug] Copies too dark on the board**
- **Found during:** Verification (looking at the sheet)
- **Issue:** The trunk of the tree had a contrast of 1.2
- **Fix:** Other places in the palettes; a test asks for at least 3

---

**Total deviations:** 4 auto-fixed (bugs), 0 deferred
**Impact on plan:** None.

## Verification

| Check | Result |
|-------|--------|
| Clean `dotnet build -c Release` | 0 warnings, 0 errors |
| `dotnet test` | 1,200 passed (421 library, 779 web), 0 failed |
| 18,000 random recipes written, read and written again, in three languages | The same link, places right to a millionth of the width |
| 40,000 damaged links | No error, always a possible recipe |
| "Surprise me" in Chrome on this Mac, 300 draws | Usually 2 to 10 ms, the longest 80 ms |
| The complete scripts of chapters 1 to 10, probe in both languages | Passed. One speed check of chapter 4 failed once and passed in four repetitions; the version before behaves the same |

Planted faults: 62, only in the library. Four had to be written differently because they did not compile. Three were not reported in the first run: two tests became stricter, and one fault is found by the web tests, which had not run. A 63rd showed that a check was unnecessary, and the check is gone. The script is not part of the repository.

## Next Phase Readiness
- Ready for 05-02, the workbench
- The dark edge of the Buddhabrot in wide pictures remains until 05-03
- The sheets were drawn by a helper program. Whether the pictures look the same on the page has to be looked at in 05-02 and 05-03

---
*Phase: 05-generator*
*Completed: 2026-12-28*
