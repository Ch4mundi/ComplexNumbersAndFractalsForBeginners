# Phase 1 Plan 04: The Fractal View Summary

**Seven kinds of fractal pictures, drawn by the graphics card and compared with the C# library, that can be moved and zoomed without waiting, the Mandelbrot set up to 10 trillion times**

## Accomplishments
- The card counts first and colours second. So colours change without counting again, and an old picture follows the hand while a new one grows
- The Mandelbrot set goes to 10¹³ with differences to one orbit of 32 digits. All other rules use the numbers of the card and end at about 32,000 times, before blocks appear
- Mouse, wheel, trackpad, two fingers, double click, buttons and keys. The page can always be scrolled past the picture
- Two new checks on `/en/check` compare seven pictures with C# and the deepest one with counts from exact arithmetic, on the device of the visitor
- Five palettes, all of which also work for people who confuse red and green
- The user tried the view on 2026-12-25 and approved it

## How to use it

```razor
<FractalFrame Lang="Lang" Description="..." Rule="_rule" Colouring="_colouring" Ready="view => ..." Changed="view => ..." />
```

`FractalFrame` brings the buttons, the zoom in numbers and all explanations. `Rule` and `Colouring` can be changed at any time. Keep them in fields: a new equal object is fine, a different one starts a new picture. `--shape` sets the shape of the picture (5 / 3, on phones 1).

| What | How |
|------|-----|
| Mandelbrot picture | `new FractalRule(Family.Mandelbrot)`, also `Family.WithPower(3)`, `BurningShip`, `Tricorn` |
| Julia picture | `new FractalRule(Family.Mandelbrot, c)`. If only c changes, the view stays where it is |
| Colours | `new Colouring(Palette.Embers, Density: 0.12, Shift: 0.91, HasBands: false)` |
| Where the picture is | `view.View` (centre with 32 digits, width), `view.Zoom`, `view.Size`, `view.Limit` |
| Go somewhere | `view.LookAt(...)`, `view.GoHome()`, `view.ZoomBy(2)` |
| Number of steps | `view.SetLimit(1000)`, `view.SetLimit(null)` lets it grow with the zoom: 300, and 500 more for every factor of 10 |
| Wait and read | `await view.FinishedAsync()`, `view.Read(pixels)` returns the steps that the card has counted |

- `Ready` is not called without WebGL 2. Then there is a sentence and a still picture from C#, and the demo keeps its own controls switched off
- At most two on a page. Each one has its own WebGL context, which is given back at once when the page is left

## Measured on this Mac (published build)

| What | With graphics card | Without (SwiftShader) |
|------|------|------|
| 1000 x 600 at 10¹³, with orbit | 60 to 110 ms | 2.2 s |
| Orbit of 7,000 steps in C# | about 5 ms, before 30 ms | the same |
| Longest frame while zooming from 1 to 10¹³ and back | 19 ms | 19 ms, on a quiet Mac |
| Tasks above 50 ms on the page | none | none |
| Pixels with exactly the right count at 10¹³ (240 known ones) | 83 % | 81 % |
| Self-check page | 2.6 s | 6.6 s |

## Files Created/Modified
- `src/Fractals.Core/` - `Palette.cs`, `Colouring.cs`, `KnownPicture.cs` are new. `ReferenceOrbit.cs` is now an orbit that can be continued. `View.cs` knows the number of steps, the way back, and where an old picture lies in a new view. `Escape.Smooth` may be negative, `Family.Fold` is public
- `src/Fractals.Web/wwwroot/js/fractal.js` - Both shaders, portions, gestures, loss of the card
- `src/Fractals.Web.Client/Interop/FractalView.cs`, `StillPicture.cs`, `Controls/FractalFrame.razor`, `Demos/CardCheck.cs`, `Demos/SelfCheck.razor`, `Localization/Lang.cs` (`Large`: "2.5 million", "10 Billionen")
- `tools/probe/probe.mjs` - `--card` uses the graphics card
- Tests: `PaletteTests`, `KnownPictureTests`, `FractalRuleTests` are new

