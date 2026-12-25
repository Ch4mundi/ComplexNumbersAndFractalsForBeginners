# Phase 1 Plan 03: The Plane, Self-Check and Probe Summary

**A plane of numbers whose points can be dragged by mouse, by one or two fingers and by keys, one place that writes complex numbers in both languages, a self-check page, and a probe that tells with one command whether a build works in a real browser**

## Accomplishments
- `Plane`: grid, axes with numbers ("2i", "−i"), arrows, paths, shapes, angles, dots, names and rings to drag. C# calculates, JavaScript only turns places into pixels
- Every ring is an element of its own above the canvas. So Tab reaches each one, a screen reader gets its name and place, and a finger beside it scrolls the page, all without extra code
- Where a ring may go (anywhere, on a circle, on a line, in steps) is decided in C# and tested without a browser
- `PlaneNumber` writes "2 + 3i", "−1,5 − i", "3.61 at 56°", never "1i", "+ −2i" or "−0"
- `/en/check` and `/de/check` pass on the published build in about 2.4 seconds: numbers, plane, speed, version

## How to add a demo

```razor
@implements IDisposable
@inject NavigationManager Navigation

<fieldset class="experiment" data-demo="sum" data-ready="@(_isReady ? "true" : "false")" disabled="@(!_isReady)" aria-label="@Lang.Pick("Experiment: ...", "Experiment: ...")">
    <div id="@PlaneId" class="plane"></div>
    <div class="controls"><Slider ... @bind-Value="_length" @bind-Value:after="Draw" /></div>
    <p class="reading" role="status"><DemoLoading Lang="Lang" IsReady="_isReady">z = @PlaneNumber.Write(Lang, _z)</DemoLoading></p>
</fieldset>

@code {
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender) { return; }
        _plane = await Plane.CreateAsync(Navigation, PlaneId, new PlaneOptions(Lang, new Area(-4, -3, 4, 3), "..."));
        Draw();
        _plane.AddHandle("z", _z, Colour.Arrow1, Track.Free(snap: 0.01), z => { _z = z; Draw(); StateHasChanged(); });
        _isReady = true;
        StateHasChanged();
    }

    private void Draw() => _plane?.DrawArrow("z", 0, _z, Colour.Arrow1, "z");

    public void Dispose() => _plane?.Dispose();
}
```

- The page puts it into `<Demo Lang="Lang">...</Demo>` with `@rendermode="InteractiveWebAssembly"`
- Never write `@using System.Numerics` in a demo: it has a `Plane` of its own. `Complex` is there already (`_Imports.razor`)
- `snap: 0.01` is not noticed while dragging, and the numbers in the text are then exact: a visitor who checks a sum gets the same result
- `StateHasChanged()` is needed in the function for the ring, because the call does not come from Blazor
- For an arc from 0 to a number, use `PlaneNumber.Direction(z)`, not `z.Phase`. Otherwise the text says 333° and the arc goes 27° the other way
- Other shapes than 4:3: `style="--shape: 1"` on the element of the plane

## What `Plane` can do

| Call | Draws |
|------|-------|
| `DrawArrow(name, from, to, colour, label, isFaint)` | An arrow. The label stands beyond its point, faint means thin and dashed |
| `DrawPath(name, points, colour, style, thickness)` | A line, dots, or both. Points far outside are allowed |
| `DrawShape(name, corners, colour)` | A closed shape with a pale filling |
| `DrawAngle(name, centre, from, to, colour, label, radius)` | An arc with a point. Radius in pixels. In a small angle, the label moves outwards |
| `DrawLabel(name, place, label, colour, hasDot)` | A dot with a name, or only the name |
| `ShowUnitCircle(isShown)`, `Remove(name)` | |
| `AddHandle(name, place, colour, track, moved, describe)` | A ring to drag. Returns a `Handle` with `Place` and `MoveTo` |
| `Visible` | The part that can be seen now. At least the area from the options, usually more on two sides |

The same name replaces the old drawing. What was drawn first lies at the bottom, all labels lie on top.

| Track | Rings go |
|-------|----------|
| `Track.Free(snap)` | Everywhere that can be seen |
| `Track.Circle(centre, radius, snapInDegrees)` | Around a circle |
| `Track.Line(from, to, snap)` | Along a line, from end to end |

| Key | Moves a free ring | On a circle or line |
|-----|-------------------|---------------------|
| Arrows | 0.1, or one step of `snap` if that is larger | 1° or 0.1. Right and up go on, left and down go back |
| With Shift | ten steps | ten steps |
| Page Up, Page Down | ten steps up, down | ten steps |
| End, Home | ten steps to the right, left | ten steps |

