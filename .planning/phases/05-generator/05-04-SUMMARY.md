# Phase 5 Plan 04: Own Formulas Summary

**The visitor types a formula, and the picture follows about 50 milliseconds later. A formula that cannot be read gets a sentence that says what to do and where, and the last picture stays. All six kinds can be chosen now. Only saving, sharing and publishing are missing.**

## Accomplishments
- A reader in C# that turns the text into a tree, or says what is wrong and at which sign. `2z`, `z(z+1)` and `cz` are products, `z2` is a question back
- The tree calculates in C# and writes the text for the graphics card itself, out of fixed parts. Nothing that somebody has typed gets into the page or onto the card
- Rings for c, the start, and the letters a and b if the formula has them. The small picture with "Swap", steps, keys for a phone, own colours, full screen and undo as for the other kinds
- "Surprise me" puts formulas together. Five ready-made pictures, drawn by the tool
- Without a graphics card, C# draws a still picture in up to about 2 seconds
- The user looked at the page and approved on 2026-12-29

## New parts for the next plans

| Part | Use |
|------|-----|
| `Formula.Read` | A formula or a `Mistake` with its place. `Formula.Next` and `Flee` calculate, `CardText` writes for the card |
| `Held` | Holds every number between −10¹⁸ and 10¹⁸, in C# and on the card in the same way |
| `FormulaLine` | A formula as HTML, made from the tree only. Chapter 11 can write its table with it |
| `Mistakes.Possible` | The sentence that says what a formula may contain |
| `OwnRule` | The program of a formula for the graphics card. The last 16 are kept |
| `FractalNote.Refused` | The card did not accept a formula. The note stays until there is another one |
| `WorkbenchPage.TypeInto` | Puts a sign where the cursor is |

## Files Created/Modified
- `src/Fractals.Core/Formulas/` (new) - `Term.cs`, `Mistake.cs`, `Held.cs`, `FormulaReader.cs`, `Formula.cs`, `CardText.cs`
- `src/Fractals.Core/Recipes/` - `Motif.cs`, `Recipe.cs`, `RecipeLink.cs`, `ReadyMade.cs`, `Surprise.cs`
- `src/Fractals.Web.Client/Generator/` - `OwnSettings.razor`, `FormulaLine.cs`, `Mistakes.cs` (new); `Drawing.cs`, `FamilySettings.razor`, `Names.cs`, `RuleLine.razor`, `StepScale.cs`, `Workbench.razor`
- `src/Fractals.Web.Client/` - `Interop/OwnRule.cs` (new), `Interop/FractalView.cs`, `Interop/WorkbenchPage.cs`, `Controls/FractalCanvas.razor`, `Demos/CardCheck.cs`
- `src/Fractals.Web/wwwroot/` - `js/fractal.js`, `js/workbench.js`, `images/generator/own-*.webp`
- `tools/generator/pictures.cs`
- `tests/` - `FormulaTests.cs`, `SomeFormulas.cs`, `OwnFormulaTests.cs` (new); `RecipeLinkTests.cs`, `RecipeTests.cs`, `SomeRecipes.cs`, `SurpriseTests.cs`, `GeneratorTests.cs`

## Decisions Made
- A plus at the beginning is not accepted. In `c* + b` something is missing, and it was read as a sign
- A link with an impossible number keeps its formula, if that can be read. Otherwise the picture is z² + c
- `Mistakes.cs` instead of `Sentences.cs` as in the plan
- Two ready-made pictures have a c of their own, so that their small picture is worth a look

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] The note "the graphics card did not accept this formula" faded after a few seconds**
- **Fix:** It stays until there is another formula. The small picture does not show it, because it would lie on "Swap"

**2. [Rule 1 - Bug] A long formula pushed its own explanation out of the column**
- **Fix:** The formula is one line that can be scrolled

---

**Total deviations:** 2 auto-fixed (bugs), 0 deferred
**Impact on plan:** None.

## Verification

| Check | Result |
|-------|--------|
| `dotnet build -c Release` | 0 warnings, 0 errors |
| `dotnet test` | 1,494 passed (593 library, 901 web), 0 failed |
| `/check` in both languages, on the graphics card and with software in its place | 22 pictures agree with C# |
| Browser script of own formulas in both languages: computer, phone, without a graphics card | Passed |
| Browser scripts of the rest of the workbench | Passed. The zoom of the Buddhabrot failed first, on battery with half the usual rate of pictures, in the version of 05-03 as well. On power it passed |
| The complete scripts of chapters 1 to 10 | Passed |
| Typing for a minute | 813 formulas, no error, memory stays at about 6 MB |
| Planted faults | 36 of 36 found. Five were missed or found only by accident in the first run, and the checks for them were made stronger |

The scripts are not part of the repository.

## Open Points
- Some formulas begin with a black picture, for example `a*z^b + c`, until a ring is dragged. Chapter 11 can say so (05-05)
- A finger on a ring in chapters 2 and 4, on a real phone (06-01), see 05-02-SUMMARY.md
- Only tested in Chrome, and on a phone that was imitated (06-01)

## Next Phase Readiness
- Ready for 05-05: save as PNG, share, chapter 11, publishing
- What a link or a PNG cuts off on a square phone picture has to be shown when saving (05-05)

---
*Phase: 05-generator*
*Completed: 2026-12-29*
