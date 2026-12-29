// A fractal, drawn by the graphics card in two steps. First it counts for every pixel how many steps the orbit takes until it
// flees, or finds a solution, and writes the numbers into a texture. Then a second, very short program turns numbers into colours. So colours can change
// without counting again, and a new picture can grow in the background while the old one follows the hand.
//
// For a body in space, the first program follows a ray of light for every pixel, and writes down how bright the place is where it ends.
//
// C# knows where the view is, with 32 digits (Interop/FractalView.cs). This file only knows pixels: it reports what the visitor
// does, and gets back what to draw. Shaders of fractals can take long. One long drawing call would stop the whole computer from
// drawing, so the work is cut into portions that take about PORTION_TIME each.

import { Gestures } from './gestures.js';

const PORTION_TIME = 30; // ms
const FIRST_PORTION = 40_000; // pixels, for a card about which nothing is known yet
const SMALLEST_PORTION = 500;
const LARGEST_PORTION = 50_000_000;
const SMALLEST_HEIGHT = 16; // rows. Without a graphics card every core of the processor takes a few: one row alone takes as long as 16
const COARSENESS = [1, 2, 3, 4, 6, 8]; // while the view moves, one number may count for a square of so many pixels
const REST = 120; // ms without a change, then the picture becomes sharp
const GROWTH_PAUSE = 100; // ms between two looks at a picture that is growing. Without a graphics card, each look takes about 20 ms
const LOOKS = 4; // at every pixel of a body at rest, a little beside each other. Otherwise its edges would look like stairs
const NEW_PLACE = 4; // a view so many times larger or smaller than before says nothing about how long the next portion takes

const MOST_PIXELS = 3840 * 2160; // even if a screen has more: each of them needs about 30 bytes on the card
const ORBIT_WIDTH = 1024; // points in one row of the texture
const STAYS_INSIDE = '-1000.'; // in place of a number of steps, which can be a little below 0
const BRIGHTEST = '.001', DARKEST = '.95'; // as in Palette.cs: a solution only gets darker, however many steps it takes
const MOST_PROGRAMS = 16; // on the card. Whoever types a formula makes a new one with every key
const STEP_BITS = 24; // the lower part of the first number. The upper part is the number of a solution, or 0

const VERTEX_SHADER = `#version 300 es
void main() { // one triangle that covers the whole picture
    gl_Position = vec4(vec2(gl_VertexID & 1, gl_VertexID >> 1) * 4. - 1., 0., 1.);
}`;

// It is translated once for every rule, so no pixel has to ask which rule it is.
const countShader = rule => rule.body ? bodyShader(rule) : rule.formula ? formulaShader(rule) : rule.solutions > 0 ? searchShader(rule) : fleeShader(rule);

// The twin of Escape.cs and Differences.cs.
const fleeShader = ({ power, fold, isStart, hasDifferences }) => `#version 300 es
precision highp float;
precision highp int;
precision highp sampler2D;

uniform vec2 centre;         // of the picture, in the plane
uniform vec2 halfSize;       // of the picture, in pixels
uniform float pixelStep;     // the distance of two pixels in the plane
uniform float coarseness;    // so many pixels share one number
uniform int limit;
uniform vec2 juliaC;
uniform sampler2D orbit;     // the orbit for the reference point, calculated by C# with many digits
uniform int orbitEnd;        // the number of its last point
uniform vec2 fromReference;  // from the reference point to the centre of the picture

out uvec2 result; // the number of steps, and the same with decimals, or STAYS_INSIDE

const int MOST_STEPS = 1 << 20; // some computers only accept loops whose end is known from the beginning
const int STEPS_TO_SMOOTH_RADIUS = 64;
const float STAYS_INSIDE = ${STAYS_INSIDE};

vec2 next(vec2 z, vec2 c) {
    ${['', 'z = abs(z);', 'z.y = -z.y;'][fold]}
    vec2 p = vec2(z.x * z.x - z.y * z.y, 2. * z.x * z.y);
    for (int i = 2; i < ${power}; i++) p = vec2(p.x * z.x - p.y * z.y, p.x * z.y + p.y * z.x);
    return p + c;
}

vec2 reference(int m) { return texelFetch(orbit, ivec2(m & ${ORBIT_WIDTH - 1}, m >> ${Math.log2(ORBIT_WIDTH)}), 0).xy; }

void main() {
    vec2 fromCentre = (gl_FragCoord.xy * coarseness - halfSize) * pixelStep;
    vec2 c = ${isStart ? 'juliaC' : 'centre + fromCentre'};
    vec2 z = ${isStart ? 'centre + fromCentre' : 'vec2(0.)'};
    int steps = 0;
    ${hasDifferences ? `
    vec2 dc = fromReference + fromCentre, d = vec2(0.), r = vec2(0.);
    int m = 0;
    for (; steps < MOST_STEPS; steps++) {
        if (steps >= limit) break;
        z = r + d;
        float distance2 = dot(z, z);
        if (distance2 > 4.) break;
        if (distance2 < dot(d, d) || m >= orbitEnd) { d = z; r = vec2(0.); m = 0; }
        vec2 t = 2. * r + d;
        d = vec2(t.x * d.x - t.y * d.y, t.x * d.y + t.y * d.x) + dc;
        m++;
        r = reference(m);
    }` : `
    for (; steps < MOST_STEPS; steps++) {
        if (steps >= limit || dot(z, z) > 4.) break;
        z = next(z, c);
    }`}
    if (steps >= limit) {
        result = uvec2(uint(limit), floatBitsToUint(STAYS_INSIDE));
        return;
    }

    int far = steps;
    for (int i = 0; i < STEPS_TO_SMOOTH_RADIUS; i++) {
        if (dot(z, z) > 1e4) break;
        z = next(z, c);
        far++;
    }
    float distance2 = dot(z, z);
    float smoothSteps = distance2 > 1e4 ? float(far) - log2(.5 * log2(distance2)) / log2(${power}.) : float(steps);
    result = uvec2(uint(steps), floatBitsToUint(smoothSteps));
}`;

// z to a whole power, with as few multiplications as possible and without a loop. The twin of Held.Power.
const writtenPower = power => {
    const steps = [];
    let result = '';
    for (let rest = power; rest > 0; rest >>= 1) {
        if (rest & 1) {
            steps.push(result ? 'result = times(result, z);' : 'vec2 result = z;');
            result = 'result';
        }
        if (rest > 1) steps.push('z = times(z, z);');
    }
    return `vec2 power${power}(vec2 z) { ${steps.join(' ')} return ${result || 'vec2(1., 0.)'}; }`;
};

