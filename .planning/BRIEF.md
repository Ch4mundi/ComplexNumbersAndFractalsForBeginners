# Complex Numbers and Fractals for Beginners

**One-liner**: An interactive web app, in English and German, that leads from the number line to complex numbers and on to fractals, and ends with a generator in which the visitor makes their own fractal images.

## Problem

Complex numbers usually start with "the square root of -1", which sounds like a trick, and fractals are usually shown as pictures without a reason. Both become easy once a complex number is an arrow and multiplying means turning and stretching. This app shows one idea at a time, lets the visitor try it at once, and then uses it: every fractal in the generator is made of steps the visitor has already done by hand.

## Success Criteria

- [ ] Someone without university maths can explain, after the core chapters, why i is a quarter turn, what multiplying two arrows does, and what the black area of the Mandelbrot set means
- [ ] Every chapter follows the same order: everyday picture, interactive demo, then the formula in an expandable section
- [ ] The generator offers five kinds of fractals: Mandelbrot family, Newton, geometric, point clouds, 3D. Every setting changes the picture while it runs
- [ ] The visitor can type a formula such as `z^3 + c*sin(z)`; a wrong one gets a message that says where the mistake is
- [ ] The Mandelbrot set can be zoomed about 10 trillion times, and the picture stays right (checked against exact arithmetic)
- [ ] An image can be saved as PNG and shared as a link that shows the same picture again
- [ ] Every page exists in English and German; a missing translation fails the build
- [ ] Live at https://www.ch4mundi.net/Fractals and linked in the "Full Stack" menu

## Constraints

- C# on ASP.NET Core 10, .NET 10 only. Build with SDK 10.0.4xx (`~/.dotnet`), not the older 10.0.101 on the `PATH`
- The host serves pages and files. There is no API and no database: everything is calculated in the visitor's browser, by C# (Blazor WebAssembly) and by the graphics card (WebGL 2)
- **Who calculates what:** C# all mathematics and everything that is tested. The graphics card only the same short step for every pixel. JavaScript only draws and passes values on
- Same frame as the sibling project `../FourierForBeginners` (version 1.0.0, commit 0b71847): its parts are copied and adapted, not shared
- Self-contained win-x64 package, IIS in-process sub-application under `/Fractals`, copied to the server by hand
- No CDN, no tracking, no JavaScript packages

## Out of Scope

- Accounts, gallery on the server, calculating images on the server
- Zoom beyond about 10 trillion times. All other fractals and own formulas end at about 25,000 times, where the numbers of the graphics card end
- Video export, print-size posters, music from fractals
- Proofs, complex analysis (derivatives, integrals, residues)
- Languages other than English and German