## Decisions Made
- The numbers lie in a texture of whole numbers (RG32UI): steps, and the bits of the float with decimals. Every device with WebGL 2 can write that, so neither `EXT_color_buffer_float` nor packing into RGBA8 is needed, and the steps are exact
- The reference point is the place below the pointer. It stays in the picture during a whole zoom, so the orbit only gets longer and is not calculated again
- Colours follow the square root of the steps. Otherwise they flicker near the edge
- The zoom shown is the one compared with the start, which is wider in a wide window. It ends at exactly 10 trillion everywhere

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] Without a graphics card, deep pictures never got finished**
- **Found during:** Task 3 (first run of the probe)
- **Issue:** The time for repainting was counted as time for counting, so portions shrank to a single row. And one row takes as long as 16, because the rows are shared between the cores of the processor
- **Fix:** One fence before and one after each portion, at least 16 rows, and at most ten repaints per second while a picture grows
- **Verification:** From more than 27 s to 2.2 s

**2. [Rule 1 - Bug] A round edge around Julia pictures**
- **Found during:** Screenshots
- **Issue:** The smooth number of steps was cut off at 0, so all colours outside of the circle with radius 2 were the same
- **Fix:** It may be negative, in library and shader
- **Verification:** Two unit tests, screenshots

**3. [Rule 2 - Missing Critical] The orbit was too slow for phones**
- **Found during:** Measuring the deep picture
- **Issue:** Small structs are slow in the browser: 30 ms here, a tenth of a second or more on a phone, for every new picture
- **Fix:** One loop with plain doubles, and orbits that can be continued
- **Verification:** Error after 6,000 steps below 10⁻²¹, compared with exact arithmetic

**4. [Rule 1 - Bug] The probe waits forever while the screen is dark**
- **Found during:** A test that stopped for ten minutes
- **Issue:** Chrome then takes the page for hidden and gives it no frames
- **Fix:** The probe tells Chrome to treat the page as visible
- **Verification:** The stopped page went on at once

### Not reached

- **A portion below 50 ms without a graphics card.** In a deep picture that lies completely inside the set, the smallest portion takes 110 to 200 ms there. With a card it is below 50 ms
- **While the Mac was busy with other work,** single frames without a card took up to 680 ms

### Deferred Enhancements

- Several samples per pixel. Very deep pictures look grainy on screens with low resolution. A matter for the generator

---

**Total deviations:** 4 auto-fixed (3 bugs, 1 missing), 1 deferred
**Impact on plan:** None on structure or scope.

## Verification

| Check | Result |
|-------|--------|
| `dotnet build -c Release --no-incremental` | 0 warnings, 0 errors |
| `dotnet test` | 328 passed (135 library, 193 web), 0 failed |
| Probe on the published build, both languages, with and without a card | Passed |
| Seven pictures without zoom and at 10⁹ against C#, all views without symmetry | At least 95 % and 85 % of 240 pixels right, decimals within 0.01 for orbits below 40 steps |
| Point below the pointer, 1 to 10¹³ and back with the wheel | 2 · 10⁻¹⁴ px off |
| Two fingers | Factor 2.880 of 2.880, 0.00 px off |
| Card alone at its deepest place | No two neighbouring rows or columns are equal |
| Card taken away and given back | A sentence, then the same picture |
| Browser without WebGL, and a card that refuses the program | A sentence and a still picture, everything else works |
| Opening and leaving over 30 times | The same number of nodes and listeners, no warning about contexts |
| Screenshots at 1, 1,400, 10⁶, 10⁹ and 10¹³, phone, dark, five palettes | Looked at |

The comparison uses 240 pixels per picture instead of 960, because it runs on the device of every visitor. The unit tests use 960.

Planted faults: 11 of 11 in shader and orbit were caught by the probe, among them a changed sign and an orbit from plain doubles, and 14 of 14 in the library by the unit tests.

## Issues Encountered
- Chrome's emulation of a high resolution halves the values of the wheel
- For long orbits, the decimals depend on the last digit of the card's numbers. Only the first 40 steps can be compared

## Next Phase Readiness
- Ready for 01-05
- Only tested in Chrome on this Mac. Safari, Firefox, Windows and a real phone follow in 06-01. Phones often have the least precise graphics cards, so the check page is worth a look there first

---
*Phase: 01-foundation*
*Completed: 2026-12-25*
