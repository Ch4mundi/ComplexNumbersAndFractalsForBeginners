# Roadmap: Complex Numbers and Fractals for Beginners

## Overview

First a tested C# library, the bilingual app taken over from the Fourier project, and the riskiest part, the deep zoom on the graphics card. Then the chapters: complex numbers as arrows, repetition that leads to the Mandelbrot set, and the other kinds of fractals. Each of these chapters builds one drawing technique that the generator needs. The generator then puts them together, adds own formulas, saving and sharing. The last phase polishes, ships and adds the menu entry.

## Phases

- [x] **Phase 1: Foundation** - C# library, bilingual shell under `/Fractals`, the plane with arrows to drag, the fractal view with deep zoom, publish script
- [x] **Phase 2: Complex Numbers** - Three chapters: numbers that turn, the plane, turning and stretching
- [x] **Phase 3: Repetition** - Four chapters: copies of copies, again and again, Julia sets, the Mandelbrot set
- [x] **Phase 4: More Fractals** - Three chapters: Newton fractals, clouds of points, fractals in 3D
- [x] **Phase 5: Fractal Generator** - All kinds in one place, everything changeable at runtime, own formulas, PNG and links
- [ ] **Phase 6: Polish and Ship** - Phones, accessibility, release, "Full Stack" menu entry

## The chapters

| # | Address | English | German | The visitor |
|---|---|---|---|---|
| 1 | `turning-numbers` | Numbers that turn | Zahlen, die sich drehen | finds i as the turn that, done twice, is a half turn |
| 2 | `plane` | The plane of numbers | Die Ebene der Zahlen | drags arrows and adds them |
| 3 | `multiplying` | Turning and stretching | Drehen und strecken | multiplies arrows: angles add up, lengths multiply |
| 4 | `copies` | Copies of copies | Kopien von Kopien | builds dragon curve, snowflake and fern from a few moves |
| 5 | `again` | Again and again | Immer wieder | squares a number again and again: it shrinks, flees or circles |
| 6 | `julia` | Julia sets | Julia-Mengen | colours each start by its fate, and drags c |
| 7 | `mandelbrot` | The Mandelbrot set | Die Mandelbrot-Menge | discovers it as the map of all Julia sets, and zooms in |
| 8 | `newton` | Newton fractals | Newton-Fraktale | sees three solutions fight for every point |
| 9 | `clouds` | Clouds of points | Punktwolken | watches millions of points become a picture |
| 10 | `space` | Fractals in 3D | Fraktale in 3D | flies around a Mandelbulb |
| 11 | `generator` | Fractal generator | Fraktal-Generator | makes, saves and shares own images |

## Phase Details

### Phase 1: Foundation
**Goal**: Everything risky that can be tested without the server is proven before any content is written.
**Depends on**: Nothing (first phase)
**Plans**: 5 plans (measurements: `phases/01-foundation/01-FINDINGS.md`)

Plans:
- [x] 01-01: Solution and C# library: orbits, counting steps, pairs of doubles, the reference orbit, the view, with tests
- [x] 01-02: Web shell: host, `/Fractals` base path, English and German, layout, start page
- [x] 01-03: The plane: a flat canvas with grid, arrows and points to drag by mouse, finger and keys; self-check page and probe
- [x] 01-04: The fractal view: WebGL 2, deep zoom, colours, moving and zooming, checked against C#
- [x] 01-05: Publish script and deployment guide

### Phase 2: Complex Numbers
**Goal**: A complex number is an arrow. The visitor can add and multiply arrows and predict the result.
**Depends on**: Phase 1
**Plans**: 3 plans

Plans:
- [x] 02-01: Chapter 1, Numbers that turn: the number line, times -1 as a half turn, half of a half turn, and i. Also sets the pattern for all chapters ("How to write a chapter" in its summary)
- [x] 02-02: Chapter 2, The plane of numbers: a + bi, length and direction, adding as walking one arrow after the other
- [x] 02-03: Chapter 3, Turning and stretching: multiplying, powers as spirals, numbers that come back after n turns

### Phase 3: Repetition
**Goal**: The visitor understands that simple steps, repeated, make endless detail, and what the Mandelbrot set shows.
**Depends on**: Phase 2
**Plans**: 4 plans