## Files Created/Modified
- `src/Fractals.Web/wwwroot/js/plane.js`, `scale.js`, `turn.js`, `app.css` - Drawing, round numbers, turns for the browser, styles
- `src/Fractals.Web.Client/Interop/` - `Plane.cs` (with `Handle`), `Track.cs` (with `Area`), `Colour.cs`, `JsModules.cs`, `Turn.cs`
- `src/Fractals.Web.Client/Controls/` - `PlaneNumber.cs`, `Slider.razor`, `RunButton.razor`
- `src/Fractals.Web.Client/Demos/` - `SelfCheck.razor`, `StepBenchmark.cs`, `DemoLoading.razor`, `Portions.cs`
- `src/Fractals.Web.Client/Localization/Lang.cs` - All numbers of the site have a real minus sign
- `src/Fractals.Web/Components/Pages/Check.razor`, `tools/probe/probe.mjs`
- `tests/Fractals.Web.Tests/` - `PlaneNumberTests`, `TrackTests`, `PortionsTests` are new, `ShellTests` knows the check page

## Decisions Made
- A ring is held where it was touched and does not jump to the finger, so a finger does not hide the point
- If the window becomes smaller and a ring would be outside, it moves to the edge
- Whole numbers have lines whenever they are 28 to 170 pixels apart, so phone and desktop show the same grid. On a phone only every second line has a number
- A minus sign instead of a hyphen in all numbers: it is as long as a plus, and screen readers tend to skip hyphens
- The self-check needs at least 5 million steps per second. This Mac makes 48 million in the published build (`Escape.Count`; the bare loop in 01-FINDINGS made 90)

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] The self-check did not notice that no arrow was drawn**
- **Found during:** Task 3 (planted faults)
- **Issue:** As in the Fourier project, it looked for the colour of the arrow anywhere on the canvas. But the name of the arrow has the same colour
- **Fix:** It looks where each item has to be. So it also finds a picture that is upside down
- **Files modified:** plane.js
- **Verification:** Both faults planted again, both caught
- **Commit:** this plan's commit

**2. [Rule 1 - Bug] Labels collided with lines**
- **Found during:** Task 1 (screenshots)
- **Issue:** The axis showed through the gaps of "z + w" and looked like minus signs. In a small angle, "27°" lay on its arrow
- **Fix:** A wider dark edge around names, and a place for angle names that depends on the room between the sides
- **Files modified:** plane.js
- **Verification:** Screenshots of angles of 11, 27, 73, 129, 189 and 333°
- **Commit:** this plan's commit

**3. [Rule 2 - Missing Critical] One direction for text and arc**
- **Found during:** The same screenshots
- **Issue:** .NET counts directions from -180° to 180°, the text from 0° to 359°
- **Fix:** `PlaneNumber.Direction`
- **Files modified:** PlaneNumber.cs, SelfCheck.razor
- **Verification:** Unit tests
- **Commit:** this plan's commit

### Changed

- Instead of `device-pixel-content-box`, which Safari does not know, the plane listens to changes of the resolution itself. That is one way for all browsers

### Deferred Enhancements

None.

---

**Total deviations:** 3 auto-fixed (2 bugs, 1 missing), 0 deferred
**Impact on plan:** None on structure or scope.

## Verification

Input was tested on a throwaway page that uses everything the plane can do, with real mouse, touch and key events in headless Chrome.

| Check | Result |
|-------|--------|
| `dotnet build -c Release --no-incremental` | 0 warnings, 0 errors |
| `dotnet test` | 281 passed (113 library, 168 web), 0 failed |
| Probe on the published build, both languages in parallel | Passed |
| Mouse: place in C# and ring compared with the pointer | 0.00 px off |
| Finger, held 19 px beside the middle | 0.26 px off, and the page does not move |
| Finger beside the rings | Scrolls the page, no ring moves |
| Two fingers | Move two rings at once |
| Keys | All rings and controls in order with Tab, all keys as in the table, the page does not scroll |
| 500 pointer moves within one frame | Arrive in C# as one |
| Work per move, ring and slider | Middle 3 ms, worst 11 ms. Slowed down four times: worst 20 ms |
| Very first move of a slider | 16 ms, slowed down 52 ms: just above the limits of 16 and 50 ms, once per visit, because .NET still interprets the code |
| Colour scheme, resolution and window size change while it is open | Drawn anew, rings stay reachable |
| Opening and leaving 20 times | The same number of nodes and listeners as before |
| Leaving while it loads, 15 different moments | No error |
| Self-check at 320, 740, 960 and 1600 px, each with 1, 1.5, 2, 2.625 and 3 pixels per CSS pixel | All 20 passed, no horizontal scrolling |

Planted faults: 17 of 17 were caught by the unit tests (two only after the tests had been improved), and 7 of 7 by the probe: a demo that never gets ready, a request to another server, a missing script, an arrow or an angle that is not drawn, a picture upside down, an error in C#.

## Issues Encountered
- Chrome's slowdown stops the page now and then instead of making everything slower. It is useful for long work, not for work of 2 ms
- What Chrome's tools show for the value of a slider is not the text for screen readers. The text is set (`aria-valuetext`), but no real screen reader has read it yet

## Next Phase Readiness
- Ready for 01-04: `fractal.js` can take over from `plane.js` how it resizes, watches the resolution and disposes
- `Portions` is tested in .NET, `turn.js` has not run in this app yet. 01-04 or 04-02 will be the first to use them
- Only tested in Chrome on this Mac. Firefox, Safari, Windows, a real phone and a real screen reader follow in 06-01

---
*Phase: 01-foundation*
*Completed: 2026-12-25*
