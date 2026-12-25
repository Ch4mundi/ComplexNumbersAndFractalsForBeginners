# Findings: how fast and how exact can fractals be drawn in the browser?

Measured on 2026-12-25 in throwaway projects: Apple M5, headless Chrome, SDK 10.0.405, Blazor WebAssembly published without AOT compilation, picture of 1000 x 600 pixels. "Slowed down" means Chrome's processor throttling by 4. No phone and no Windows computer has been measured yet.

## C# in the browser

| Work | Speed | Slowed down |
|---|---|---|
| Mandelbrot step with doubles | 90 million per second | 27 million |
| Points of a Clifford attractor (4 sines and cosines each) | 21 million per second | 6.3 million |
| Buddhabrot, first simple version | 1.6 million hits per second | 0.5 million |
| Orbit of one point, 6000 steps, `BigInteger` with 128 binary digits | 19 ms (first time 70) | 58 ms (155) |
| The same orbit with pairs of doubles | 1.7 ms (first time 2.7) | 6 ms (9) |

- **C# is too slow to draw deep pictures pixel by pixel:** 10 seconds at a zoom of 10^6, 19 at 10^13
- It is fast enough for orbits, for point clouds that build up gradually, and for lines
- Pairs of doubles are never more than 2.2e-16 away from the exact orbit. Use them, and `BigInteger` only in tests

## Mandelbrot set on the graphics card

Around -0.743643887037158704752191506114774 + 0.131825904205311970493132056385139i. "Right" is the share of 960 sample points with exactly the same number of steps as arithmetic with 200 binary digits. In brackets: at most 2 steps away.

| Zoom | Average steps | Card alone | Differences, orbit with doubles | Differences, precise orbit | Time |
|---|---|---|---|---|---|
| 10^3 | 72 | 91 % | 98.2 % | 98.2 % (98.5) | 8 ms |
| 3 x 10^4 | 142 | 71 % | 95.1 % | | 6 ms |
| 10^6 | 1452 | 63 % | 94.9 % | 94.9 % (96.4) | 14 to 36 ms |
| 10^9 | 1114 | 0 % | 90.5 % | 90.9 % (93.3) | 16 ms |
| 10^11 | 2318 | 0 % | 74.1 % | 80.8 % (86.4) | 25 ms |
| 10^13 | 2787 | 0 % | 45.7 % | 82.1 % (87.7) | 28 ms |

- **Card alone:** the card calculates with 7 digits. Two neighbouring pixels get the same number as soon as the step between them is smaller than 2^-23 (1.2e-7), at this size from about 25,000 times on. At exactly 2^-23 it already fails for every even picture width: the middle of each pixel lies halfway between two of the card's numbers, and pixels become equal in pairs. With 1 % more all of them differ (found in 01-01)
- **Differences:** C# calculates the orbit of the centre with many digits. The card calculates for each pixel only how far it is from that orbit. These differences are tiny, but 7 digits are enough for them
- Doubles for every pixel are no better: 40.7 % at 10^13
- Without a graphics card (SwiftShader, as in the probe) it needs 0.05 s at 10^3 and 1.5 s at 10^13

### The step for each pixel, as tested

`orbit` is a texture of the format RG32F, 1024 points wide, read with `texelFetch`. `orbitLength` counts its points, the first is 0. `step_` is the distance of two pixels.

```glsl
vec2 ref(int m) { return texelFetch(orbit, ivec2(m & 1023, m >> 10), 0).xy; }

vec2 dc = (gl_FragCoord.xy - size * .5) * step_, d = vec2(0), R = vec2(0);
int m = 0, n = 0;
for (; n < limit; n++) {
    vec2 z = R + d;
    float zz = dot(z, z);
    if (zz > 4.) break;
    // Closer to 0 than to the orbit, or the orbit is over: go on from its beginning
    if (zz < dot(d, d) || m >= orbitLength - 1) { d = z; m = 0; R = vec2(0); }
    vec2 t = 2. * R + d;
    d = vec2(t.x * d.x - t.y * d.y, t.x * d.y + t.y * d.x) + dc;
    m++;
    R = ref(m);
}
```

## Consequences

1. The Mandelbrot set is **always** drawn with differences, also without zoom. It costs a few milliseconds, and there is only one way to test
2. The centre of the view is a pair of doubles for each direction, otherwise the picture jumps while it is moved at 10^13
3. This only works for z² + c. All others use the card alone and stop zooming at a pixel step of 1.01 x 2^-23, `View.DeepestWithoutDifferences`
4. One long drawing call can freeze a weak graphics card, and the browser then takes the card away. So draw deep pictures in strips
5. No AOT compilation and no three.js: neither is needed. 3D fractals are drawn by a shader of our own
