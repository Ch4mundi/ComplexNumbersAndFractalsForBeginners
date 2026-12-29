# Phase 6 Plan 01: Phones, Keyboard and Other Browsers Summary

**On a small phone, the picture stays in view while its controls are used. The page can be enlarged to 200 % without scrolling sideways, a screen reader hears one sentence instead of 85, and everything works with the keyboard, with the visitor's own colours, in Firefox and in the engine of Safari.**

## Accomplishments
- "Down to the bottom", "One point", "Mandelbulb" and "With a knife": the picture sticks to the upper edge of a small phone while its experiment is on the screen, and never covers what the Tab key reaches
- Below 19rem, which is what an enlarged page looks like, the header takes two lines, calculations break, and tables scroll in a line of their own
- One quiet place on the page is read aloud, once a sentence has not changed for 0.7 seconds, and only for the experiment that was used last. While something is loading or growing, it says nothing
- Whoever reaches a ring or a picture with the Tab key gets one line about the arrow keys. It goes after 6 seconds, or as soon as an arrow key has been used
- With high contrast, buttons have a border, and what is chosen has the colour of the system
- Chapter 8: the name of a solution in the lower half stands below its dot, where the path rarely is
- The user approved on 2026-12-29, after the site had been opened to the home network for a phone, and closed again. They did not say which phone it was, or which points of the list they had tried

## New parts for the next plans

| Part | Use |
|------|-----|
| `class="experiment pinned"` | The picture of this experiment sticks to the upper edge of a small phone |
| `voice.js`, `#voice` | Reads the sentence of an experiment (`.reading`) aloud. A new experiment needs only the class, and `aria-busy` while it works. No `role="status"` of its own |
| `keys.js`, `#keys` | The line about the arrow keys, for every `.plane-handle` and every picture in a `.fractal`. Also keeps what the Tab key reaches in view, in `.pinned` and `.bench` |
| `<math class="long">` | A formula that would only just not fit on a phone is a little smaller there. It was there already, and three formulas in chapters 9 and 10 have it now |

## Files Created/Modified
- `src/Fractals.Web/wwwroot/js/` - `voice.js`, `keys.js` (new); `plane.js`
- `src/Fractals.Web/wwwroot/app.css`
- `src/Fractals.Web/Components/` - `App.razor`, the styles of `Fold.razor`, `Layout/MainLayout.razor` and its styles, `Pages/CloudsOfPoints.razor`, `Pages/FractalsInSpace.razor`
- `src/Fractals.Web.Client/Demos/` - the sentence of 36 experiments; `DeepDemo`, `CloudDemo`, `BulbDemo`, `KnifeDemo`, `SolutionsDemo`, the styles of `RectangleDemo`
- `src/Fractals.Web.Client/` - `Interop/Plane.cs`, `Generator/Workbench.razor.css`
- `tests/Fractals.Web.Tests/ShellTests.cs`

## Decisions Made
- The maps in "The map", "With a knife" and the Buddhabrot may leave the screen, because the picture that changes is the one beside them, and both do not fit
- No own colours for high contrast, only what the system offers
- The engine of Safari was tested in a small program that uses the WebKit of macOS, so nothing had to be changed in the settings of Safari

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] The picture of the generator was too narrow on a phone with the bars of the browser**
- **Found:** 254 of 375 px, at the left edge. Also 720 of 824 px in a low window on a computer
- **Fix:** It takes the full width, and the drawing in it keeps its shape

**2. [Rule 2 - Missing] Nobody was told that rings and pictures obey the arrow keys**
- **Found:** Only the self-check page said so
- **Fix:** `keys.js`

**3. [Rule 1 - Bug] The end of a second cloud was not read aloud**
- **Found:** It ends with the same sentence as the first one, and what has been said was not said again
- **Fix:** Working on something new makes the page forget what it said

**4. [Rule 1 - Bug] In Firefox and Safari, a formula does not scroll in its own line**
- **Found:** With a fold open, chapter 8 was 204 and chapter 10 was 275 px wide on an enlarged page in Firefox. In the engine of Safari, chapters 3 and 7 were 331 and 328 px wide on a phone with 320 px. Only Chrome scrolls a formula by itself
- **Fix:** In narrow windows, the whole fold scrolls (`Fold.razor.css`)

**5. [Rule 1 - Bug] In Firefox, the Tab key can reach something that is partly hidden**
- **Found:** Firefox does not scroll if any part of a button is in view. On a phone, 57 px of two buttons of the generator were below the edge, and 4 to 8 px of others behind the picture that stays
- **Fix:** `keys.js` moves what the Tab key reaches fully into view

**6. [Rule 1 - Bug] The fix before this one also moved the page after the full screen**
- **Found:** Whoever reached "Full screen" with the Tab key, scrolled away with the wheel and then pressed Enter was moved back to the button on leaving, by 572 px in the check
- **Fix:** `keys.js` moves the page only if the last key was the Tab key

---

**Total deviations:** 6 auto-fixed (5 bugs, 1 missing), 0 deferred
**Impact on plan:** Two small scripts more than planned. The last three came to light only after the user had tried the site on the phone, and change nothing that can be seen there: every element is still in the same place at 320, 375, 390 and 1280 px.

## Verification

| Check | Result |
|-------|--------|
| `dotnet build -c Release` | 0 warnings, 0 errors |
| `dotnet test` | 1,580 passed (602 library, 978 web), 0 failed |
| Picture in view at every control, 375 x 553 px, both languages | At least 95 %. Before: 38 to 79 % |
| Width at 188, 240 and 320 px, both languages, all folds open | Nothing sticks out |
| Sentences read aloud while a key is held | 1 or 2. Before: up to 85 in 3.5 seconds |
| Every stop of the Tab key on every page | Visible, not covered, and obeys its keys |
| Planted faults | All found. The first run missed two, because the checks for them were wrong, and were corrected |

### Browsers

The scripts of all chapters and of the generator, 16 in all, and the widths and the Tab key on every page:

| Browser | Result |
|---------|--------|
| Chrome | All passed. The last run found fault 6 above |
| Firefox | All passed, apart from checks that Firefox's remote control cannot do: a mouse between two pixels, a finger that scrolls, "less movement" for style sheets, a click by command that is allowed to copy, and two comparisons of pictures that are a little too strict. A double click and copying were repeated with real clicks, and work |
| Engine of Safari | 188, 240 and 320 px wide with all folds open: nothing sticks out. All 56 pages load, and dragging, keys, zoom, clouds, saving and full screen work |

- **Firefox seemed to hang** in some long runs, for two minutes at a time. During two of these, the page itself sent a sign of life every second, and drew 58 to 60 frames a second. So only the remote control was stuck, not the site
- **Chapters 1 and 2 failed now and then in Chrome**, because the script grabbed a ring before the first frame had been painted. In 40 loads, no visitor could have seen that

## Open Points
- **Not tested by a script:** real fingers, VoiceOver and TalkBack, Safari itself. What Chrome tells screen readers was read out: every control has a role and a name
- **Only possible once the site is online:** a phone offers the share menu and copying of a link only on a page with https. So "a picture into the photos" moves to the live check in 06-03. Without https, a picture is saved as a download, and "Copy" marks the link and says why

## Next Phase Readiness
- Ready for 06-02: start page, glossary, preview of a shared link, and all eleven chapters read in a row

---
*Phase: 06-polish-and-ship*
*Completed: 2026-12-29*