// The twin of Formula.cs and Held.cs, which explain how it works. Both have to change together. The formula does not come from the visitor, but from
// CardText.cs, and consists only of the words below.
const formulaShader = ({ formula, isStart }) => `#version 300 es
precision highp float;
precision highp int;

uniform vec2 centre;
uniform vec2 halfSize;
uniform float pixelStep;
uniform float coarseness;
uniform int limit;
uniform vec2 juliaC;
uniform vec2 start;       // of all paths on a map
uniform bool startsAtC;   // instead
uniform vec2 a;
uniform vec2 b;

out uvec2 result; // the number of steps, and the same with decimals, or STAYS_INSIDE

const int MOST_STEPS = 1 << 20;
const float FAR = 1000., LARGEST = 1e18, SMALLEST_SQUARE = 1e-36, SMALLEST_DIFFERENCE = 1e-9;
const float LARGEST_ANGLE = 1e6, LARGEST_EXPONENT = 42., LARGEST_FOR_TAN = 20., HALF_TURN = 3.14159265;

vec2 hold(vec2 z) { return clamp(z, -LARGEST, LARGEST); }

vec2 times(vec2 a, vec2 b) { return hold(vec2(a.x * b.x - a.y * b.y, a.x * b.y + a.y * b.x)); }

vec2 dividedBy(vec2 a, vec2 b) {
    float size = max(abs(b.x), abs(b.y));
    if (size < 1. / LARGEST) return vec2(LARGEST, 0.);
    b /= size;
    return hold(vec2(a.x * b.x + a.y * b.y, a.y * b.x - a.x * b.y) / dot(b, b) / size);
}

float angle(float x) { return abs(x) > LARGEST_ANGLE ? 0. : x; }

float exponent(float x) { return clamp(x, -LARGEST_EXPONENT, LARGEST_EXPONENT); }

vec2 complexExp(vec2 z) { return hold(exp(min(z.x, LARGEST_EXPONENT)) * vec2(cos(angle(z.y)), sin(angle(z.y)))); }

vec2 complexLog(vec2 z) { return vec2(.5 * log(max(dot(z, z), SMALLEST_SQUARE)), z.y == 0. ? (z.x < 0. ? HALF_TURN : 0.) : atan(z.y, z.x)); }

vec2 complexSqrt(vec2 z) {
    float root = sqrt(.5 * (length(z) + abs(z.x)));
    if (root == 0.) return vec2(0.);
    return z.x >= 0. ? vec2(root, z.y / (2. * root)) : vec2(abs(z.y) / (2. * root), z.y < 0. ? -root : root);
}

vec2 complexSin(vec2 z) {
    vec2 at = vec2(angle(z.x), exponent(z.y));
    return hold(vec2(sin(at.x) * cosh(at.y), cos(at.x) * sinh(at.y)));
}

vec2 complexCos(vec2 z) {
    vec2 at = vec2(angle(z.x), exponent(z.y));
    return hold(vec2(cos(at.x) * cosh(at.y), -sin(at.x) * sinh(at.y)));
}

vec2 complexTan(vec2 z) {
    vec2 at = 2. * vec2(angle(z.x), clamp(z.y, -LARGEST_FOR_TAN, LARGEST_FOR_TAN));
    return hold(vec2(sin(at.x), sinh(at.y)) / max(cos(at.x) + cosh(at.y), 1. / LARGEST));
}

vec2 complexSinh(vec2 z) {
    vec2 at = vec2(exponent(z.x), angle(z.y));
    return hold(vec2(sinh(at.x) * cos(at.y), cosh(at.x) * sin(at.y)));
}

vec2 complexCosh(vec2 z) {
    vec2 at = vec2(exponent(z.x), angle(z.y));
    return hold(vec2(cosh(at.x) * cos(at.y), sinh(at.x) * sin(at.y)));
}

vec2 complexConj(vec2 z) { return vec2(z.x, -z.y); }

vec2 complexAbs(vec2 z) { return vec2(length(z), 0.); }

vec2 complexRe(vec2 z) { return vec2(z.x, 0.); }

vec2 complexIm(vec2 z) { return vec2(z.y, 0.); }

vec2 power(vec2 z, vec2 p) { return complexExp(times(p, complexLog(z))); }

${Array.from({ length: 16 }, (_, power) => writtenPower(power)).join('\n')}

float height(float far) { return log(log(far * far + 2.71828183)); }

void main() {
    vec2 point = centre + (gl_FragCoord.xy * coarseness - halfSize) * pixelStep;
    vec2 c = ${isStart ? 'juliaC' : 'point'};
    vec2 z = ${isStart ? 'point' : 'startsAtC ? point : start'};
    float before = 0., far = length(z);
    int steps = 0;
    for (; steps < MOST_STEPS; steps++) {
        if (steps >= limit || far > FAR) break;
        z = ${formula};
        before = far;
        far = length(z);
    }
    if (far <= FAR) {
        result = uvec2(uint(limit), floatBitsToUint(${STAYS_INSIDE}));
        return;
    }
    float last = height(min(far, LARGEST));
    float smoothSteps = steps == 0 ? 0. : float(steps) - (last - height(FAR)) / max(last - height(before), SMALLEST_DIFFERENCE);
    result = uvec2(uint(steps), floatBitsToUint(smoothSteps));
}`;

