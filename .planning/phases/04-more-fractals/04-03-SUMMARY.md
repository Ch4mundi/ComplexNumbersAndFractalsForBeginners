# Phase 4 Plan 03: Chapter 10, Fractals in 3D Summary

**Chapter 10 in English and German: two dice show why order matters in space, a globe shows what is wrong with doubling both angles, the Mandelbulb can be turned, enlarged and cut open, and the flat Mandelbrot and Julia sets turn up as slices of bodies.**

## Accomplishments
- `/en/space` and `/de/space` with four experiments, three questions with closed answers, and four closed formula sections: why three parts are not enough, the rule of the Mandelbulb, calculating with four parts, how the graphics card finds a body
- The fourth and last drawing technique: a ray for every pixel, with light, shadow and dark corners. Coarse while something moves if the card is too slow, four looks per pixel at rest
- The words quaternion and Mandelbulb are explained and in the glossary
- Phase 4 is complete: every drawing technique that the generator needs exists
- The user approved the chapter on 2026-12-27

## New parts for the generator

| Part | Use |
|------|-----|
| `Body`, `Mandelbulb`, `JuliaBody`, `Point3` | Which points belong to a body after so many steps, how far away it is at least, and how close a path comes to 0 |
| `Photo`, `Seen` | What a camera sees at a pixel. The twin of the program for the graphics card, for the still picture and for tests |
| `BodyRule` | The third kind of `PictureRule`. The centre of the view holds the two angles of the camera and its width the zoom, so dragging, wheel, fingers, keys, buttons and flights work as in flat pictures. `From` finds the shorter way to another side |
| `PictureRule.Hold`, `FlatRule` | How far a view may go; what only flat pictures can do |
| `Track.Among(places, rowLength)` | A handle that jumps between the places of a grid, with all four arrow keys |

## Files Created/Modified
- `src/Fractals.Core/` - `Point3.cs`, `Body.cs`, `Photo.cs`; changed: `Colouring.cs`
- `src/Fractals.Web.Client/Demos/` - `DiceDemo.razor` and `Dice.cs`, `GlobeDemo.razor` and `Globe.cs`, `BulbDemo.razor`, `KnifeDemo.razor` and `Bodies.cs`; changed: `CardCheck.cs`
- `src/Fractals.Web.Client/Interop/` - `BodyRule.cs`; changed: `FractalView.cs`, `StillPicture.cs`, `Track.cs`
- `src/Fractals.Web/wwwroot/js/fractal.js`
- `src/Fractals.Web/Components/Pages/FractalsInSpace.razor`, `Content/Chapters.cs`, `Content/Glossary.cs` (two words)
- `tests/` - `BodyTests.cs`, `PhotoTests.cs`, `ChapterTenTests.cs`; changed: `ShellTests.cs`

## Decisions Made
- A body can be enlarged 200 times. Further in, neighbouring pixels are the same number for the graphics card
- Steps go from 2 to 20, not to 12 as planned: the Mandelbrot set can only be recognised at the cut from about 12 steps on. One step would be a ball that does not fit into the picture
- The estimate for the distance is certain for Julia bodies, but too large for a few points in ten thousand of a Mandelbulb. A formula that is always right makes the bulb grow thick sticks at its poles. The estimate only holds up to about 2 away from the middle
- Julia bodies are calculated with three numbers: squaring a number whose fourth part is 0 never makes a fourth part

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] The ring on the globe was said to become a line**
- **Found during:** Task 3 (a new unit test measured the drawing)
- **Issue:** At 45° only the middle of the ring has no width. The drawing shows a bow tie
- **Fix:** Sentence, text and question say what can be seen

**2. [Rule 1 - Bug] "Hardly anything is left" of a Julia body outside the black**
- **Found during:** Verification (looking at the pictures)
- **Issue:** The volume almost disappears, but threads and crumbs remain visible
- **Fix:** The text says that the body gets gaps, and further out only threads or crumbs are left

**3. [Rule 1 - Bug] Moving pictures were often new only in every second frame**
- **Found during:** Verification (pictures counted while the bulb turns)
- **Issue:** `fractal.js` asked for the next frame only after C# had moved the view in it. This concerned all fractal pictures since phase 1
- **Fix:** While something moves, it asks in advance, and draws only if there is something new

**4. [Rule 1 - Bug] Smaller ones**
- The German sentence below the globe needed one line more than was kept free; "1,8-mal" was torn apart on a phone; the longest formula did not fit on a phone

---

**Total deviations:** 4 auto-fixed (bugs), 0 deferred
**Impact on plan:** None.

## Verification

| Check | Result |
|-------|--------|
| `dotnet build -c Release --no-incremental` | 0 warnings, 0 errors |
| `dotnet test` | 1,057 passed (278 library, 779 web), 0 failed |
| Probe on the published build | Passed for ten chapters and the check page in both languages, the check page also with the real graphics card |
| Graphics card against C# | 12 pictures agree, three of them bodies, with the real card and with one that is only software |
| Everything the text asks for, done by a script in both languages and on a simulated phone | 153 checks passed. The cut faces are compared with the script's own Mandelbrot and Julia sets |
| The complete scripts of chapters 1 to 9 again | Passed |
| Speed in Chrome on this Mac | The page keeps 60 frames per second while the bulb turns, also at a phone's size. No task above 50 ms. With software instead of a card, it turns in a coarse picture and is sharp less than a second after it rests |
| Keys, finger, less movement, leaving in the middle, coming back 40 times, a lost graphics context | Works, no errors |
| Without a graphics card | Dice and globe work, the bodies are still pictures after about a second, and the page says why |
| Screenshots, 1280 and 375 px, light and dark | Looked at |
| Length without folds | 1,272 words in English, 1,217 in German |

Planted faults: 28 for the unit tests and 21 for the browser scripts. Seven were not reported in the first run. Two of these changes did not even compile, and one changed the light less than the comparison allows on purpose; they were replaced. The others showed gaps in the checks: no shadow, a knife height that is only almost 0, an ignored knife, a button that leaves the ring behind, and an arrow that stays behind the dice. After new checks, all were found. The script is not part of the repository.

Sources for the history: Wikipedia, "History of quaternions" (Hamilton's letter to his son of 1865) and Wikiquote for the bridge; Plus Magazine, November 2009, and Wikipedia for the Mandelbulb; the SIGGRAPH history archive for Alan Norton (1982) and for John Hart, Daniel Sandin and Louis Kauffman (1989).

## Next Phase Readiness
- Phase 4 complete. Ready for phase 5, the generator. Its shared design comes first: `phases/05-generator/05-DESIGN.md`
- "In short" already announces chapter 11; its link appears as soon as the chapter is published
- At 320 px, the second formula in the first fold is 7 pixels too wide and scrolls (06-01)
- Only tested in Chrome on this Mac. Safari, Firefox and a real phone follow in 06-01

---
*Phase: 04-more-fractals*
*Completed: 2026-12-27*
