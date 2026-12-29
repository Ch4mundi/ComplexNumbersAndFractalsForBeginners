# Phase 5 Plan 05: Save, Share, and Chapter 11 Summary

**A picture leaves the page now: as a PNG with up to 4096 pixels, or as a link that brings back every number of it. Chapter 11 is published in both languages, and one experiment in each of the chapters 4 to 10 leads into the generator with the picture that the visitor has made there. The generator, and with it phase 5, is complete.**

## Accomplishments
- The tab "Save": frame, size, and for some pictures a transparent background. One button, progress with "Stop", and the page can be used meanwhile. A cloud can be taken as it is
- The graphics card draws a file in tiles, in a drawing of its own beside the page, with four looks per pixel where its digits allow it. C# draws copies and clouds in portions, and everything else if there is no card
- The picture on the page has the chosen shape in a room that keeps its size, so nothing below it moves
- Copying and sharing the link. On a phone, the share menu also takes the picture, because that is the only way into the photos
- Chapter 11: three pictures to rebuild with folded solutions, a table of everything a formula may contain, four formulas to try, and what is in a link
- Links from the chapters 4 to 10 with the picture as it is at this moment. In the menu, on the start page and in the sitemap
- The user looked at the page and approved on 2026-12-29

## New parts for the next plans

| Part | Use |
|------|-----|
| `LargePicture` | Draws a recipe as a file, with or without a card. `SizesFor` says which sizes are possible |
| `PictureFile`, `file.js` | The canvas that nobody sees, and the PNG |
| `Sharing`, `sharing.js` | Clipboard and share menu |
| `Development` | Turns numbers into colours, in rows or as a whole |
| `FromTheChapters`, `GeneratorLink` | A recipe from an experiment, and the link to it |
| `Riddle.All`, `Suggestion.All` | The pictures to rebuild and the formulas to try, for the text, the images and the tests |
| `MovableView.Shown` | View and size of a picture as it is now |

## Files Created/Modified
- `src/Fractals.Core/` - `Development.cs`, `Drawn/Averages.cs`, `Recipes/Riddle.cs`, `Recipes/Suggestion.cs` (new); `Exposure.cs`, `Palette.cs`, `Drawn/CloudPicture.cs`, `CopiesPicture.cs`, `DrawnPicture.cs`, `Recipes/Motif.cs`, `Recipe.cs`
- `src/Fractals.Web.Client/Generator/` - `LargePicture.cs`, `SaveSettings.razor`, `FromTheChapters.cs` (new); `Drawing.cs`, `Names.cs`, `Workbench.razor` and its styles
- `src/Fractals.Web.Client/` - `Interop/PictureFile.cs`, `Interop/Sharing.cs`, `Controls/GeneratorLink.razor` and its styles (new); `Interop/FractalView.cs`, `MovableView.cs`, `StillPicture.cs`, `WorkbenchPage.cs`, `Controls/FractalCanvas.razor`, the experiments of chapters 4 to 10, `Demos/CardCheck.cs`
- `src/Fractals.Web/wwwroot/js/` - `shaders.js`, `card.js`, `tiles.js`, `file.js`, `sharing.js` (new, the first two out of `fractal.js`); `fractal.js`, `turn.js`, `workbench.js`
- `src/Fractals.Web/` - `Components/Pages/Generator.razor` and its styles, `Content/Chapters.cs`, `wwwroot/images/rebuild/` (new), `wwwroot/images/generator/fern.webp`, `tree.webp`
- `tools/generator/pictures.cs`
- `tests/` - `SaveTests.cs`, `ChapterElevenTests.cs` (new); `DrawnTests.cs`, `ExposureTests.cs`, `RecipeTests.cs`, `ChapterNineTests.cs`, `ChapterTenTests.cs`, `FractalRuleTests.cs`, `ShellTests.cs`

## Decisions Made
- A link to the generator on the page of the generator scrolls up to the workbench and gives it the focus
- The cloud "Rings" in chapter 9 has a blue of its own that a link can carry. It looks slightly different from before
- Chapter 5 takes only its number c along, because nobody has seen a picture there yet

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] The generator refused some of its own links**
- **Found:** On a picture that is zoomed out, rings could be dragged further than a link allowed
- **Fix:** Rings and solutions may be up to 30 away from 0, on the page and in a link

**2. [Rule 1 - Bug] German page 1 pixel too wide on a small phone**
- **Fix:** The longest entry of the table may be divided

---

**Total deviations:** 2 auto-fixed (bugs), 0 deferred
**Impact on plan:** None.

## Verification

| Check | Result |
|-------|--------|
| `dotnet build -c Release` | 0 warnings, 0 errors |
| `dotnet test` | 1,545 passed (602 library, 943 web), 0 failed |
| `/check` in both languages, on the graphics card and with software in its place | 23 pictures agree with C#, one of them a file |
| Browser scripts of the whole generator in both languages: computer, phone, without a graphics card | Passed |
| Every link from the chapters and the text into the generator | Leads to exactly its picture |
| The complete scripts of chapters 1 to 10 | Passed, after four expectations in the scripts were brought up to date (see below) |
| Planted faults | 29 of 29 found. The first run missed six. For two of them, in the thickness of lines, there is a new test. In the other four, the check or the planted fault itself was wrong, and was corrected |

The scripts are not part of the repository. Their expectations that changed: "Save" is the last tab, chapters 4 and 5 have one more link, and the start page has eleven chapters.

## Open Points
- **Explained:** the finger that sometimes missed a ring in chapter 4 (05-02-SUMMARY.md). A page says that it is ready about 9 ms before its rings are in their places, but before the browser paints, so no visitor can see it. Only the script was fast enough to touch the wrong place. With two frames of patience, 40 of 40 fingers hit the ring. What is left for 06-01 is a real finger
- At 320 pixels, one formula in a fold of chapter 10 is 7 pixels too wide (06-01)
- On a phone, the path in chapter 8 can cross the name of a solution (06-01)
- Only tested in Chrome, and on a phone that was imitated. Saving to the photos and full screen need a real one (06-01)

## Next Phase Readiness
- Phase 5 is complete. Ready for 06-01: phone, keyboard, screen reader, Firefox and Safari

---
*Phase: 05-generator*
*Completed: 2026-12-29*