// The twin of Newton.cs: which solution a path finds, and after how many steps.
const searchShader = ({ isStart, solutions }) => `#version 300 es
precision highp float;
precision highp int;

uniform vec2 centre;
uniform vec2 halfSize;
uniform float pixelStep;
uniform float coarseness;
uniform int limit;
uniform vec2 solutions[${solutions}];
uniform float stepLength;    // 1 is Newton's rule

out uvec2 result; // the number of the solution, beginning with 1, above the ${STEP_BITS} bits for the steps, and the steps with decimals

const int MOST_STEPS = 1 << 20;
const float NEAR = 1e-3, NOISE = 1e-6, SMALLEST_SUM = 1e-12;

void main() {
    vec2 point = centre + (gl_FragCoord.xy * coarseness - halfSize) * pixelStep;
    vec2 places[${solutions}];
    vec2 middle = vec2(0.);
    for (int i = 0; i < ${solutions}; i++) {
        places[i] = ${isStart ? '' : `i == ${solutions - 1} ? point : `}solutions[i];
        middle += places[i] / ${solutions}.;
    }

    vec2 z = ${isStart ? 'point' : 'middle'}, before = z;
    for (int steps = 0; steps < MOST_STEPS; steps++) {
        if (steps >= limit) break;
        vec2 sum = vec2(0.);
        for (int i = 0; i < ${solutions}; i++) {
            vec2 way = z - places[i];
            float square = dot(way, way);
            if (square < NEAR * NEAR) {
                float first = distance(before, places[i]);
                float smoothSteps = steps == 0 ? 0. : float(steps - 1) + log(first / NEAR) / log(first / max(sqrt(square), NOISE));
                result = uvec2(uint(i + 1) << ${STEP_BITS} | uint(steps), floatBitsToUint(smoothSteps));
                return;
            }
            sum += vec2(way.x, -way.y) / square;
        }
        float size = dot(sum, sum);
        if (size < SMALLEST_SUM * SMALLEST_SUM) break;
        before = z;
        z -= stepLength * vec2(sum.x, -sum.y) / size;
    }
    result = uvec2(uint(limit), floatBitsToUint(${STAYS_INSIDE}));
}`;

// The twin of Body.cs and Photo.cs, which explain how it works. Both have to change together.
const bodyShader = ({ body }) => `#version 300 es
precision highp float;
precision highp int;

uniform mat3 camera;      // the directions right, up, and from the body to the camera
uniform vec2 halfSize;
uniform float pixelStep;  // at the middle of the body
uniform float coarseness;
uniform int looks;
uniform int limit;
uniform float knife;      // everything above this height has been cut away
${body === 'bulb' ? 'uniform float power;' : 'uniform vec2 juliaC;\nconst float power = 2.;'}

out uvec2 result; // light / 2 and shine, how close the path comes to 0 / 2 and the share of the looks that meet the body: 16 bits each

const int MOST_STEPS = 1 << 10, MOST_LOOKS = 500, LOOKS_FOR_CORNERS = 5, LOOKS_FOR_SHADOW = 60;
const float DISTANCE = 6.;
const vec2 SHIFTS[${LOOKS}] = vec2[](vec2(-.125, -.375), vec2(.375, -.125), vec2(.125, .375), vec2(-.375, .125));

float nearest; // how close the last path has come to 0

void next(inout vec3 z, inout float stretch, float size, vec3 point) {
    ${body === 'bulb' ? `
    float bigger = pow(size, power - 1.);
    float latitude = power * asin(clamp(z.z / max(size, 1e-20), -1., 1.));
    float longitude = z.xy == vec2(0.) ? 0. : power * atan(z.y, z.x);
    z = bigger * size * vec3(cos(latitude) * cos(longitude), cos(latitude) * sin(longitude), sin(latitude)) + point;
    stretch = power * bigger * stretch + 1.;` : `
    z = vec3(z.x * z.x - z.y * z.y - z.z * z.z + juliaC.x, 2. * z.x * z.y + juliaC.y, 2. * z.x * z.z);
    stretch *= 2. * size;`}
    stretch = min(stretch, 1e30);
}

float away(vec3 point) {
    vec3 z = point;
    float stretch = 1., far = 0.;
    nearest = 2.;
    for (int i = ${body === 'bulb' ? 1 : 0}; i < MOST_STEPS; i++) {
        float size = length(z);
        if (size > 2.) far = max(far, (size - 2.) / stretch);
        else if (far == 0.) nearest = min(nearest, size);
        if (i >= limit || size > 16.) {
            far = size > 2. ? max(far, .5 * size / stretch * (log(size) - log(2.) * pow(power, float(i - limit)))) : 0.;
            break;
        }
        next(z, stretch, size, point);
    }
    return max(far, point.z - knife);
}

vec3 surfaceAt(vec3 place, float pixel) {
    const vec2 E = vec2(1., -1.);
    float s = .7 * pixel;
    vec3 sum = away(place + s * E.xyy) * E.xyy + away(place + s * E.yyx) * E.yyx + away(place + s * E.yxy) * E.yxy + away(place + s * E.xxx) * E.xxx;
    return sum == vec3(0.) ? camera[2] : normalize(sum);
}

// Light, shine, how close the path comes to 0, and 1, or nothing beside the body.
vec4 look(vec2 place) {
    float pixel = pixelStep * coarseness;
    vec3 from = DISTANCE * camera[2], way = camera * normalize(vec3(place, -DISTANCE));
    float middle = -dot(from, way), half_ = middle * middle - DISTANCE * DISTANCE + 4.;
    if (half_ <= 0.) return vec4(0.);
    half_ = sqrt(half_);

    float far = middle - half_;
    vec3 at;
    bool isThere = false;
    for (int i = 0; i < MOST_LOOKS && far < middle + half_; i++) {
        at = from + far * way;
        float d = away(at);
        if (d < .5 * pixel) {
            isThere = true;
            break;
        }
        far += d;
    }
    if (!isThere) return vec4(0.);

    float close = nearest;
    vec3 surface = at.z > knife ? vec3(0., 0., 1.) : surfaceAt(at, pixel);

    float reach = .0124 * sqrt(2. * halfSize.y * pixelStep), open = 0., share = 1., all = 0.;
    for (int i = 1; i <= LOOKS_FOR_CORNERS; i++) {
        float d = reach * float(i * i);
        open += share * clamp(2. * away(at + d * surface) / d, 0., 1.);
        all += share;
        share *= .7;
    }
    open /= all;

    vec3 lamp = camera * normalize(vec3(-.5, .7, .6));
    float shadow = 1., gone = 4. * pixel;
    for (int i = 0; i < LOOKS_FOR_SHADOW && gone < 1.5 && shadow > .01; i++) {
        float d = away(at + gone * lamp);
        shadow = min(shadow, 12. * d / gone);
        gone += min(max(d, pixel), .1); // clamp is undefined when a pixel is larger than .1
    }

    return vec4(.25 * open + .95 * max(0., dot(surface, lamp)) * shadow * (.4 + .6 * open),
        pow(max(0., dot(reflect(way, surface), lamp)), 20.) * shadow, close, 1.);
}

void main() {
    vec4 sum = vec4(0.);
    for (int i = 0; i < ${LOOKS}; i++) {
        if (i >= looks) break;
        sum += look((gl_FragCoord.xy * coarseness - halfSize + (looks > 1 ? SHIFTS[i] : vec2(0.))) * pixelStep);
    }
    vec3 mean = sum.xyz / max(sum.w, 1.);
    result = uvec2(packUnorm2x16(vec2(mean.x / 2., mean.y)), packUnorm2x16(vec2(mean.z / 2., sum.w / float(looks))));
}`;

