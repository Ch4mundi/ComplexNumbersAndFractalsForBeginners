# Phase 5 Design: The Fractal Generator

Shared by all plans of this phase. A plan may correct it, and then says so here.

![On a computer](sketch-computer.webp)

![On a phone](sketch-phone.webp)

## The idea

**A picture is a recipe.** Kind, numbers, view and colours, nothing else. The same recipe is drawn on the screen, written into a link, taken back by "undo", listed among the ready-made pictures and saved as a large PNG. So there is one type for it in C#, and everything else reads or changes it.

**The visitor knows every part already.** Each kind is one chapter, with the same names, rings and colours. The line below the picture always says the rule that is being repeated, for example z → z² + c. It is the only decoration.

## The page

1. Title and two sentences
2. The workbench, on the full width of the window, because the picture matters most
3. Three pictures to rebuild, in place of the three questions of the other chapters. The answer is folded away
4. Writing your own formula: what is allowed, in a small table
5. What is in a link
6. In short: the end of the course

**On a computer** the picture is on the left and one column of settings on the right, in three tabs: Shape, Colours, Save. From the row of kinds to the buttons below the picture, everything fits into a window of 1280 × 860.

**On a phone** the picture stays at the top while the settings scroll below it, so that every change can be seen. It takes 46 % of the height at most.

**It begins** with the valley of the seahorses, not with the whole Mandelbrot set, which everybody has seen in chapter 7.

## Kinds and settings

| Kind (chapter) | In the tab "Shape" | Rings in the picture | Zoom |
|---|---|---|---|
| Mandelbrot family (5 to 7) | Rule: z² to z⁸, Burning Ship, Tricorn. Steps, by default automatic. The small picture | c | 10 trillion for z² + c, otherwise about 25,000 |
| Newton (8) | 2 to 5 solutions, length of the steps 0.5 to 1.9, spread evenly | every solution | about 6,000 |
| Copies (4) | Dragon curve, snowflake, triangle, fern, tree. Steps, down to the pixel | the tip, the corners, the ends of the branches. The fern has two sliders | 1 billion, the tree 100 |
| Clouds (9) | Clifford, de Jong with four sliders; Buddhabrot. Veils or glow | none | 25, Buddhabrot 8 |
| 3D (10) | Mandelbulb with its power, or Julia body with the map for c. Steps, knife, from above | none | 200 |
| Own formula (new) | The formula, keys for a phone, the small picture. A slider or ring for a and b | c, the start, a, b | about 25,000 |

**The small picture** is the connection that chapter 7 has made: beside a map, it shows the Julia picture of the ring. Beside a Julia picture, it shows the map with a ring for c. "Swap" exchanges the two. It replaces a switch "Mandelbrot or Julia" that nobody would understand without having read the chapter. A page may have two drawings on the graphics card: these are the two.

**New compared with the chapters:** Newton with four and five solutions and with another length of the steps; zooming into copies and clouds; powers other than 2 beside their Julia pictures; own formulas; own colours.

**Colours**, for all kinds: the five palettes or 2 to 6 own colours; how often they repeat; shift; bands. What they mean depends on the kind:

- Newton: one colour of the palette for each solution, darker with every step. "Classic" stays yellow, blue and pink, as the rings are
- Copies: the place on the way from the beginning to the end. So the copies in the copies can be seen
- Clouds: from black to bright in the colour of the palette, as in chapter 9
- What stays inside remains black everywhere, because the chapters say so

**For all kinds:** "Surprise me", undo and redo (50 changes; a movement counts once), zoom, back to the start, full screen.

**"Surprise me"** draws the numbers by lot within the chosen kind. Before it shows a picture, C# looks at 30 × 18 points of it: at most 60 % black, at least 12 different numbers of steps, no sand and no stripes, no Newton picture with nearly one colour only, no cloud that ends in a loop, no body that is dark or tiny. Otherwise it draws again. For own formulas it comes with 05-04, because only the formula reader can look at such a picture.

## Ready-made pictures

Five for each kind, below the picture. All 30 have been calculated with our own C# code for this design, so they are possible. Their recipes go into 05-01, and a test makes sure that each can be written and read.

| Kind | Pictures |
|---|---|
| Mandelbrot family | Seahorse valley, the whole set, Burning Ship, dragon dust (Julia, c = −0.8 + 0.156i), power four |
| Newton | Three solutions, five, four, steps too long (1.7), moved |
| Copies | Dragon curve, snowflake, fern, triangle, tree |
| Clouds | Clifford (−1.4, 1.6, 1, 0.7), de Jong (−2, −2, −1.2, 2), de Jong (1.4, −2.3, 2.4, −2.1), Clifford (1.7, 1.7, 0.6, 1.2), Buddhabrot |
| 3D | Mandelbulb, power three, cut open, Julia body, basilica with a cut |
| Own formula | `c*sin(z)`, `c*cos(z)`, `z^3 + c*sin(z)`, `sin(z^2) + c`, `z^2 + c/z^2` |

