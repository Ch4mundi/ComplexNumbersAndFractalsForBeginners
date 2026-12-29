# Phase 6 Plan 02: Start Page, Preview and a Reading of All Chapters Summary

**A new visitor sees on the first screen of a phone what this is and where it begins, in German, too. A shared link shows a picture and a sentence. All eleven chapters, the glossary and the sentences of the experiments were read in a row in both languages, and what was wrong or said in two ways is corrected.**

## Accomplishments
- The German start page has a shorter heading and shorter sentences. Both links end at 547 of 553 px on a small phone, exactly like in English. Before, the second one ended at 643
- Four pictures for shared links, 1200 x 630 px and at most 148 KB: per language the heading with the plant, and for the generator a spiral with "Make your own fractals"
- An icon for the home screen of a phone, 180 x 180 px
- One script makes all five from the running site, without packages: `tools/pictures/make.mjs`
- The reading: numbers were calculated again, every reference to another chapter was followed, and both languages were compared
- On 2026-12-29, the user was asked whether this is approved or something should be different, and answered "continue"

## Files Created/Modified
- `tools/pictures/make.mjs`, `src/Fractals.Web/wwwroot/preview-{en,de}.jpg`, `preview-generator-{en,de}.jpg`, `icon-180.png` (new)
- `src/Fractals.Web/Components/` - `PageHead.razor`, `App.razor`, and ten pages
- `src/Fractals.Web/Content/Glossary.cs`
- `src/Fractals.Web.Client/` - `Demos/Buddha.cs`, `BuddhaDemo.razor`, `PiDemo.razor`, `Generator/RuleLine.razor`, `Generator/Workbench.razor`
- `tests/Fractals.Web.Tests/` - `ShellTests.cs`, and the sentences in `ChapterSixTests.cs` and `ChapterNineTests.cs`

## Every Changed Sentence

### Was wrong
| Where | Before | Now | Why |
|-------|--------|-----|-----|
| Start page, en | Each chapter starts with something from everyday life … The formulas come last, folded up. | Almost every chapter … The formulas nearly always come last, folded up. | Chapter 11 starts with the generator, and chapters 3 and 5 show a formula in the open text |
| Start page, de | Jedes Kapitel beginnt mit etwas aus dem Alltag … Die Formeln kommen zum Schluss und sind eingeklappt. | Fast jedes Kapitel … Die Formeln kommen fast immer zum Schluss und sind eingeklappt. | The same |
| Glossary, Buddhabrot, en | A picture of all fleeing paths that belong to the Mandelbrot set. | A picture of the paths from 0 that flee when you square and add c again and again. | A c belongs to the Mandelbrot set exactly when its path does not flee |
| Glossary, Buddhabrot, de | Ein Bild aller fliehenden Wege, die zur Mandelbrot-Menge gehören. | Ein Bild der Wege ab der 0, die fliehen, wenn man immer wieder quadriert und c addiert. | The same |
| Chapter 9, In short, en | … where the fleeing paths of the Mandelbrot set come by most often. | … where the fleeing paths from 0 come by most often. | The same |
| Chapter 9, In short, de | … wo die fliehenden Wege der Mandelbrot-Menge am häufigsten vorbeikommen. | … wo die fliehenden Wege ab der 0 am häufigsten vorbeikommen. | The same |
| Generator, for screen readers | Your picture. The settings beside it say what it shows. / Dein Bild. Die Einstellungen daneben sagen, was es zeigt. | Your picture. The settings say what it shows. / Dein Bild. Die Einstellungen sagen, was es zeigt. | On a phone, they are below it |

### One thing had two names
| Where | Before | Now |
|-------|--------|-----|
| Chapter 7, de, text and experiment | Zahlenstrahl | Zahlengerade, as everywhere else |
| Chapter 9, de, two places in the text and two in the experiment | Weg ab 0 | Weg ab der 0 |
| Chapter 9, de | im Herz | im Herzen |
| Generator, en, three places | mirrored at the number line | reflected in the number line, as in chapter 9 |
| Chapters 3 and 6, en | 1,000 | 1000. The site writes a separator only from five digits on |
| Chapters 9 and 10, en, five places | farther | further |