// The twin of Colouring.cs. The picture may be an old one, which is then drawn where its points lie in the new view.
const colourShader = isBody => `#version 300 es
precision highp float;
precision highp int;
precision highp usampler2D;

uniform usampler2D counts;
uniform sampler2D palette;
uniform vec2 halfSize;
uniform vec3 place;       // how far the picture is moved, in pixels, and by which factor it is enlarged
uniform float coarseness;
uniform vec2 numbers;     // how many columns and rows of numbers there are
uniform float density;
uniform float shift;
uniform float strips;     // how many rows the palette has: one for fleeing, and one for each solution
uniform bool hasBands;
uniform vec3 inside;
uniform float atLeast;    // so many steps at least where the card has given up, or less than 0 if these points stay inside
uniform vec3 beyond;      // where there is no picture yet

out vec4 colour;

${isBody ? `
const float GAMMA = 2.2; // the numbers of a screen are not proportional to its light

vec3 colourAt(ivec2 pixel) {
    uvec2 n = texelFetch(counts, clamp(pixel, ivec2(0), ivec2(numbers) - 1), 0).xy;
    vec2 light = unpackUnorm2x16(n.x), place = unpackUnorm2x16(n.y);
    vec3 own = pow(textureLod(palette, vec2(2. * place.x * density + shift, .5 / strips), 0.).rgb, vec3(GAMMA));
    vec3 lit = clamp(own * 2. * light.x + .08 * light.y, 0., 1.);
    return pow(mix(pow(beyond, vec3(GAMMA)), lit, place.y), vec3(1. / GAMMA));
}` : `
vec3 colourAt(ivec2 pixel) {
    uvec2 n = texelFetch(counts, clamp(pixel, ivec2(0), ivec2(numbers) - 1), 0).xy;
    float smoothSteps = uintBitsToFloat(n.y);
    if (smoothSteps == ${STAYS_INSIDE}) {
        if (atLeast < 0.) return inside;
        smoothSteps = atLeast;
    }
    float steps = hasBands ? float(n.x & ${(1 << STEP_BITS) - 1}u) : smoothSteps;
    float strip = float(n.x >> ${STEP_BITS});
    float at = sqrt(max(0., steps + 2.)) * density + shift;
    return textureLod(palette, vec2(strip > 0. ? clamp(at, ${BRIGHTEST}, ${DARKEST}) : at, (strip + .5) / strips), 0.).rgb;
}`}

void main() {
    vec2 pixel = (gl_FragCoord.xy - halfSize - place.xy) / place.z + halfSize;
    if (any(lessThan(pixel, vec2(0.))) || any(greaterThan(pixel, 2. * halfSize))) {
        colour = vec4(beyond, 1.);
        return;
    }
    // Colours can be mixed, numbers cannot: halfway between 3 steps and "stays inside" there is nothing.
    vec2 at = pixel / coarseness - .5;
    ivec2 corner = ivec2(floor(at));
    vec2 share = fract(at);
    vec3 below = mix(colourAt(corner), colourAt(corner + ivec2(1, 0)), share.x);
    vec3 above = mix(colourAt(corner + ivec2(0, 1)), colourAt(corner + ivec2(1, 1)), share.x);
    colour = vec4(mix(below, above, share.y), 1.);
}`;

const fractals = new Map(); // element id -> Fractal

/**
 * Returns false if this browser cannot do it. "resized" gets the size of the picture in pixels, also at the beginning, "moved" how
 * far the visitor has dragged it to the right and down, "zoomed" a factor and the place that should stay where it is, all in these
 * pixels. "noted" gets "wheel" or "finger" if the visitor tries something that needs an explanation, "home" for the key 0, "lost",
 * "restored" or "broken" if something happens to the graphics card, and "refused" if it does not accept a formula of the visitor.
 */
export function create(id, description, sharpness, resized, moved, zoomed, noted) {
    dispose(id);
    const element = document.getElementById(id);
    if (!element) {
        return true; // the visitor left the page while this file was loading
    }

    const canvas = document.createElement('canvas');
    canvas.setAttribute('role', 'img');
    canvas.setAttribute('aria-label', description);
    element.replaceChildren(canvas);
    const gl = canvas.getContext('webgl2', { alpha: false, antialias: false, depth: false, powerPreference: 'high-performance' });
    if (!gl) {
        return false;
    }

    canvas.tabIndex = 0;
    const fractal = new Fractal(element, canvas, gl, sharpness, { resized, moved, zoomed, noted });
    fractals.set(id, fractal);
    fractal.begin(); // C# answers with show(), which has to find it
    return true;
}

/**
 * Says what to draw from now on. "fold" is 0, 1 for making both parts positive, 2 for mirroring. "allFlee" says that no point stays
 * inside, even if some take longer than the limit. "solutions" are x, y, x, y, ... for a Newton picture, and otherwise empty, and
 * "stepLength" belongs to them. "isStart" says that every point is the start of a path. "factor", "right" and "up" say where the previous view lies within this one.
 */
export function show(id, power, fold, isStart, hasDifferences, centreX, centreY, pixelStep, limit, allFlee, juliaX, juliaY, solutions, stepLength,
    fromX, fromY, factor, right, up) {
    fractals.get(id)?.show({
        rule: { power, fold, isStart, hasDifferences, solutions: solutions.length / 2 }, centre: [centreX, centreY], pixelStep, limit, atLeast: allFlee ? limit : -1,
        juliaC: [juliaX, juliaY], solutions, stepLength, fromReference: [fromX, fromY],
    }, factor, right, up);
}

/**
 * The same for a formula, which has to come from CardText.cs. "numbers" are c, the start of all paths, a and b, two of each. On a map, "startsAtC"
 * says that a path starts at the c to which it belongs.
 */
