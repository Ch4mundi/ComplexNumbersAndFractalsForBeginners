// The graphics card, with everything that lives on it: programs, colours, the orbit of the reference point, and the pictures of numbers.
//
// The picture on the page (fractal.js) and the picture for a file (tiles.js) work with the card in the same way. They say what to count, and
// the card does as much of it as it can in a short time. Programs for fractals can take long, and one long call would stop the whole computer
// from drawing, so the work is cut into portions that take about PORTION_TIME each.

import { ORBIT_WIDTH, VERTEX_SHADER } from './shaders.js';

const PORTION_TIME = 30; // ms
const FIRST_PORTION = 40_000; // pixels, for a card about which nothing is known yet
const SMALLEST_PORTION = 500;
const LARGEST_PORTION = 50_000_000;
const SMALLEST_HEIGHT = 16; // rows. Without a graphics card every core of the processor takes a few: one row alone takes as long as 16
const MOST_PROGRAMS = 16; // on the card. Whoever types a formula makes a new one with every key

export class Card {
    #gl;
    #orbit = new Float32Array(2);
    #colours = null;

    // What lives on the graphics card. All of it is gone when the browser takes the card away.
    #programs = new Map(); // text of the shader -> { program, places }
    #textures = null;
    #portion = FIRST_PORTION;
    #work = null; // the last portion: says when the card has begun and finished it

    constructor(gl) {
        this.#gl = gl;
        this.prepare();
    }

    /** Puts everything on the card, at the beginning and when the browser gives it back. */
    prepare() {
        const gl = this.#gl;
        gl.disable(gl.DITHER);
        gl.pixelStorei(gl.UNPACK_ALIGNMENT, 1);
        this.#textures = { orbit: this.#texture(gl.NEAREST), palette: this.#texture(gl.LINEAR) };
        this.#portion = FIRST_PORTION;
        this.#loadOrbit();
        this.#loadPalette();
    }

