# Phase 4 Plan 02: Chapter 9, Clouds of points Summary

**Chapter 9 in English and German: two neighbours part and still paint the same picture, one point jumps up to 100 million times and becomes a cloud, a line turns out to be a bundle of lines, and the fleeing paths of the Mandelbrot set together form the Buddhabrot.**

## Accomplishments
- `/en/clouds` and `/de/clouds` with four experiments, three questions with closed answers, and three closed formula sections: the two rules, how bright a pixel becomes, the Buddhabrot in four steps
- The third technique: C# counts hits in portions, and the picture grows while the page keeps reacting. It needs no graphics card
- Chaos from chapter 5, the dimension from chapter 4 and the paths of chapter 7 come back, each in a picture of its own
- The words attractor and Buddhabrot are explained and in the glossary
- The user approved the chapter on 2026-12-27

## New parts for the next chapters and the generator

| Part | Use |
|------|-----|
| `HitMap` | Counts how often each pixel of a view is hit |
| `Attractor` | Clifford's and de Jong's rule with four settings, the frame that holds every landing, and the loop if the point ends in one |
| `Buddhabrot` | Random c in portions, three hit maps at once for at most 20, 200 and 2000 steps |
| `Exposure`, `Tone`, `Palette.ForClouds` | From counts to colours: with the logarithm, evenly, only hit or not, or three maps as red, green and blue |
| `CloudFrame`, `CloudView`, `cloud.js` | A picture that grows: `Grow(work, develop)`. It rests while it is out of sight, and an old picture can be enlarged until the new one is ready |

## Files Created/Modified
- `src/Fractals.Core/` - `HitMap.cs`, `Attractor.cs`, `Buddhabrot.cs`, `Exposure.cs`; changed: `Palette.cs`, `Escape.cs`
- `src/Fractals.Web.Client/Demos/` - `TwinsDemo.razor` and `Twins.cs`, `CloudDemo.razor` and `Clouds.cs`, `CloserDemo.razor` and `Closer.cs`, `BuddhaDemo.razor` and `Buddha.cs`
- `src/Fractals.Web.Client/Interop/CloudView.cs`, `Controls/CloudFrame.razor`
- `src/Fractals.Web/wwwroot/js/` - `cloud.js`; changed: `plane.js`
- `src/Fractals.Web/Components/Pages/CloudsOfPoints.razor`, `Content/Chapters.cs`, `Content/Glossary.cs` (two words)
- `tests/` - `AttractorTests.cs`, `BuddhabrotTests.cs`, `ExposureTests.cs`, `ChapterNineTests.cs`; changed: `ShellTests.cs`

## Decisions Made
- A cloud ends after 100 million jumps, the Buddhabrot after 40 million c. More would hardly change the picture
- At most 900,000 pixels, 12 ms of counting at a time, and colouring takes at most a fifth of the time
- "Look closer" enlarges 5 times, not 6 as planned: twice makes 25 times, and about one of 750 jumps still lands in the picture
- The text only says that the dimension of the ribbon lies "between 1 and 2". The plan's "about 1.3" is true only if places count more, the more often they are hit. Counted with boxes, as chapter 4 does it, it is about 1.7

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] The answer to question 2 was wrong**
- **Found during:** Verification (looking at the pictures)
- **Issue:** It said that a picture does not get brighter with more jumps. Measured, it becomes almost twice as bright between 1 and 100 million. A unit test supported the claim, with a tolerance too wide to ever fail
- **Fix:** The question now asks why dust becomes smooth veils. The test checks the numbers behind that answer

**2. [Rule 1 - Bug] Dots on a picture were joined by a dark line**
- **Found during:** Task 2
- **Issue:** `plane.js` drew the dark edge of a path even if the path has only dots
- **Fix:** The edge is only drawn with a line

**3. [Rule 1 - Bug] The page stopped for up to 86 ms on a slow device**
- **Found during:** Task 1 (measured with a processor slowed down 4 times)
- **Issue:** Colouring three hit maps at once took too long
- **Fix:** Faster sorting into classes, and the browser gets a turn before each colouring. No task above 50 ms since

**4. [Rule 1 - Bug] Pictures out of sight were black, and on a phone the last slider was too far from the picture**
- **Fix:** Every cloud shows its first portion at once; the four sliders stand two by two

---

**Total deviations:** 4 auto-fixed (4 bugs), 0 deferred
**Impact on plan:** None.

## Verification

| Check | Result |
|-------|--------|
| `dotnet build -c Release --no-incremental` | 0 warnings, 0 errors |
| `dotnet test` | 901 passed (224 library, 677 web), 0 failed |
| Probe on the published build | Passed for nine chapters and the check page in both languages, the check page also with the real graphics card |
| Everything the text asks for, done by a script in both languages and on a simulated phone | 174 checks passed. Clouds and Buddhabrot are compared with the script's own calculation |
| The complete scripts of chapters 1 to 8 again | Passed |
| Speed in Chrome on this Mac | About 17 million jumps per second. Dragging a slider changes the picture within 30 to 90 ms. The Buddhabrot is finished after about 30 seconds |
| Keys, finger, less movement, a phone turned to the side, leaving in the middle, coming back 40 times | Works, no errors |
| Without a graphics card | Everything works |
| Screenshots, 1280 and 375 px, light and dark | Looked at |
| Length without folds | 1,243 words in English, 1,139 in German |

Planted faults: 22 for the unit tests and 22 for the browser script. In the first run six were not reported properly. Three showed real gaps (the last stop of a path, red and blue swapped, dots joined by a line), one only made the script crash, and two were changes that nobody could see and that contradict nothing in the text. After new checks, and with those two replaced by stronger ones, all were found. The script is not part of the repository.

Sources for the history: Melinda Green's page at superliminal.com and MathWorld for the Buddhabrot (1993, name by Lori Gardi); Paul Bourke and Scientific American, July 1987, for Peter de Jong; Paul Bourke for Clifford Pickover.

## Next Phase Readiness
- Ready for 04-03, "Fractals in 3D": "In short" leads there with a body that you can fly around
- Only tested in Chrome on this Mac. Safari, Firefox and a real phone follow in 06-01

---
*Phase: 04-more-fractals*
*Completed: 2026-12-27*