export function showFormula(id, formula, isStart, startsAtC, numbers, centreX, centreY, pixelStep, limit, factor, right, up) {
    fractals.get(id)?.show({
        rule: { formula, isStart }, startsAtC, juliaC: numbers.slice(0, 2), start: numbers.slice(2, 4), a: numbers.slice(4, 6), b: numbers.slice(6, 8),
        centre: [centreX, centreY], pixelStep, limit, atLeast: -1,
    }, factor, right, up);
}

/**
 * The same for a body in space, "bulb" or "julia". "camera" holds the directions right, up, and to the camera, and "factor" says how much
 * larger everything has become since the previous view.
 */
export function showBody(id, body, power, juliaX, juliaY, limit, knife, camera, pixelStep, factor) {
    // If the body has only turned, the old picture stays where it is until the new one is there. Moving it would shift its outline.
    fractals.get(id)?.show({ rule: { body }, power, juliaC: [juliaX, juliaY], limit, knife, camera, pixelStep, atLeast: -1 }, factor, 0, 0);
}

/** The orbit of the reference point for the next show(): floats x, y, x, y, ... */
export function setOrbit(id, bytes) {
    fractals.get(id)?.setOrbit(new Float32Array(bytes.slice().buffer));
}

/** "strips" are the colours: red, green, blue and 255 of each. The first row is for fleeing, the others for the solutions. */
export function paint(id, strips, rows, density, shift, hasBands) {
    fractals.get(id)?.paint({ strips: strips.slice(), rows, density, shift, hasBands });
}

/** Zooms around the middle, in a short movement. */
export function glide(id, factor) {
    fractals.get(id)?.glide(factor);
}

/** Ends a zoom that is still on its way, because the program goes somewhere else. */
export function stay(id) {
    fractals.get(id)?.stay();
}

/** Fulfilled when the picture is complete and sharp. */
export function finished(id) {
    return fractals.get(id)?.finished() ?? Promise.resolve();
}

/** The two numbers that the card has written for each of some pixels, for tests. Pixels count from the upper left. */
export function read(id, columns, rows) {
    return fractals.get(id)?.read(columns, rows) ?? [];
}

/** The name of the graphics card, or an empty text if the browser keeps it secret. */
export function cardName(id) {
    return fractals.get(id)?.cardName() ?? '';
}

/** Without WebGL: a picture that C# has calculated. */
export function showStill(id, description, pixels, width, height) {
    dispose(id);
    const element = document.getElementById(id);
    if (element) {
        const canvas = document.createElement('canvas'); // the old one may only be used with WebGL
        [canvas.width, canvas.height] = [width, height];
        canvas.setAttribute('role', 'img');
        canvas.setAttribute('aria-label', description);
        canvas.getContext('2d').putImageData(new ImageData(new Uint8ClampedArray(pixels.slice().buffer), width, height), 0, 0);
        element.replaceChildren(canvas);
    }
}

export function dispose(id) {
    fractals.get(id)?.dispose();
    fractals.delete(id);
}

class Fractal {
    #element;
    #canvas;
    #gl;
    #sharpness;
    #tell; // the functions of C#
    #listeners = new AbortController();
    #resizeObserver;

    #width = 0;
    #height = 0;
    #wanted = null; // what C# wants to see
    #orbit = new Float32Array(2);
    #colours = null;

    // What lives on the graphics card. All of it is gone when the browser takes the card away.
    #programs = new Map(); // text of the shader -> { program, places }
    #textures = null;
    #shown = null; // the picture that can be seen: { target, isBody, coarseness, looks, columns, rows, atLeast, factor, right, up }
    #coming = null; // the picture that is being drawn, with "done": so many of its rows are ready
    #portion = FIRST_PORTION;
    #fence = null; // says when the card has begun and finished the last portion
    #lastPaint = 0;
    #isLost = false;

    #isStale = false; // the wanted picture has not been started yet
    #lastChange = 0;
    #sharpenAt = 0; // while the view moves, only coarse pictures are drawn
    #frame = 0;
    #hasNews = false; // something has changed since the last frame
    #timer = 0;
    #waiting = []; // whoever waits for the finished picture

    #gestures;