    /** The browser has taken the card away. */
    forget() {
        this.#programs.clear();
        [this.#textures, this.#work] = [null, null];
    }

    /** So many pixels can be counted in a short time, as far as it is known. */
    get portion() {
        return this.#portion;
    }

    /** True as long as nobody has seen that the last portion is finished. */
    get isBusy() {
        return this.#work !== null;
    }

    /** The next picture is a different one. What has been measured so far says nothing about it. */
    beCareful() {
        this.#portion = Math.min(this.#portion, FIRST_PORTION);
    }

    /** Looks whether the card has finished the last portion, and learns from it how large the next one may be. */
    isFree() {
        if (!this.#work) {
            return true;
        }

        // The card may still have been busy with other work, such as the last look at the picture. That must not count, or the portions would
        // become smaller and smaller without becoming faster.
        const gl = this.#gl;
        const { begin, end, start, pixels } = this.#work;
        if (gl.clientWaitSync(end, 0, 0) === gl.TIMEOUT_EXPIRED) {
            if (gl.clientWaitSync(begin, 0, 0) === gl.TIMEOUT_EXPIRED) {
                this.#work.start = performance.now();
            }
            return false;
        }

        gl.deleteSync(begin);
        gl.deleteSync(end);
        this.#work = null;
        const time = Math.max(0.1, performance.now() - start);
        const suitable = pixels * Math.min(4, Math.max(1 / 8, PORTION_TIME / time));
        this.#portion = time < PORTION_TIME ? Math.max(this.#portion, suitable) : suitable;
        this.#portion = Math.min(LARGEST_PORTION, Math.max(SMALLEST_PORTION, this.#portion));
        return true;
    }

    /** A picture of numbers. Every device with WebGL 2 can write textures of whole numbers. */
    numbers(width, height) {
        return this.#target(this.#gl.RG32UI, width, height);
    }

    /** A picture of colours. */
    pixels(width, height) {
        return this.#target(this.#gl.RGBA8, width, height);
    }

    delete({ texture, framebuffer }) {
        this.#gl.deleteTexture(texture);
        this.#gl.deleteFramebuffer(framebuffer);
    }

    setOrbit(points) {
        this.#orbit = points;
        this.#loadOrbit();
    }

    setColours(colours) {
        this.#colours = colours;
        this.#loadPalette();
    }

    /** The program, or null as long as it is being translated, which can take a second on some computers. */
    program(shader, mustWait = false) {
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

    /**
     * Counts the next portion of a picture, beginning with row "done", and returns the number of its rows. "wanted" comes from C#, see fractal.js.
     * "columns" and "rows" is the size of the target. It can be a part of a whole picture of "width" times "height" pixels, and then "left" and
     * "bottom" say where it begins. "coarseness" says that one number counts for a square of so many pixels.
     */
    count({ program, places }, target, wanted, { width, height, left = 0, bottom = 0, pixelStep, coarseness = 1, looks = 1, columns, rows, done }) {
        const gl = this.#gl;
        const suitable = Math.max(SMALLEST_HEIGHT, Math.floor(this.#portion / (columns * looks)));
        const count = rows - done < 1.3 * suitable ? rows - done : suitable; // no tiny rest at the end

        const begin = gl.fenceSync(gl.SYNC_GPU_COMMANDS_COMPLETE, 0);
        gl.bindFramebuffer(gl.FRAMEBUFFER, target.framebuffer);
        gl.viewport(0, 0, columns, rows);
        gl.enable(gl.SCISSOR_TEST);
        gl.scissor(0, done, columns, count);
        gl.useProgram(program);
        gl.uniform2f(places.halfSize, width / 2 - left, height / 2 - bottom);
        gl.uniform1f(places.pixelStep, pixelStep);
        gl.uniform1f(places.coarseness, coarseness);
        gl.uniform1i(places.limit, wanted.limit);
        gl.uniform2f(places.juliaC, ...wanted.juliaC);
        if (wanted.rule.body) {
            gl.uniformMatrix3fv(places.camera, false, wanted.camera);
            gl.uniform1f(places.height, height * pixelStep);
            gl.uniform1f(places.power, wanted.power);
            gl.uniform1f(places.knife, wanted.knife);
            gl.uniform1i(places.looks, looks);
        } else if (wanted.rule.formula) {
            this.#placeFormula(places, wanted);
        } else {
            this.#placePlane(places, wanted);
        }
        gl.drawArrays(gl.TRIANGLES, 0, 3);
        gl.disable(gl.SCISSOR_TEST);

        this.#work = { begin, end: gl.fenceSync(gl.SYNC_GPU_COMMANDS_COMPLETE, 0), start: performance.now(), pixels: columns * count * looks };
        gl.flush();
        return count;
    }

    /**
     * Makes a program for colours ready: which numbers it reads, and what they mean. Afterwards, the caller sets the rest and draws.
     * "beyond" is the colour where there is no picture: red, green and blue from 0 to 1.
     */
    useColours({ program, places }, { target, columns, rows, atLeast }, beyond) {
        const gl = this.#gl;
        const { rows: strips, density, shift, hasBands } = this.#colours;
        gl.useProgram(program);
        gl.activeTexture(gl.TEXTURE1);
        gl.bindTexture(gl.TEXTURE_2D, this.#textures.palette);
        gl.activeTexture(gl.TEXTURE0);
        gl.bindTexture(gl.TEXTURE_2D, target.texture);
        gl.uniform1i(places.counts, 0);
        gl.uniform1i(places.palette, 1);
        gl.uniform2f(places.numbers, columns, rows);
        gl.uniform1f(places.density, density);
        gl.uniform1f(places.shift, shift);
        gl.uniform1f(places.strips, strips);
        gl.uniform1i(places.hasBands, hasBands);
        gl.uniform3f(places.inside, 0, 0, 0);
        gl.uniform1f(places.atLeast, atLeast);
        gl.uniform3f(places.beyond, ...beyond);
    }

    #placePlane(places, { centre, solutions, stepLength, fromReference }) {
        const gl = this.#gl;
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

    #placeFormula(places, wanted) {
        const gl = this.#gl;
        gl.uniform2f(places.centre, ...wanted.centre);
        gl.uniform1i(places.startsAtC, wanted.startsAtC);
        for (const name of ['start', 'a', 'b']) {
            gl.uniform2f(places[name], ...wanted[name]);
        }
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

    #target(format, width, height) {
        const gl = this.#gl;
        const texture = this.#texture(gl.NEAREST);
        gl.texStorage2D(gl.TEXTURE_2D, 1, format, width, height);
        const framebuffer = gl.createFramebuffer();
        gl.bindFramebuffer(gl.FRAMEBUFFER, framebuffer);
        gl.framebufferTexture2D(gl.FRAMEBUFFER, gl.COLOR_ATTACHMENT0, gl.TEXTURE_2D, texture, 0);
        return { texture, framebuffer };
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
}

/** The colour of the board, as the card wants it. It lies behind every picture that does not fill its frame. */
export function boardColour() {
    const text = getComputedStyle(document.documentElement).getPropertyValue('--board').trim(); // "#25282d"
    return [1, 3, 5].map(i => (parseInt(text.slice(i, i + 2), 16) || 0) / 255);
}