## Own formulas

- **Allowed:** `z`, `c`, `a`, `b`, `i`, `pi`, `e`; numbers with a point or a comma; `+ - * / ^`; brackets; `sin cos tan sinh cosh exp log sqrt conj abs re im`. `2z` means `2*z`. No function has two parts, so a comma is always a decimal comma
- **The picture follows while you type.** A formula is drawn about 20 ms after it is complete (measured). While it is wrong, the last picture stays, and after a short pause a line says what is missing, and marks the place: "After the * a number, a letter or a bracket is missing."
- **The path starts at c, not at 0.** For z² + c, this is the same picture: 0 leads to c in the first step anyway. But `z^3 + c*sin(z)`, the example of our own brief, would be completely black from 0, because there 0 leads to 0 again. The start can be moved with a ring
- **A path has fled** when it is further away than 1000 or is no number any more. Decimals between two steps come from the last two distances, because nobody knows the power of an own formula
- **Safety:** a link can bring a formula from a stranger. C# reads it into a tree and writes the text for the graphics card itself. Nothing that somebody has typed gets there or into the page as it is. At most 100 characters, 40 operations and 12 brackets in each other

## Links

```
/Fractals/en/generator#1&kind=mandelbrot&x=-0.743643887&y=0.131825904&w=0.0053&colours=classic,0.24,0.35
```

- **Behind the #**, which browsers never send to a server. So nobody but the receiver sees the recipe, and there is nothing to store. The price: a messenger can only show a general preview, not this picture
- 1 is the version. Later ones must still read version 1
- Only what differs from the usual value is written. Places have as many digits as the zoom needs
- The shape belongs to it: whoever opens the link on a screen with another shape sees at least everything that the sender has seen
- Unknown or impossible values are replaced by the usual ones, and a line says so. A link never leads to an error
- Brackets and * are written as %28, %29 and %2A, because messengers cut links at brackets or read * as bold
- The address changes with the picture (at most twice per second), so that reloading keeps it. It replaces the old address: the back button leaves the page, and undo is a button of its own
- The link to the other language has to take the part behind the # along

## Saving

- PNG in the shape of the picture on the screen: 5:3, 16:9, square or 9:16. Choosing a shape changes the picture at once, so there is no surprise afterwards
- The long side has 1920, 3840 or 4096 pixels. 4096 × 4096 was the most that iPhones allowed for a long time. Newer ones allow more (WebKit bug 271002, 2024), but the older ones should be able to save as well
- The graphics card draws in tiles, C# in portions, both with progress and "stop". Rings are never in the picture. For a body, the background can be transparent
- **Deep inside, not every size is possible.** Where the seven digits of the graphics card end, more pixels would only repeat each other. Then the larger sizes are switched off, and a line says why. This does not concern z² + c
- **Large clouds need patience:** for the same smoothness, ten times as many pixels need ten times as many jumps, at 4096 pixels about a minute on this Mac (calculated from the 17 million jumps per second of chapter 9). "Take it as it is" ends the waiting
- On phones, the share menu of the system, where there is one

## Without a graphics card

Copies and clouds work completely, because C# draws them. The generator then begins with the dragon curve. The other kinds show their still pictures and say why, as in the chapters. Links to them still open.

## What was measured for this design

| Question | Answer |
|---|---|
| How long until the graphics card has understood a formula? | 9 to 10 ms, first pixels after 19 to 24 ms, also for a very long one. The first formula of all 90 ms. Software instead of a card: 50 to 135 ms |
| How long does it draw 4096 × 2458 pixels? | 19 to 55 ms, a very long formula 0.4 s |
| How far can one zoom into copies? | C# leaves out what is not in the picture. Snowflake and triangle need 0.3 million pieces even at one billion times. Dragon and fern need 28 to over 50 million, so they are drawn in portions while the old picture is enlarged |
| Does the Buddhabrot work in a wide picture? | Only with a wider area for the lots: at present the edge of the drawn square can be seen |

## Plans

Five instead of four: the workbench is too much for one plan.

- **05-01 Recipe and link:** the recipe for all six kinds, writing and reading links, 30 ready-made pictures, undo, "surprise me". Only C#, everything tested
- **05-02 Workbench:** page, layout on computer and phone, Mandelbrot family, Newton and 3D, the small picture with "Swap", colours, address
- **05-03 Copies and clouds:** both with zoom, own colours, full screen
- **05-04 Own formulas:** reading, messages, translation, rings for a and b, keys
- **05-05 Save and publish:** PNG, sharing, texts in both languages, three pictures to rebuild, publishing chapter 11. The chapters 4 to 10 get a link that opens their picture in the generator

## Left out

Not planned, and possible later: turning flat pictures, the recipe inside the PNG file, several layers of colours, videos, own patterns for copies beyond their rings, a gallery on the server (excluded by the brief).