    constructor(element, canvas, gl, sharpness, tell) {
        [this.#element, this.#canvas, this.#gl, this.#sharpness, this.#tell] = [element, canvas, gl, sharpness, tell];
        const { signal } = this.#listeners;
        canvas.addEventListener('webglcontextlost', event => {
            event.preventDefault(); // otherwise it never comes back
            this.#forgetCard();
            this.#isLost = true;
            tell.noted('lost');
        }, { signal });
        canvas.addEventListener('webglcontextrestored', () => {
            this.#isLost = false;
            this.#prepareCard();
            this.#isStale = this.#wanted !== null;
            tell.noted('restored');
            this.#request();
        }, { signal });
        matchMedia('(prefers-color-scheme: dark)').addEventListener('change', () => this.#request(), { signal });
        this.#gestures = new Gestures(element, canvas, signal, tell, () => this.#request());
        this.#resizeObserver = new ResizeObserver(() => {
            if (!element.isConnected) {
                dispose(element.id); // the page has changed
            } else if (this.#resize()) {
                cancelAnimationFrame(this.#frame);
                this.#frame = 0;
                this.#hasNews = true;
                this.#makeFrame(performance.now()); // at once, or there would be a black flash
            } else {
                this.#request(); // it has been hidden for a while
            }
        });
    }

    begin() {
        this.#prepareCard();
        this.#resize();
        this.#resizeObserver.observe(this.#canvas);
        this.#watchResolution();
    }

    show(wanted, factor, right, up) {
        const isNewPlace = !this.#wanted || factor > NEW_PLACE || factor < 1 / NEW_PLACE || wanted.limit > 2 * this.#wanted.limit
            || JSON.stringify(wanted.rule) !== JSON.stringify(this.#wanted.rule);
        if (isNewPlace) {
            this.#portion = Math.min(this.#portion, FIRST_PORTION);
        }
        this.#wanted = wanted;
        if (this.#shown) {
            const old = this.#shown;
            [old.factor, old.right, old.up] = [old.factor * factor, old.right * factor + right, old.up * factor + up];
        }
        const now = performance.now();
        const isMoving = !isNewPlace && (this.#gestures.isGliding || now - this.#lastChange < 2 * REST);
        this.#lastChange = now;
        this.#sharpenAt = isMoving ? now + REST : now; // a single change need not wait
        this.#isStale = true;
        this.#coming = null;
        this.#request();
    }

    setOrbit(points) {
        this.#orbit = points;
        this.#loadOrbit();
    }

    paint(colours) {
        this.#colours = colours;
        this.#loadPalette();
        this.#request();
    }

    glide(factor) {
        this.#gestures.glide(factor);
    }

    stay() {
        this.#gestures.stay();
    }

    finished() {
        return new Promise((resolve, reject) => {
            this.#waiting.push({ resolve, reject });
            this.#tellIfFinished();
        });
    }

    read(columns, rows) {
        const gl = this.#gl;
        const result = [];
        if (!this.#isFinished(this.#shown)) {
            return result;
        }

        gl.bindFramebuffer(gl.FRAMEBUFFER, this.#shown.target.framebuffer);
        const numbers = new Uint32Array(4 * this.#width);
        let loaded = -1;
        columns.forEach((column, i) => {
            if (rows[i] !== loaded) {
                loaded = rows[i];
                gl.readPixels(0, this.#height - 1 - loaded, this.#width, 1, gl.RGBA_INTEGER, gl.UNSIGNED_INT, numbers);
            }
            result.push(numbers[4 * column], numbers[4 * column + 1]);
        });
        return result;
    }

    cardName() {
        const info = this.#gl.getExtension('WEBGL_debug_renderer_info');
        return String(this.#gl.getParameter(info ? info.UNMASKED_RENDERER_WEBGL : this.#gl.RENDERER) ?? '');
    }

    dispose() {
        this.#listeners.abort();
        this.#resizeObserver.disconnect();
        cancelAnimationFrame(this.#frame);
        this.#forgetCard();
        this.#isLost = true; // nothing will be drawn any more
        this.#waiting.splice(0).forEach(({ resolve }) => resolve());
        this.#gl.getExtension('WEBGL_lose_context')?.loseContext(); // browsers allow only a few, and free them late
        this.#canvas.remove();
    }

    // ---------------------------------------------------------------- one frame

    #request(hasNews = true) {
        this.#hasNews ||= hasNews;
        if (this.#frame === 0) {
            this.#frame = requestAnimationFrame(now => {
                this.#frame = 0;
                this.#makeFrame(now);
            });
        }
    }

    #makeFrame(now) {
        this.#gestures.report(now); // C# answers with show()
        if (this.#isLost || !this.#wanted || !this.#colours) {
            return;
        }

        if (this.#hasNews) {
            this.#hasNews = false;
            try {
                this.#startWanted();
                this.#paintPicture();
                this.#lastPaint = now;
            } catch (error) {
                this.#giveUp(error);
                return;
            }
        }
        if (this.#gestures.isGliding) {
            this.#request();
        } else if (now < this.#sharpenAt) {
            // C# may move the view in the next frame. If this one only asked for a frame then, it would come one too late, and only every second
            // frame would show something new.
            this.#request(false);
        }
    }

    /** A program that the card does not accept. It has been tested on other computers, so this one gets a sentence instead. */
    #giveUp(error) {
        this.#forgetCard();
        this.#isLost = true;
        this.#waiting.splice(0).forEach(({ reject }) => reject(error));
        this.#tell.noted('broken');
        console.error(error);
    }

    /** Starts the wanted picture if the card has nothing to do. */
    #startWanted() {
        if (this.#isStale && !this.#fence) {
            const pixels = this.#width * this.#height;
            const coarseness = COARSENESS.find(value => pixels / (value * value) <= this.#portion) ?? COARSENESS.at(-1);
            this.#isStale = !this.#start(coarseness, 1);
        }
    }

    /** Begins a picture with its first portion. Returns false if the program for it is still being translated. */
    #start(coarseness, looks) {
        let program;
        try {
            program = this.#program(countShader(this.#wanted.rule));
        } catch (error) {
            if (!this.#wanted.rule.formula) {
                throw error;
            }

            // Only this formula cannot be drawn. The last picture stays, until there is another one.
            this.#waiting.splice(0).forEach(({ reject }) => reject(error));
            this.#tell.noted('refused');
            console.error(error);
            return true;
        }
        if (!program) {
            this.#wait(10);
            return false;
        }

        this.#coming = {
            target: this.#textures.targets.find(target => target !== this.#shown?.target),
            isBody: Boolean(this.#wanted.rule.body),
            coarseness,
            looks,
            columns: Math.ceil(this.#width / coarseness),
            rows: Math.ceil(this.#height / coarseness),
            done: 0,
            atLeast: this.#wanted.atLeast,
            program,
        };
        this.#drawPortion();
        return true;
    }

    #drawPortion() {
        const gl = this.#gl;
        const { target, isBody, coarseness, looks, columns, rows, done, atLeast, program: { program, places } } = this.#coming;
        const suitable = Math.max(SMALLEST_HEIGHT, Math.floor(this.#portion / (columns * looks)));
        const height = rows - done < 1.3 * suitable ? rows - done : suitable; // no tiny rest at the end

        const begin = gl.fenceSync(gl.SYNC_GPU_COMMANDS_COMPLETE, 0);
        gl.bindFramebuffer(gl.FRAMEBUFFER, target.framebuffer);
        gl.viewport(0, 0, columns, rows);
        gl.enable(gl.SCISSOR_TEST);
        gl.scissor(0, done, columns, height);
        gl.useProgram(program);
        gl.uniform2f(places.halfSize, this.#width / 2, this.#height / 2);
        gl.uniform1f(places.pixelStep, this.#wanted.pixelStep);
        gl.uniform1f(places.coarseness, coarseness);
        gl.uniform1i(places.limit, this.#wanted.limit);
        gl.uniform2f(places.juliaC, ...this.#wanted.juliaC);
        if (isBody) {
            this.#placeBody(places, looks);
        } else if (this.#wanted.rule.formula) {
            this.#placeFormula(places);
        } else {
            this.#placePlane(places);
        }
        gl.drawArrays(gl.TRIANGLES, 0, 3);
        gl.disable(gl.SCISSOR_TEST);

        this.#coming.done += height;
        if (this.#coming.done === rows) {
            this.#shown = { target, isBody, coarseness, looks, columns, rows, atLeast, factor: 1, right: 0, up: 0 };
            this.#coming = null;
        }
        this.#fence = { begin, end: gl.fenceSync(gl.SYNC_GPU_COMMANDS_COMPLETE, 0), start: performance.now(), pixels: columns * height * looks };
        gl.flush();
        this.#wait(1);
    }

    #placePlane(places) {
        const gl = this.#gl;
        const { centre, solutions, stepLength, fromReference } = this.#wanted;
        gl.uniform2f(places.centre, ...centre);
        if (solutions.length > 0) {
            gl.uniform2fv(places['solutions[0]'], solutions);
            gl.uniform1f(places.stepLength, stepLength);
        }
        gl.uniform1i(places.orbit, 0);
        gl.uniform1i(places.orbitEnd, this.#orbit.length / 2 - 1);
        gl.uniform2f(places.fromReference, ...fromReference);
        gl.activeTexture(gl.TEXTURE0);
        gl.bindTexture(gl.TEXTURE_2D, this.#textures.orbit);
    }

    #placeFormula(places) {
        const gl = this.#gl;
        const { centre, startsAtC } = this.#wanted;
        gl.uniform2f(places.centre, ...centre);
        gl.uniform1i(places.startsAtC, startsAtC);
        for (const name of ['start', 'a', 'b']) {
            gl.uniform2f(places[name], ...this.#wanted[name]);
        }
    }

    #placeBody(places, looks) {
        const gl = this.#gl;
        const { camera, power, knife } = this.#wanted;
        gl.uniformMatrix3fv(places.camera, false, camera);
        gl.uniform1f(places.power, power);
        gl.uniform1f(places.knife, knife);
        gl.uniform1i(places.looks, looks);
    }

    #wait(time) {
        clearTimeout(this.#timer);
        this.#timer = setTimeout(() => {
            try {
                this.#goOn();
            } catch (error) {
                this.#giveUp(error);
            }
        }, time);
    }

    /** Looks whether the card has finished, and gives it the next portion. */
    #goOn() {
        const gl = this.#gl;
        if (this.#isLost) {
            return;
        }
        if (this.#fence) {
            // The card may still have been busy with other work, such as the last look at the picture. That must not count, or the
            // portions would become smaller and smaller without becoming faster.
            const { begin, end, start, pixels } = this.#fence;
            const isFinished = gl.clientWaitSync(end, 0, 0) !== gl.TIMEOUT_EXPIRED;
            if (!isFinished) {
                if (gl.clientWaitSync(begin, 0, 0) === gl.TIMEOUT_EXPIRED) {
                    this.#fence.start = performance.now();
                }
                this.#wait(2);
                return;
            }

            gl.deleteSync(begin);
            gl.deleteSync(end);
            this.#fence = null;
            const time = Math.max(0.1, performance.now() - start);
            const suitable = pixels * Math.min(4, Math.max(1 / 8, PORTION_TIME / time));
            this.#portion = time < PORTION_TIME ? Math.max(this.#portion, suitable) : suitable;
            this.#portion = Math.min(LARGEST_PORTION, Math.max(SMALLEST_PORTION, this.#portion));
        }

        if (this.#isStale) {
            this.#request(); // first the visitor's latest movements
        } else if (this.#coming) {
            this.#drawPortion();
            if (!this.#coming || performance.now() - this.#lastPaint > GROWTH_PAUSE) {
                this.#request();
            }
        } else if (this.#shown && !this.#isFinished(this.#shown)) {
            const rest = this.#sharpenAt - performance.now();
            if (rest > 0) {
                this.#wait(rest);
            } else if (this.#start(1, this.#shown.isBody ? LOOKS : 1)) {
                this.#request();
            }
        }
        this.#tellIfFinished();
    }

    /** True for a picture that cannot become any better. */
    #isFinished(picture) {
        return picture?.coarseness === 1 && picture.looks === (picture.isBody ? LOOKS : 1);
    }

    #tellIfFinished() {
        if (this.#isFinished(this.#shown) && !this.#isStale && !this.#coming && !this.#fence) {
            this.#waiting.splice(0).forEach(({ resolve }) => resolve());
        }
    }

    /** Numbers become colours: the last complete picture, and above it what is ready of the new one. */
    #paintPicture() {
        const gl = this.#gl;
        gl.bindFramebuffer(gl.FRAMEBUFFER, null);
        gl.viewport(0, 0, this.#width, this.#height);
        gl.activeTexture(gl.TEXTURE1);
        gl.bindTexture(gl.TEXTURE_2D, this.#textures.palette);
        gl.activeTexture(gl.TEXTURE0);

        const { rows: strips, density, shift, hasBands } = this.#colours;
        const beyond = this.#boardColour();
        const draw = ({ target, isBody, coarseness, columns, rows, atLeast, factor, right, up }) => {
            const { program, places } = this.#program(colourShader(isBody), true);
            gl.useProgram(program);
            gl.uniform1i(places.counts, 0);
            gl.uniform1i(places.palette, 1);
            gl.uniform2f(places.halfSize, this.#width / 2, this.#height / 2);
            gl.uniform1f(places.density, density);
            gl.uniform1f(places.shift, shift);
            gl.uniform1f(places.strips, strips);
            gl.uniform1i(places.hasBands, hasBands);
            gl.uniform3f(places.inside, 0, 0, 0);
            gl.uniform3f(places.beyond, ...beyond);
            gl.bindTexture(gl.TEXTURE_2D, target.texture);
            gl.uniform3f(places.place, right, up, factor);
            gl.uniform1f(places.coarseness, coarseness);
            gl.uniform1f(places.atLeast, atLeast);
            gl.uniform2f(places.numbers, columns, rows);
            gl.drawArrays(gl.TRIANGLES, 0, 3);
        };
        if (this.#shown) {
            draw(this.#shown);
        } else {
            gl.clearColor(...beyond, 1);
            gl.clear(gl.COLOR_BUFFER_BIT);
        }
        if (this.#coming?.done > 0) {
            gl.enable(gl.SCISSOR_TEST);
            gl.scissor(0, 0, this.#width, Math.min(this.#height, this.#coming.done * this.#coming.coarseness));
            draw({ ...this.#coming, factor: 1, right: 0, up: 0 });
            gl.disable(gl.SCISSOR_TEST);
        }
    }

    #boardColour() {
        const text = getComputedStyle(this.#element).getPropertyValue('--board').trim(); // "#25282d"
        return [1, 3, 5].map(i => (parseInt(text.slice(i, i + 2), 16) || 0) / 255);
    }

    // ---------------------------------------------------------------- the card

    #prepareCard() {
        const gl = this.#gl;
        gl.disable(gl.DITHER);
        gl.pixelStorei(gl.UNPACK_ALIGNMENT, 1);
        this.#textures = { orbit: this.#texture(gl.NEAREST), palette: this.#texture(gl.LINEAR), targets: [] };
        this.#loadOrbit();
        this.#loadPalette();
        this.#makeTargets();
        this.#portion = FIRST_PORTION;
        this.#program(colourShader(false)); // begins to translate it
    }

    #forgetCard() {
        clearTimeout(this.#timer);
        this.#programs.clear();
        [this.#textures, this.#shown, this.#coming, this.#fence] = [null, null, null, null];
    }

    #texture(filter) {
        const gl = this.#gl;
        const texture = gl.createTexture();
        gl.bindTexture(gl.TEXTURE_2D, texture);
        gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MIN_FILTER, filter);
        gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MAG_FILTER, filter);
        gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_S, filter === gl.LINEAR ? gl.REPEAT : gl.CLAMP_TO_EDGE);
        gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_T, gl.CLAMP_TO_EDGE);
        return texture;
    }

    /** Two pictures of numbers, one to be seen and one to be drawn. Every device with WebGL 2 can write textures of whole numbers. */
    #makeTargets() {
        const gl = this.#gl;
        for (const { texture, framebuffer } of this.#textures.targets) {
            gl.deleteTexture(texture);
            gl.deleteFramebuffer(framebuffer);
        }
        [this.#shown, this.#coming, this.#textures.targets] = [null, null, []];
        if (this.#width > 0 && this.#height > 0) {
            this.#textures.targets = [0, 1].map(() => {
                const texture = this.#texture(gl.NEAREST);
                gl.texStorage2D(gl.TEXTURE_2D, 1, gl.RG32UI, this.#width, this.#height);
                const framebuffer = gl.createFramebuffer();
                gl.bindFramebuffer(gl.FRAMEBUFFER, framebuffer);
                gl.framebufferTexture2D(gl.FRAMEBUFFER, gl.COLOR_ATTACHMENT0, gl.TEXTURE_2D, texture, 0);
                return { texture, framebuffer };
            });
        }
    }

    #loadOrbit() {
        const gl = this.#gl;
        if (this.#textures) {
            const rows = Math.ceil(this.#orbit.length / 2 / ORBIT_WIDTH);
            const points = new Float32Array(2 * ORBIT_WIDTH * rows);
            points.set(this.#orbit);
            gl.bindTexture(gl.TEXTURE_2D, this.#textures.orbit);
            gl.texImage2D(gl.TEXTURE_2D, 0, gl.RG32F, ORBIT_WIDTH, rows, 0, gl.RG, gl.FLOAT, points);
        }
    }

    #loadPalette() {
        const gl = this.#gl;
        if (this.#textures && this.#colours) {
            gl.bindTexture(gl.TEXTURE_2D, this.#textures.palette);
            gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA8, this.#colours.strips.length / 4 / this.#colours.rows, this.#colours.rows, 0, gl.RGBA,
                gl.UNSIGNED_BYTE, this.#colours.strips);
        }
    }

    /** The program, or null as long as it is being translated, which can take a second on some computers. */
    #program(shader, mustWait = false) {
        const gl = this.#gl;
        let entry = this.#programs.get(shader);
        this.#programs.delete(shader); // the last one that was needed stands at the end
        if (!entry) {
            const program = gl.createProgram();
            for (const [kind, text] of [[gl.VERTEX_SHADER, VERTEX_SHADER], [gl.FRAGMENT_SHADER, shader]]) {
                const part = gl.createShader(kind);
                gl.shaderSource(part, text);
                gl.compileShader(part);
                gl.attachShader(program, part);
                gl.deleteShader(part); // as soon as its program is deleted
            }
            gl.linkProgram(program);
            entry = { program, places: null };
        }
        this.#programs.set(shader, entry);
        if (this.#programs.size > MOST_PROGRAMS) {
            // The picture that is being drawn has asked for its program just before.
            const [oldest, { program }] = this.#programs.entries().next().value;
            this.#programs.delete(oldest);
            gl.deleteProgram(program);
        }
        if (!entry.places) {
            const parallel = gl.getExtension('KHR_parallel_shader_compile');
            if (parallel && !mustWait && !gl.getProgramParameter(entry.program, parallel.COMPLETION_STATUS_KHR)) {
                return null;
            }
            if (!gl.getProgramParameter(entry.program, gl.LINK_STATUS) && !gl.isContextLost()) {
                const logs = gl.getAttachedShaders(entry.program).map(part => gl.getShaderInfoLog(part));
                throw new Error(`The graphics card does not accept the program: ${logs.join(' ')} ${gl.getProgramInfoLog(entry.program)}`);
            }
            entry.places = {};
            for (let i = 0; i < gl.getProgramParameter(entry.program, gl.ACTIVE_UNIFORMS); i++) {
                const { name } = gl.getActiveUniform(entry.program, i);
                entry.places[name] = gl.getUniformLocation(entry.program, name);
            }
        }
        return entry;
    }

    // ---------------------------------------------------------------- the size

    /** Returns true if the size has changed. */
    #resize() {
        const [clientWidth, clientHeight] = [this.#canvas.clientWidth, this.#canvas.clientHeight];
        const ratio = this.#sharpness > 0 ? this.#sharpness : Math.min(devicePixelRatio, 2, Math.sqrt(MOST_PIXELS / Math.max(1, clientWidth * clientHeight)));
        const [width, height] = [Math.round(clientWidth * ratio), Math.round(clientHeight * ratio)];
        if (width === 0 || height === 0 || (width === this.#width && height === this.#height)) {
            return false;
        }

        [this.#width, this.#height] = [this.#canvas.width, this.#canvas.height] = [width, height];
        if (!this.#isLost) {
            this.#makeTargets();
        }
        this.#tell.resized(width, height);
        return true;
    }

    /** The size stays the same when the window moves to a screen with another resolution. */
    #watchResolution() {
        matchMedia(`(resolution: ${devicePixelRatio}dppx)`).addEventListener('change', () => {
            this.#resize();
            this.#watchResolution();
        }, { once: true, signal: this.#listeners.signal });
    }
}
