# Phase 2 Plan 01: Chapter 1, Numbers that turn Summary

**Chapter 1 in English and German: the visitor sees that times −1 is a half turn, looks for the step that makes it when done twice, finds the quarter turn, and only then learns its name, i. The number line, movement, and tests for every chapter are ready for the next ones**

## Accomplishments
- `/en/turning-numbers` and `/de/turning-numbers` with three experiments, three questions with closed answers, and a closed formula section
- The text says openly that seeing times −1 as a turn is a choice, and why it is a good one: a turn can be halved, a mirror image cannot
- Nothing in or before experiment 2 shows or names i. A test guards the text; the number line shows no "i"
- The glossary has its first four words, and the start page its button "Start with chapter 1"
- The user read the chapter and tried the experiments on 2026-12-25, and approved it as the pattern for the other ten

## How to write a chapter

1. **Page:** `src/Fractals.Web/Components/Pages/<Name>.razor`. Copy the frame of `TurningNumbers.razor`: route, `PageHead`, `h1`, "Check yourself" with three questions, "The formula" in a `Fold`, "In short", `ChapterPager`
2. **Experiment:** `src/Fractals.Web.Client/Demos/<Name>Demo.razor`. `StepTwiceDemo.razor` for a ring to drag, `MultiplyDemo.razor` for buttons and movement. What follows from what goes into a class without razor, like `StepTwice.cs`, and is tested there
3. **Publish:** `IsPublished: true` in `Chapters.cs`, and an entry in `Glossary.cs` for every `<dfn id="...">`. The general tests then include the chapter by themselves

**Text:** the rules are in `<context>` of 02-01-PLAN.md. About 1,000 words without the folds is what the user has approved.

| Part | Use |
|------|-----|
| `new PlaneOptions(lang, area, description, Grid.Line)` | Only a number line, without grid and without "i". `plane.ShowGrid(Grid.Plane)` changes it later |
| `plane.DrawGoal(name, place, label, isReached)` | A ring as a goal, filled when it is reached |
| `Motion.CreateAsync`, `motion.Run(seconds, share => ...)` | A movement, from 0 to exactly 1. Change the numbers first and let the movement only draw the way there. Call `Finish()` before the next step, `Stop()` when a ring is dragged |
| `.presets`, `.choice` | Buttons side by side (`class="quiet"` for "Start again"), radio buttons |
| `<dl class="stations">` | Names and numbers of several arrows in their colours. Names beside the arrows would lie on top of each other when the arrows do |
| `<ChapterLink Lang="Lang" Slug="plane" />` | "chapter 2" in a sentence, a link as soon as that chapter is published |

- In MathML, a minus sign belongs into an `<mrow>` with its number. Otherwise there is a gap: "= − 1"
- Compare degrees and tenths as whole numbers, not as doubles: then there is no question whether a goal has been reached

## Files Created/Modified
- `src/Fractals.Web.Client/Interop/Motion.cs`, `wwwroot/js/motion.js` - New
- `src/Fractals.Web.Client/Interop/Plane.cs`, `wwwroot/js/plane.js` - Number line, goal
- `src/Fractals.Web.Client/Demos/` - `MultiplyDemo`, `StepTwiceDemo`, `TimesIDemo`, `StepTwice.cs`
- `src/Fractals.Web/Components/` - `Pages/TurningNumbers.razor`, `ChapterLink.razor`; `ChapterPager` shows nothing if there is no other chapter yet
- `src/Fractals.Web/Content/Chapters.cs`, `Glossary.cs`, `wwwroot/app.css`, `Pages/Home.razor` (one word)
- `tests/Fractals.Web.Tests/ChapterOneTests.cs` - New. `ShellTests.cs` - tests for every published chapter: order of its parts, closed folds, glossary, words that make a reader feel small

## Decisions Made
- In experiment 2, the factor goes from −1.2 to 1.2. That is enough for all cases, and the circle becomes large enough for a phone
- The word "imaginary" goes back to Descartes (1637), and negative numbers were called absurd: both confirmed by sources. Gauss's better name for i was left out, because the translations contradict each other

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] The text contradicted itself**
- **Found during:** Task 3 (reading as a beginner)
- **Issue:** "On the number line, every number has its place", and later a number that is not on it
- **Fix:** "every number you have calculated with so far"

**2. [Rule 1 - Bug] The goal ring crossed out the −1 below it**
- **Found during:** Task 2 (screenshots)
- **Fix:** The numbers of the number line stand lower

### Different from the plan
- About 1,000 words per language (1,014 and 970) instead of 700 to 900
- Question 2 asks for −i times −i. "Why can no number on the line do it" was answered in the text already

---

**Total deviations:** 2 auto-fixed (2 bugs), 0 deferred
**Impact on plan:** None.

## Verification

| Check | Result |
|-------|--------|
| `dotnet build -c Release --no-incremental` | 0 warnings, 0 errors |
| `dotnet test` | 365 passed (135 library, 230 web), 0 failed |
| Probe on the published build | Passed for chapter and check page in both languages |
| Everything the text asks for, done by a script in both languages | Found what the text says. On the line, none of the 25 places reaches the goal; on the circle, 90° and 270° do |
| Ten quick clicks on "times −1" | End where ten steps end |
| Longest task on the page | None above 50 ms |
| Keys only, finger on a simulated phone, less movement, hidden page, leaving in the middle of a movement eight times | Works, no errors |
| While WebAssembly loads, and without JavaScript | The text can be read, a sentence stands in for each experiment |
| Screenshots, 1280 and 375 px, light and dark | Looked at |

Planted faults: 18 of 18 found, 12 by the unit tests and 6 by the browser script. The script first missed that the last frame of a movement was gone; it now looks at the exact place. The script is not part of the repository, so later changes to movement and drawing need a new look in the browser.

## Next Phase Readiness
- Ready for 02-02, "The plane of numbers". Question 3 and "In short" already lead there: what lies between 1 and i?
- Only tested in Chrome on this Mac. Safari, Firefox and a real phone follow in 06-01

---
*Phase: 02-complex-numbers*
*Completed: 2026-12-25*
