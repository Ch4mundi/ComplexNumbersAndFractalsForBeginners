// The programs for the graphics card. Every one is a text that the browser translates for the card of this computer.
//
// There are two kinds. The first one counts: for every pixel, how many steps the path takes until it flees, or finds a solution, or how bright a body is
// at this place. It writes the numbers into a texture (card.js). The second one, which is very short, turns numbers into colours, on the page
// (fractal.js) or for a file (tiles.js).

export const ORBIT_WIDTH = 1024; // points in one row of the texture
export const LOOKS = 4; // at every pixel of a body at rest, a little beside each other. Otherwise its edges would look like stairs

const STAYS_INSIDE = '-1000.'; // in place of a number of steps, which can be a little below 0
const BRIGHTEST = '.001', DARKEST = '.95'; // as in Palette.cs: a solution only gets darker, however many steps it takes
const STEP_BITS = 24; // the lower part of the first number. The upper part is the number of a solution, or 0

export const VERTEX_SHADER = `#version 300 es
void main() { // one triangle that covers the whole picture
    gl_Position = vec4(vec2(gl_VertexID & 1, gl_VertexID >> 1) * 4. - 1., 0., 1.);
}`;

// It is translated once for every rule, so no pixel has to ask which rule it is.
export const countShader = rule => rule.body ? bodyShader(rule) : rule.formula ? formulaShader(rule) : rule.solutions > 0 ? searchShader(rule) : fleeShader(rule);

// The twin of Escape.cs and Differences.cs.
const fleeShader = ({ power, fold, isStart, hasDifferences }) => `#version 300 es
precision highp float;
precision highp int;
precision highp sampler2D;

uniform vec2 centre;         // of the picture, in the plane
uniform vec2 halfSize;       // from the lower left corner to this centre, in pixels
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
uniform float height;     // of the whole picture, at the middle of the body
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

    float reach = .0124 * sqrt(height), open = 0., share = 1., all = 0.;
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

// The twin of Colouring.cs: from the numbers of a pixel to its colour.
const colours = isBody => `
uniform usampler2D counts;
uniform sampler2D palette;
uniform vec2 numbers;     // how many columns and rows of numbers there are
uniform float density;
uniform float shift;
uniform float strips;     // how many rows the palette has: one for fleeing, and one for each solution
uniform bool hasBands;
uniform vec3 inside;
uniform float atLeast;    // so many steps at least where the card has given up, or less than 0 if these points stay inside
uniform vec3 beyond;      // where there is no picture

const float GAMMA = 2.2; // the numbers of a screen are not proportional to its light

${isBody ? `
vec4 bodyAt(ivec2 pixel) { // in light, and the share of the pixel that it covers
    uvec2 n = texelFetch(counts, clamp(pixel, ivec2(0), ivec2(numbers) - 1), 0).xy;
    vec2 light = unpackUnorm2x16(n.x), place = unpackUnorm2x16(n.y);
    vec3 own = pow(textureLod(palette, vec2(2. * place.x * density + shift, .5 / strips), 0.).rgb, vec3(GAMMA));
    return vec4(clamp(own * 2. * light.x + .08 * light.y, 0., 1.), place.y);
}

vec3 colourAt(ivec2 pixel) {
    vec4 body = bodyAt(pixel);
    return pow(mix(pow(beyond, vec3(GAMMA)), body.rgb, body.a), vec3(1. / GAMMA));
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
}`}`;

// For the page. The picture may be an old one, which is then drawn where its points lie in the new view.
export const colourShader = isBody => `#version 300 es
precision highp float;
precision highp int;
precision highp usampler2D;

uniform vec2 halfSize;
uniform vec3 place;       // how far the picture is moved, in pixels, and by which factor it is enlarged
uniform float coarseness;

out vec4 colour;
${colours(isBody)}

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

/**
 * For a file. A square of "finer" times "finer" numbers becomes one pixel. The first row is the upper one, as in a file. Where nothing is beside a body,
 * the pixel can also become transparent.
 */
export const fileShader = (isBody, finer, isTransparent) => `#version 300 es
precision highp float;
precision highp int;
precision highp usampler2D;

uniform float rows; // of pixels

out vec4 colour;
${colours(isBody)}

void main() {
    ivec2 corner = ${finer} * ivec2(gl_FragCoord.x, rows - gl_FragCoord.y);
    ${isBody && isTransparent ? `
    vec4 body = bodyAt(corner);
    colour = vec4(pow(body.rgb, vec3(1. / GAMMA)), body.a);` : finer === 1 ? `
    colour = vec4(colourAt(corner), 1.);` : `
    vec3 light = vec3(0.);
    for (int i = 0; i < ${finer * finer}; i++) light += pow(colourAt(corner + ivec2(i % ${finer}, i / ${finer})), vec3(GAMMA));
    colour = vec4(pow(light / ${finer * finer}., vec3(1. / GAMMA)), 1.);`}
}`;
