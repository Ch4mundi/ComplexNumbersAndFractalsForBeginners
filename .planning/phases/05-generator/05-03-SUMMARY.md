# Phase 5 Plan 03: Copies and Clouds Summary

**Five of six kinds can be chosen now. Copies and clouds are drawn by C# and need no graphics card. They can be moved and zoomed like the others, copies up to a billion times. Every kind can have own colours and fill the screen. Only the own formula is missing.**

## Accomplishments
- Copies: dragon curve, snowflake, fern, triangle and tree, with rings or two sliders, steps from 0 to "down to the pixel", and a way back to the usual shape
- Clouds: Clifford, de Jong and the Buddhabrot. They grow while the visitor watches, and the page says how far they are. Veils and glow change without counting again
- While something moves, the old picture is moved and enlarged. The new one takes its place as soon as it shows more
- Own palettes with two to six colours, for all kinds, in the link and with undo
- Full screen with zoom and a way back. Where the browser has no full screen (iPhone), the picture fills the window
- Without a graphics card, the generator begins with the dragon curve
- The user looked at the page and approved on 2026-12-28

## New parts for the next plans

| Part | Use |
|------|-----|
| `DrawnPicture` | A picture that grows in portions of about a millisecond. `CopiesPicture` and `CloudPicture`. The tool for the ready-made pictures uses it already, the PNG (05-05) can do the same |
| `CopiesRings` | Where the rings of a pattern are, and the nearest place that is allowed |
| `MovableView` | View, zoom and notes, the same for the graphics card (`FractalView`) and for C# (`DrawnView`) |
| `gestures.js` | Mouse, fingers, wheel and keys for both. `fractal.js` and `drawn.js` use it |
| `HeldTrack` | A ring that stays within the allowed places and is attracted by its usual place |
| `PlaneOptions.IsMovable` | Rings outside of a movable picture stay there |
| `Palette` | Own colours; `ForACloud` puts them in order from dark to bright |
| `WorkbenchPage.Enlarge`, `Reduce` | Full screen, also without the function of the browser |

## Files Created/Modified
- `src/Fractals.Core/Drawn/` (new) - `DrawnPicture.cs`, `CopiesPicture.cs`, `Tuft.cs`, `CloudPicture.cs`
- `src/Fractals.Core/` - `Recipes/CopiesRings.cs` (new), `Recipes/Motif.cs`, `Palette.cs`, `Colouring.cs`, `Exposure.cs`, `HitMap.cs`, `Buddhabrot.cs`
- `src/Fractals.Web.Client/Interop/` - `MovableView.cs`, `DrawnView.cs` (new); `FractalView.cs`, `Plane.cs`, `Track.cs`, `WorkbenchPage.cs`
- `src/Fractals.Web.Client/Generator/` - `CopiesSettings.razor`, `CloudSettings.razor`, `CloudProgress.razor` (new); `ColourSettings.razor`, `ColourScale.cs`, `Drawing.cs`, `Names.cs`, `RuleLine.razor`, `SmallPicture.razor`, `Workbench.razor`
- `src/Fractals.Web.Client/Controls/FractalCanvas.razor`; `Demos/` - `CloserDemo.razor`, `OwnDemo.razor`, `SpotDemo.razor`, `PaletteNames.cs`
- `src/Fractals.Web/wwwroot/` - `js/gestures.js`, `js/drawn.js` (new); `js/fractal.js`, `js/plane.js`, `js/workbench.js`, `app.css`, `images/generator/` (ten pictures for copies and clouds)
- `tools/generator/pictures.cs`
- `tests/` - `DrawnTests.cs` (new); `PaletteTests.cs`, `GeneratorTests.cs`, `TrackTests.cs`

## Decisions Made
- The zoom of the Buddhabrot ends at 8 times and not at 25 as in the design. Deeper inside, too few points land in the picture, and it would stay grainy
- A still picture has no rings, because dragging them would do nothing there
- The button for full screen stands beside undo and redo, not beside the zoom. There, it would have broken the labels on a phone into two lines
- No `DrawnCanvas.razor` as in the plan: `DrawnView` puts its canvas into the workbench itself

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug, already in 05-02] A link to an enlarged Newton picture moved the solutions**
- **Issue:** `plane.js` brought every ring back into sight when the picture got its size. The link then showed another picture, without a word
- **Fix:** `PlaneOptions.IsMovable`

**2. [Rule 1 - Bug, already in 05-02] Without a graphics card, the address was written although nothing had changed, and the first still picture sometimes had the wrong colours**

**3. [Rule 1 - Bug] On a phone, at the very end of the page, the page was one pixel off after the full screen**
- **Fix:** The room for the picture keeps its exact height, not a rounded one. A check for a planted fault found that

---

**Total deviations:** 3 auto-fixed (bugs), 0 deferred
**Impact on plan:** None.

## Verification

| Check | Result |
|-------|--------|
| `dotnet build -c Release` | 0 warnings, 0 errors |
| `dotnet test` | 1,295 passed (465 library, 830 web), 0 failed |
| Browser script of the workbench in both languages: computer, phone, without a graphics card | Passed. After the last small changes, the parts for copies, clouds, full screen and the phone ran again |
| The complete scripts of chapters 1 to 10, `/en/check` on the graphics card | Passed, before the last small changes |
| Planted faults | 63 of 63 found (31 new, 32 from 05-02). Seven were missed in the first run, and the checks for them were made stronger. A 64th had no effect that anybody could see: Blazor tidies the header by itself when the page changes. It was taken off the list |

The scripts are not part of the repository.

## Open Points
- A finger on a ring in chapters 2 and 4, on a real phone (06-01), see 05-02-SUMMARY.md
- Full screen on an iPhone was only imitated, by taking the function away from Chrome (06-01)
- Only tested in Chrome

## Next Phase Readiness
- Ready for 05-04, own formulas
- The picture for own formulas in the row of kinds still comes from a temporary script. The tool draws it again in 05-04
- What a link or a PNG cuts off on a square phone picture has to be shown when saving (05-05)

---
*Phase: 05-generator*
*Completed: 2026-12-28*