### English that nobody would write
| Where | Before | Now |
|-------|--------|-----|
| Chapter 2 | The direction is counted in degrees | The direction is measured in degrees |
| Chapter 5 | Can you calculate along? | Can you do the calculation yourself? |
| Chapter 5 | Here are three more numbers c for calculating along: | Here are three more numbers c to work through: |
| Chapters 5 and 9, glossary | nobody can say for long where the path will be, and similar | nobody can predict for long … |
| Chapter 9 | You cannot foresee for long where the point will land, but you can foresee how often it comes by | You cannot predict for long …, but you can predict … |
| Chapter 9, In short | in a way that nobody can foresee for long | in a way that nobody can predict for long |
| Chapter 6 | the second one why 0 of all numbers decides | the second one why it is 0, of all numbers, that decides |
| Chapter 7 | Let e be what c has more than 0.25, and w what z has more than 0.5. | Let e be how much larger c is than 0.25, and w how much larger z is than 0.5. |
| Chapter 7, In short | Every bulb has a number: so many stops do its loops have. | Every bulb has a number: that is how many stops its loops have. |
| Chapter 7, experiment, for screen readers | Somebody … follows it with the eyes | Somebody … follows it with their eyes |
| Chapter 8 | the error of the guess x, that is, what it has more than the right length | …, that is, how much longer it is than the right length |
| Chapter 8 | as squaring does it at 0 | as squaring does at 0 |
| Chapter 10 | At last, the card checks | Finally, the card checks |
| Chapter 11 | If your friends should see it at once, send the file. | If you want your friends to see it at once, send the file. |
| Generator, for screen readers | Rings for the numbers of this picture, if it has some. | Rings for the numbers of this picture, if it has any. |

### Shorter, for the first screen of a phone
| Where | Before | Now |
|-------|--------|-----|
| Start page, de, heading | Einen Pfeil drehen, verkleinern und wieder von vorn | Drehen, verkleinern und wieder von vorn |
| Start page, de | Eine komplexe Zahl ist ein Pfeil, mit dem man rechnen kann. Wenn du mit ihr multiplizierst, drehen sich andere Pfeile und werden länger oder kürzer. Wiederholst du solche Schritte oft genug, entstehen Formen, die immer neue Einzelheiten zeigen, so nah du auch herangehst. Hier lernst du, wie das geht: von der Zahlengeraden bis zu deinen eigenen Fraktalen. | Eine komplexe Zahl ist ein Pfeil, mit dem du rechnen kannst. Multiplizierst du mit ihr, drehen sich andere Pfeile und werden länger oder kürzer. Wiederholst du das oft genug, entstehen Formen, die immer neue Einzelheiten zeigen. Hier lernst du, wie das geht, bis zu deinen eigenen Fraktalen. |

## Decisions Made
- JPEG for the previews: as PNG, the spiral would be far above 150 KB
- The preview of the generator is always the same spiral. What a visitor has made is in the part of the link behind the #, and that never reaches the server
- The address of the picture has no version in its name, so a preview that was saved before an update still finds it

## Deviations from Plan
None. Only wording that was wrong, unclear or not idiomatic was touched, nothing for taste alone.

## Verification
- 1,644 unit tests (602 for the library, 1,042 for the web), 64 of them new: the tags on every page for visitors, their address on the server that was asked, no tags on the self-check and the error pages, the size of the pictures, the icon
- The probe: 24 pages, 12 per language, without a fault
- The start page at 375, 768 and 1280 px, light and dark, both languages: both links on the first screen, and nothing wider than the window
- All pages at 188, 240 and 320 px with their folds open: nothing sticks out
- Keyboard only: from the start page to chapter 1, to the glossary, from there to a word in its chapter, and to the generator

## Open Points
- On a phone that is only 320 px wide, the links are still below the first screen in both languages (they end at 659 of 553 px)
- Whether a messenger really shows the picture can only be seen once the site is online. That belongs to 06-03

## Next Phase Readiness
06-03, release and deployment. Nothing blocks it.
