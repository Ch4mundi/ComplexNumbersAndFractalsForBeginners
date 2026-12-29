// A fractal on the page, drawn by the graphics card in two steps. First it counts for every pixel how many steps the orbit takes until it
// flees, or finds a solution, and writes the numbers into a texture. Then a second, very short program turns numbers into colours. So colours can change
// without counting again, and a new picture can grow in the background while the old one follows the hand.
//
// For a body in space, the first program follows a ray of light for every pixel, and writes down how bright the place is where it ends.
//
// C# knows where the view is, with 32 digits (Interop/FractalView.cs). This file only knows pixels: it reports what the visitor
// does, and gets back what to draw. The programs are in shaders.js, and card.js runs them in portions. The same functions also draw a picture for a
// file (tiles.js).

import { boardColour, Card } from './card.js';
import { Gestures } from './gestures.js';
import { colourShader, countShader, LOOKS } from './shaders.js';
import { Tiles } from './tiles.js';

const COARSENESS = [1, 2, 3, 4, 6, 8]; // while the view moves, one number may count for a square of so many pixels
const REST = 120; // ms without a change, then the picture becomes sharp
const GROWTH_PAUSE = 100; // ms between two looks at a picture that is growing. Without a graphics card, each look takes about 20 ms
const NEW_PLACE = 4; // a view so many times larger or smaller than before says nothing about how long the next portion takes
const MOST_PIXELS = 3840 * 2160; // even if a screen has more: each of them needs about 30 bytes on the card

const fractals = new Map(); // element id -> Fractal, or id of a file -> Tiles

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
 * Prepares a picture for a file that has been begun in file.js. "finer" is 2 for four looks at every pixel. "resized" gets its size, "progressed" the
 * share that is done, from 0 to 1. What it shows is said with the same functions as for a picture on the page, and finished() draws it.
 * Returns false if there is no graphics card for it.
 */
export function createForFile(id, finer, isTransparent, resized, progressed) {
    dispose(id);
    const gl = document.createElement('canvas').getContext('webgl2', { depth: false, antialias: false, powerPreference: 'high-performance' });
    if (!gl) {
        return false;
    }

    const tiles = new Tiles(id, gl, finer, isTransparent, progressed);
    fractals.set(id, tiles);
    tiles.begin(resized);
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

/** Fulfilled when the picture is complete and sharp. A picture for a file is not drawn before somebody asks for this. */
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
    #hasColours = false;

    #card;
    #targets = []; // two pictures of numbers, one to be seen and one to be drawn
    #shown = null; // the picture that can be seen: { target, isBody, coarseness, looks, columns, rows, atLeast, factor, right, up }
    #coming = null; // the picture that is being drawn, with "done": so many of its rows are ready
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
        this.#card = new Card(gl);
        const { signal } = this.#listeners;
        canvas.addEventListener('webglcontextlost', event => {
            event.preventDefault(); // otherwise it never comes back
            this.#forgetCard();
            this.#isLost = true;
            tell.noted('lost');
        }, { signal });
        canvas.addEventListener('webglcontextrestored', () => {
            this.#isLost = false;
            this.#card.prepare();
            this.#makeTargets();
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
        this.#card.program(colourShader(false)); // begins to translate it
        this.#resize();
        this.#resizeObserver.observe(this.#canvas);
        this.#watchResolution();
    }

    show(wanted, factor, right, up) {
        const isNewPlace = !this.#wanted || factor > NEW_PLACE || factor < 1 / NEW_PLACE || wanted.limit > 2 * this.#wanted.limit
            || JSON.stringify(wanted.rule) !== JSON.stringify(this.#wanted.rule);
        if (isNewPlace) {
            this.#card.beCareful();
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
        this.#card.setOrbit(points);
    }

    paint(colours) {
        this.#card.setColours(colours);
        this.#hasColours = true;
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
        if (this.#isLost || !this.#wanted || !this.#hasColours) {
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
        if (this.#isStale && !this.#card.isBusy) {
            const pixels = this.#width * this.#height;
            const coarseness = COARSENESS.find(value => pixels / (value * value) <= this.#card.portion) ?? COARSENESS.at(-1);
            this.#isStale = !this.#start(coarseness, 1);
        }
    }

    /** Begins a picture with its first portion. Returns false if the program for it is still being translated. */
    #start(coarseness, looks) {
        let program;
        try {
            program = this.#card.program(countShader(this.#wanted.rule));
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
            target: this.#targets.find(target => target !== this.#shown?.target),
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
        const { target, isBody, coarseness, looks, columns, rows, done, atLeast, program } = this.#coming;
        this.#coming.done += this.#card.count(program, target, this.#wanted,
            { width: this.#width, height: this.#height, pixelStep: this.#wanted.pixelStep, coarseness, looks, columns, rows, done });
        if (this.#coming.done === rows) {
            this.#shown = { target, isBody, coarseness, looks, columns, rows, atLeast, factor: 1, right: 0, up: 0 };
            this.#coming = null;
        }
        this.#wait(1);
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
        if (this.#isLost) {
            return;
        }
        if (!this.#card.isFree()) {
            this.#wait(2);
            return;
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
        if (this.#isFinished(this.#shown) && !this.#isStale && !this.#coming && !this.#card.isBusy) {
            this.#waiting.splice(0).forEach(({ resolve }) => resolve());
        }
    }

    /** Numbers become colours: the last complete picture, and above it what is ready of the new one. */
    #paintPicture() {
        const gl = this.#gl;
        gl.bindFramebuffer(gl.FRAMEBUFFER, null);
        gl.viewport(0, 0, this.#width, this.#height);

        const beyond = boardColour();
        const draw = picture => {
            const { program, places } = this.#card.program(colourShader(picture.isBody), true);
            this.#card.useColours({ program, places }, picture, beyond);
            gl.uniform2f(places.halfSize, this.#width / 2, this.#height / 2);
            gl.uniform3f(places.place, picture.right, picture.up, picture.factor);
            gl.uniform1f(places.coarseness, picture.coarseness);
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

    // ---------------------------------------------------------------- the card

    #forgetCard() {
        clearTimeout(this.#timer);
        this.#card.forget();
        [this.#targets, this.#shown, this.#coming] = [[], null, null];
    }

    #makeTargets() {
        this.#targets.forEach(target => this.#card.delete(target));
        [this.#shown, this.#coming, this.#targets] = [null, null, []];
        if (this.#width > 0 && this.#height > 0) {
            this.#targets = [0, 1].map(() => this.#card.numbers(this.#width, this.#height));
        }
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
