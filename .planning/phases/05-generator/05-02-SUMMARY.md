# Phase 5 Plan 02: The Workbench Summary

**The page /generator exists in both languages: a large picture, its settings, undo, ready-made pictures and an address that is always a link to exactly this picture. It draws the Mandelbrot family, Newton and 3D. Nothing links to it yet, and search engines are told to leave it out.**

## Accomplishments
- One place holds the state, the history of recipes. Every control makes a new recipe, and everything on the page is drawn from it
- Mandelbrot family with the small picture and "Swap", Newton with 2 to 5 solutions to drag and longer or shorter steps, 3D bodies with power, steps, knife and the map for the Julia body
- Five palettes, repeat, shift and bands for all three kinds. Newton takes one colour of the palette for each solution
- On a phone, the picture stays at the top while the settings scroll below it
- Fifteen ready-made pictures, drawn by a tool from their own recipes
- The user looked at the page and approved on 2026-12-28

## New parts for the next plans

| Part | Use |
|------|-----|
| `Workbench.razor` | `Change(next, what)`, `Choose`, `Undo`, `Redo`, `Show`. The settings of a kind only get a recipe and report a `Change` |
| `Drawing` | From a recipe to the rule for the graphics card. Copies, clouds and own formulas are still missing here |
| `ColourScale`, `StepScale` | What the sliders for colours and steps mean for each kind |
| `FractalCanvas` | The picture without a frame, split from `FractalFrame`. `Seen` reports every movement, `DrawStillAsync` draws without a graphics card |
| `FractalView.Stay` | Ends a gliding zoom, and nothing else |
| `View.IsLike(other, size)` | Whether anybody could see a difference between two views |
| `WorkbenchPage` | The address: at most two changes per second, the last one also when the visitor leaves. The link to the other language goes along |
| `tools/generator/pictures.cs` | Draws the ready-made pictures as PAM files. `cwebp` makes them small |

## Files Created/Modified
- `src/Fractals.Web.Client/Generator/` - the workbench and its parts
- `src/Fractals.Web.Client/Controls/` - `FractalCanvas` (new), `FractalFrame`
- `src/Fractals.Web.Client/Interop/` - `WorkbenchPage.cs` (new), `FractalView.cs`, `Plane.cs`, `Colour.cs`; `Demos/PaletteNames.cs`, `CardCheck.cs`
- `src/Fractals.Web/` - `Components/Pages/Generator.razor`, `wwwroot/js/workbench.js`, `fractal.js`, `plane.js`, `wwwroot/images/generator/` (18 pictures, 268 kB)
- `src/Fractals.Core/` - `Palette.cs`, `Colouring.cs`, `View.cs`, `Recipes/Motif.cs`, `Recipe.cs`, `Surprise.cs`
- `tools/generator/pictures.cs`
- `tests/` - `GeneratorTests.cs` (new); `ShellTests.cs`, `ChapterEightTests.cs`, `PaletteTests.cs`, `RecipeTests.cs`, `SurpriseTests.cs`, `ViewTests.cs`

## Decisions Made
- One finger scrolls the page also in the workbench, two fingers move the picture, as in all chapters
- A ring belongs to its number and not only to its letter, because the map and Newton both have a "c"
- "Surprise me" uses all palettes for Newton, and draws again when fewer than 8 % of the points lie at a border

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] A gliding zoom went on after "undo" and "back to the start"**
- **Fix:** `Stay`. The first version of it also ended the visitor's own movements and broke flights in chapters 7, 8 and 10. The run of all chapters found that

**2. [Rule 1 - Bug] After zooming in and out, the page did not notice that it was back at the beginning**
- **Fix:** `View.IsLike`

**3. [Rule 1 - Bug] After a change of the kind, the ring c moved the wrong solution**

**4. [Rule 1 - Bug] On a phone, the chosen kind could be out of sight, and a ring with the focus could be behind the large picture**
- **Fix:** The row scrolls to it; the rule for the focus also covers the rings

---

**Total deviations:** 4 auto-fixed (bugs), 0 deferred
**Impact on plan:** None.

## Verification

| Check | Result |
|-------|--------|
| `dotnet build -c Release` | 0 warnings, 0 errors |
| `dotnet test` | 1,246 passed (430 library, 816 web), 0 failed |
| Browser script of the workbench in both languages: computer, phone, without a graphics card | Passed. The last change, one line of CSS for narrow windows, was followed by the phone part again |
| The complete scripts of chapters 1 to 10, `/en/check` on the graphics card | Passed, except for one check in chapter 4, see below |
| Planted faults | 32 of 32 found. Five were missed in the first run; the checks for them were added, and one of these found the hidden ring |

The scripts are not part of the repository.

## Open Points
- **A finger on a ring:** once, in chapter 4, a simulated finger did not move the first ring, and during the next movement the page slid by 27 pixels. Something similar happened once in chapter 2. It did not happen again in 130 repetitions, also with a busy processor, and nothing on the page moves by itself while it loads. The cause is unknown. To be tried on a real phone in 06-01
- The three pictures for copies, clouds and own formulas in the row of kinds came from a temporary script. The tool draws them again in 05-03 and 05-04
- Only tested in Chrome

## Next Phase Readiness
- Ready for 05-03, copies and clouds
- The dark edge of the Buddhabrot in wide pictures remains until 05-03
- What a link or a PNG cuts off on a square phone picture has to be shown when saving (05-05)

---
*Phase: 05-generator*
*Completed: 2026-12-28*
