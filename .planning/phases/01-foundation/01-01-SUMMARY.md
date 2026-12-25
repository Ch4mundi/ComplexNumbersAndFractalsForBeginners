# Phase 1 Plan 01: Library for Orbits, Steps and Deep Zoom Summary

**`Fractals.Core` without packages: orbits and step counts for the whole Mandelbrot family, pairs of doubles, the precise reference orbit, the C# twin of the shader checked against exact arithmetic up to 10^13, and the view; 108 NUnit tests pass in 2 seconds**

## Accomplishments
- The method for deep zoom is proven in C#. Share of 960 sample points with exactly the same count as `BigInteger` with 200 binary digits: 98.0 % at 10^3, 94.5 % at 10^6, 90.0 % at 10^9, 80.9 % at 10^13. That is within 1.5 points of what the graphics card reached in 01-FINDINGS
- With an orbit of plain doubles it is only 49.1 % at 10^13. A test keeps it that way, so that nobody simplifies it
- The number below the pointer stays the same within 1e-29 through 200 zoom steps to 10^13 and 200 back. Two pixels are 3e-16 apart there
- All numbers for the texts are confirmed: 30, 312 and 3140 steps at the tip of the heart, the area 1.51, the orbits of i and -1

## The public parts

| Part | Use it for |
|------|------------|
| `Family.Mandelbrot`, `.BurningShip`, `.Tricorn`, `.WithPower(2..8)` | The rule. `Next(z, c)` is one step, with `Complex` or with plain doubles. `Power` |
| `Orbit.Points(family, start, c, count)` | The path of a point, to draw it. Shorter if it flees |
| `Orbit.CircleLength(family, start, c)` | 1, 2, 3 ... or null: the circle in which an orbit ends |
| `Escape.Count(family, start, c, limit)` | Whole steps until the distance is greater than 2, or the limit |
| `Escape.Smooth(family, start, c, limit)` | The same with decimals for colours. Null exactly where `Count` reaches the limit. `SmoothRadius` is 100 |
| `TwoDoubles` | A number with about 32 digits: `+`, `-`, `*`, from a double, `(double)` or `.High`, `ToString` and `TryParse` without loss, such as `0.1~3E-18` |
| `ReferenceOrbit.Of(cx, cy, limit)` | The orbit as floats x, y, x, y ... for the texture. `Points` gives the same with all digits |
| `Differences.Count(orbit, dcx, dcy, limit)` | Twin of the shader loop, with floats |
| `View(X, Y, Width)` | `At`, `ZoomAround`, `MoveBy`, `PixelStep`, `Zoom`, and the two deepest widths |

**The two kinds of pictures:** Mandelbrot is start 0 and c = the pixel. Julia is start = the pixel and c fixed.
**Pixels** count from the upper left corner, down is positive, and the middle of the first pixel is at 0.5. y of the plane goes up. In WebGL `gl_FragCoord.y` goes up as well.

## Files Created/Modified
- `ComplexNumbersAndFractalsForBeginners.slnx`, `global.json`, `Directory.Build.props`, `.gitignore` - Solution and build settings, as in the Fourier project, version 0.1.0
- `src/Fractals.Core/` - `Family.cs`, `Orbit.cs`, `Escape.cs`, `TwoDoubles.cs`, `ReferenceOrbit.cs`, `Differences.cs`, `View.cs`
- `tests/Fractals.Core.Tests/` - `OrbitTests.cs`, `EscapeTests.cs`, `TwoDoublesTests.cs`, `DeepZoomTests.cs`, `ViewTests.cs`, and `Exact.cs`, the exact arithmetic with `BigInteger`
- `.planning/phases/01-foundation/01-FINDINGS.md` - The end of the graphics card's numbers corrected, see below

## Decisions Made
- One loop for all rules. It makes 380 million steps per second for z² on this Mac (not in the browser), so a second, faster one is not needed yet. 04-02 (Buddhabrot) should measure again in the browser
- `Smooth` returns null for "stays inside" instead of the limit, so that nobody colours the inside by accident
- An orbit is a plain `float[]`, not a class: it goes straight into a texture
- The parts in a text are separated by `~`, and `+` never appears, because in an address a plus means a space

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] A pixel step of exactly 2^-23 is too small**
- **Found during:** Task 3 (the test that neighbouring pixels differ)
- **Issue:** The plan sets the end of the zoom without differences at a pixel step of 2^-23. There the middle of every pixel lies halfway between two floats, and for every even picture width the columns become equal in pairs: 500 different ones instead of 1000. The shader would have done the same
- **Fix:** 1.01 x 2^-23. All columns differ, for widths from 390 to 4096. The zoom still ends at about 25,000
- **Files modified:** src/Fractals.Core/View.cs, tests/Fractals.Core.Tests/ViewTests.cs, 01-FINDINGS.md
- **Verification:** The test calculates like the shader, with 200 centres for each of four widths, and fails with 2^-23
- **Commit:** this plan's commit

**2. [Rule 2 - Missing Critical] `Smooth` ends if c is further away than 2**
- **Found during:** Task 2
- **Issue:** The rule "further away than 2 never comes back" holds only if c is not further away than 2. z² - 6 leads from 3 to 3, and the search for the larger radius would never have ended
- **Fix:** At most 64 further steps, then null
- **Files modified:** src/Fractals.Core/Escape.cs, tests/Fractals.Core.Tests/EscapeTests.cs
- **Verification:** A test with exactly this case
- **Commit:** this plan's commit

### Deferred Enhancements

None.

---

**Total deviations:** 2 auto-fixed (1 bug, 1 missing critical), 0 deferred
**Impact on plan:** None on structure or scope. 01-04 has to use `View.DeepestWithoutDifferences` and not 2^-23.

## Verification

| Check | Result |
|-------|--------|
| `dotnet --version` in the folder | 10.0.405 |
| `dotnet build -c Release`, from scratch | 0 warnings, 0 errors |
| `dotnet test` | 108 passed, 0 failed, 2 seconds |
| `PackageReference` in `Fractals.Core.csproj` | none |
| XML comment on every public part | none missing (one-off build with `GenerateDocumentationFile`) |

29 copies of the code with one deliberate fault each were tested, among them the three from the plan: count off by one (10 tests fail), second double ignored (6), orbit not restarted (2). 28 were caught at once. A Burning Ship that folds only x was not, because all points in the tests lay above the axis. The test now uses all four quadrants and catches it.

## Issues Encountered
- `Smooth` seemed to jump by 8 steps for z⁸. The line in the test crossed a branch of the set thinner than 1e-14, so the curve is only very steep there. The test now halves every large difference until it disappears or proves to be a jump
- `.gitignore` is itself ignored by the owner's `~/.gitignore_global`. Added once with `git add -f`, as in the Fourier project
- `~/.dotnet` also contains SDK 11.0.100. Inside this folder `global.json` picks 10.0.405; outside of it `dotnet` means 11

## Next Phase Readiness
- Ready for 01-02: the client project can reference `Fractals.Core`
- For 01-04: `ZoomAround` has a deepest width but no widest one. How far out a visitor may zoom is for the fractal view to decide
- For 01-04: at a width of 3 a picture of 1000 x 600 shows only 1.8 of the height of 2.3 that the Mandelbrot set needs. The first view has to be wider
- Nothing was measured in the browser here; that is part of 01-03 and 01-04

---
*Phase: 01-foundation*
*Completed: 2026-12-25*