Plans:
- [x] 03-01: Chapter 4, Copies of copies: turning and shrinking, line by line and point by point; how many dimensions a coastline has. Builds the second drawing technique, lines and copies
- [x] 03-02: Chapter 5, Again and again: z², then z² + c, as a path in the plane that the visitor starts and drags; circles of 2, 3 and more stops
- [x] 03-03: Chapter 6, Julia sets: every start coloured by how fast it flees, c dragged live, connected or dust
- [x] 03-04: Chapter 7, The Mandelbrot set: c on the map and its Julia set side by side, the periods of the bulbs, colours, deep zoom, and π in the notch of the heart (30, 312, 3140 steps)

### Phase 4: More Fractals
**Goal**: The same ideas make completely different pictures. Every remaining drawing technique exists.
**Depends on**: Phase 3
**Plans**: 3 plans

Plans:
- [x] 04-01: Chapter 8, Newton fractals: guessing solutions step by step, z³ = 1, own solutions to drag
- [x] 04-02: Chapter 9, Clouds of points: Clifford and de Jong attractors, Buddhabrot. Builds the third technique: C# counts hits in portions, the picture grows
- [x] 04-03: Chapter 10, Fractals in 3D: why there are no numbers with three parts that work like complex ones, Mandelbulb and quaternion Julia sets. Builds the fourth technique, a shader that walks along rays, coarse while moving and fine at rest

### Phase 5: Fractal Generator
**Goal**: The visitor makes an image that nobody has seen before, saves it and shares it.
**Depends on**: Phase 4
**Plans**: 5 plans (shared design: `phases/05-generator/05-DESIGN.md`)

Plans:
- [x] 05-01: Recipe and link: one description for every picture of all six kinds (kind, numbers, view, colours), written into a link and read back; 30 ready-made pictures, undo, "surprise me". Only C#
- [x] 05-02: The workbench: page, layout on computer and phone, Mandelbrot family, Newton and 3D, the small picture with "Swap", colours, the address
- [x] 05-03: Copies and clouds: both with zoom, own colours, full screen
- [x] 05-04: Own formulas: a parser in C# that gives clear messages and translates into the language of the graphics card. It passes on only what it knows, and limits length and depth, because links can bring formulas from strangers
- [x] 05-05: Save as PNG up to 4096 pixels, share, and chapter 11: the text around the workbench in both languages, three pictures to rebuild, published. Links from chapters 4 to 10 into the generator

### Phase 6: Polish and Ship
**Goal**: v1.0 is live and reachable from the menu.
**Depends on**: Phase 5
**Plans**: 4 plans

Plans:
- [x] 06-01: Phone layout, keyboard and screen reader, reduced motion, Firefox and Safari, a computer without a graphics card. On a real phone, drag the rings of chapters 2 and 4 (open point in 02-02-SUMMARY.md)
- [ ] 06-02: Start page, glossary, preview of a shared link, all eleven chapters read in a row
- [ ] 06-03: Release package, deployment by the owner, live check in both languages. On a real phone, share a picture into the photos and copy a link: both need https (open point in 06-01-SUMMARY.md)
- [ ] 06-04: "Full Stack" menu entry and icon in the `ChamundisPage` repository. Pull first. Pushing and copying to the server are the owner's steps

## Decisions

| Date | Decision | Reason |
|------|----------|--------|
| 2026-12-25 | Same frame as the Fourier project, copied from its commit 0b71847 | It is built, tested and known. A shared package would tie two finished apps together |
| 2026-12-25 | No API and no calculation on the server | The graphics card of the visitor is far faster, and the server stays idle |
| 2026-12-25 | Generator with five kinds: Mandelbrot family, Newton, geometric, point clouds, 3D | Owner |
| 2026-12-25 | Own formulas, translated by C# | Owner |
| 2026-12-25 | Mandelbrot set up to 10^13, drawn as differences to a precise orbit from C# | Owner chose the depth. C# for every pixel was measured first: 10 to 20 seconds per picture instead of about 30 ms, and at 10^13 less exact |
| 2026-12-25 | No three.js and no other JavaScript packages | 3D fractals consist of no triangles; a shader of our own draws them |
| 2026-12-28 | A picture is a recipe; five plans instead of four for the generator; three pictures to rebuild instead of three questions | Owner approved the design with its clickable sketch |

## Progress

| Phase | Plans Complete | Status | Completed |
|-------|----------------|--------|-----------|
| 1. Foundation | 5/5 | Complete | 2026-12-25 |
| 2. Complex Numbers | 3/3 | Complete | 2026-12-26 |
| 3. Repetition | 4/4 | Complete | 2026-12-27 |
| 4. More Fractals | 3/3 | Complete | 2026-12-27 |
| 5. Fractal Generator | 5/5 | Complete | 2026-12-29 |
| 6. Polish and Ship | 1/4 | In progress | - |
