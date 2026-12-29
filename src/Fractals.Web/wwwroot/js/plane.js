// The plane of numbers: a grid, and on it arrows, paths, shapes, angles, dots and names on a canvas. The handles that a visitor
// can move are elements of their own above it: so the Tab key reaches each of them, a screen reader can say its name and place,
// and a finger that touches the canvas beside them scrolls the page. C# calculates everything (Interop/Plane.cs). Only here are
// places in the plane turned into pixels and back.

import { multiples, numberWriter, roundStep } from './scale.js';

const THIN_LINE = 1;
const AXIS_LINE = 1.5;
const ARROW_LINE = 3;
const FAINT_LINE = 2;
const FAINT_DASHES = [6, 5];
const HEAD_LENGTH = 14;
const HEAD_WIDTH = 0.42; // half of it, compared with its length
const DOT_RADIUS = 5;
const GOAL_RADIUS = 13;
const MARK = 6; // half the length of the marks on a number line
const BELOW_LINE = 17; // where its numbers begin, so that no ring on the line crosses them

const ANGLE_LINE = 2;
const ANGLE_HEAD = 8;

const NAME_SIZE = 17;
const NUMBER_SIZE = 13;
const NAME_DISTANCE = 16; // from the point of an arrow. That is just outside the ring of a handle
const DOT_NAME_DISTANCE = 9;
const ANGLE_NAME_FARTHEST = 110;
const EDGE = 4; // so far names and numbers stay away from the edge
const NAME_BORDER = 9; // wide enough to close the gaps between "z", "+" and "w", where a line would look like a minus sign
const NUMBER_BORDER = 4;
const PATH_BORDER = 3; // the dark edge of a path on a picture, on both sides together
const STEEP = 0.4; // an arrow with less than this share of its length to the side is close to the upright axis

// Whole numbers get lines if these are between so many pixels apart. Otherwise other round steps are used.
const NARROW_GRID = 28;
const WIDE_GRID = 170;
const NUMBER_ROOM = 44;

const FARTHEST = 1e6; // pixels. The canvas cannot draw lines to places that are much farther away

const planes = new Map(); // element id -> Plane

/**
 * The part from xMin to xMax and from yMin to yMax is always visible, and usually there is more to see on two sides. If the plane "isMovable",
 * handles may lie outside of it.
 */
export function create(id, description, locale, xMin, yMin, xMax, yMax, grid, isMovable) {
    dispose(id);
    const element = document.getElementById(id);
    if (element) { // it is gone if the visitor left the page while this file was loading
        planes.set(id, new Plane(element, { description, locale, xMin, yMin, xMax, yMax, grid, isMovable }));
    }
}

export function updateArrow(id, name, fromX, fromY, toX, toY, colour, label, isFaint) {
    planes.get(id)?.set(name, { kind: 'arrow', from: [fromX, fromY], to: [toX, toY], colour, label, isFaint });
}

/** "points" are x, y, x, y, ... */
export function updatePath(id, name, points, colour, hasLine, hasDots, thickness) {
    planes.get(id)?.set(name, { kind: 'path', points: points.slice(), colour, hasLine, hasDots, thickness });
}

/** "points" as above, for each point the number of its colour, and the width of a dot, in pixels or in the plane. */
export function updateDots(id, name, points, kinds, colours, size, isInPlane) {
    planes.get(id)?.set(name, { kind: 'dots', points: points.slice(), kinds: kinds.slice(), colours, colour: colours[0], size, isInPlane });
}

export function updateShape(id, name, corners, colour) {
    planes.get(id)?.set(name, { kind: 'shape', points: corners.slice(), colour });
}

/** "from" and "to" are in radians, against the clock. "radius" is in pixels. */
export function updateAngle(id, name, x, y, from, to, radius, colour, label) {
    planes.get(id)?.set(name, { kind: 'angle', at: [x, y], from, to, radius, colour, label });
}

export function updateLabel(id, name, x, y, label, colour, hasDot, isBelow) {
    planes.get(id)?.set(name, { kind: 'label', at: [x, y], label, colour, hasDot, isBelow });
}

export function updateGoal(id, name, x, y, label, colour, isReached) {
    planes.get(id)?.set(name, { kind: 'goal', at: [x, y], label, colour, isReached });
}

export function remove(id, name) {
    planes.get(id)?.remove(name);
}

/** Another part that is always visible. */
export function show(id, xMin, yMin, xMax, yMax) {
    planes.get(id)?.show({ xMin, yMin, xMax, yMax });
}

/** "plane" for the grid with both axes, "line" for the number line alone, or "none". */
export function showGrid(id, grid) {
    planes.get(id)?.showGrid(grid);
}

export function showUnitCircle(id, isShown) {
    planes.get(id)?.showUnitCircle(isShown);
}

/**
 * "kind" is what a screen reader calls this kind of control, if it is something else than a slider. "drag" gets the place where
 * the visitor would like to have the handle, "step" the number of steps to the right and up. Both decide by themselves where it
 * goes, and then call moveHandle.
 */
export function addHandle(id, name, kind, colour, drag, step) {
    planes.get(id)?.addHandle(name, kind, colour, drag, step);
}

export function moveHandle(id, name, x, y, text) {
    planes.get(id)?.moveHandle(name, x, y, text);
}

export function removeHandle(id, name) {
    planes.get(id)?.removeHandle(name);
}

/** The part that can be seen now: xMin, yMin, xMax, yMax. */
export function visible(id) {
    return planes.get(id)?.visible() ?? [];
}

/** True if everything can be found on the canvas, in its colour and where it should be. For tests. */
export function isDrawn(id) {
    return planes.get(id)?.isDrawn() ?? false;
}

export function dispose(id) {
    planes.get(id)?.dispose();
    planes.delete(id);
}

class Plane {
    #element;
    #options;
    #items = new Map(); // name -> what C# has sent, in the order in which it is drawn
    #handles = new Map(); // name -> { element, at, wanted, drag }
    #hasUnitCircle = false;
    #canvas = document.createElement('canvas');
    #context = this.#canvas.getContext('2d');
    #layer = document.createElement('canvas'); // for many dots
    #dots = null; // its pixels
    #colours = new Map(); // CSS variable -> value. Reading it from the page is slow
    #frame = 0; // the number of the next frame if one has been requested, and BUSY while it is made
    #resizeObserver;
    #listeners = new AbortController();

    static #BUSY = -1;

    constructor(element, options) {
        this.#element = element;
        this.#options = options;
        this.#canvas.setAttribute('role', 'img');
        this.#canvas.setAttribute('aria-label', options.description);
        element.replaceChildren(this.#canvas);

        matchMedia('(prefers-color-scheme: dark)').addEventListener('change', () => {
            this.#colours.clear();
            this.#request();
        }, { signal: this.#listeners.signal });

        this.#resizeObserver = new ResizeObserver(() => {
            if (element.isConnected) {
                this.#bringHandlesBack();
                this.#makeFrame(); // at once, or the old picture would be stretched for a moment
            } else {
                dispose(element.id); // the page has changed
            }
        });
        this.#resizeObserver.observe(this.#canvas);
        this.#watchResolution();
    }

    set(name, item) {
        this.#items.set(name, item);
        this.#request();
    }

    remove(name) {
        this.#items.delete(name);
        this.#request();
    }

    show(area) {
        Object.assign(this.#options, area);
        this.#request();
    }

    showGrid(grid) {
        this.#options.grid = grid;
        this.#request();
    }

    showUnitCircle(isShown) {
        this.#hasUnitCircle = isShown;
        this.#request();
    }

    addHandle(name, kind, colour, drag, step) {
        this.#handles.get(name)?.element.remove();
        const element = document.createElement('div');
        element.className = 'plane-handle';
        element.tabIndex = 0;
        element.style.setProperty('--handle', `var(${colour})`);
        element.setAttribute('role', 'slider');
        element.setAttribute('aria-label', name);
        if (kind) {
            element.setAttribute('aria-roledescription', kind);
        }
        const handle = { element, at: [0, 0], wanted: null, drag };
        this.#handles.set(name, handle);
        this.#listenToPointer(handle);
        element.addEventListener('keydown', event => {
            const steps = stepsOf(event);
            if (steps) {
                event.preventDefault(); // the page would scroll
                step(...steps);
            }
        });
        this.#element.append(element);
    }

    moveHandle(name, x, y, text) {
        const handle = this.#handles.get(name);
        if (handle) {
            handle.at = [x, y];
            // A slider must have a number, but has room for only one. The text says both, and is what is read aloud.
            handle.element.setAttribute('aria-valuenow', x.toFixed(2));
            handle.element.setAttribute('aria-valuemin', Math.min(this.#options.xMin, x).toFixed(2));
            handle.element.setAttribute('aria-valuemax', Math.max(this.#options.xMax, x).toFixed(2));
            handle.element.setAttribute('aria-valuetext', text);
            this.#request();
        }
    }

    removeHandle(name) {
        this.#handles.get(name)?.element.remove();
        this.#handles.delete(name);
    }

    visible() {
        const { width, height, scale, left, top } = this.#layout();
        const { xMin, yMin, xMax, yMax } = this.#options;
        return scale > 0 ? [-left / scale, (top - height) / scale, (width - left) / scale, top / scale] : [xMin, yMin, xMax, yMax];
    }

    /** Looks where the items should be: a name has the same colour as its arrow, and a mirrored picture has all colours. */
    isDrawn() {
        this.#draw(); // in a hidden tab there are no frames
        const { width, height } = this.#canvas;
        if (width === 0 || height === 0 || this.#items.size === 0) {
            return false;
        }

        const pixels = this.#context.getImageData(0, 0, width, height).data;
        const { scale, left, top } = this.#layout();
        const hasColourAt = ([x, y], colour) => {
            const column = Math.floor((left + x * scale) * devicePixelRatio);
            const row = Math.floor((top - y * scale) * devicePixelRatio);
            const first = 4 * (row * width + column);
            return column >= 0 && column < width && row >= 0 && row < height
                && colour.every((value, channel) => Math.abs(pixels[first + channel] - value) < 12);
        };
        return [...this.#items.values()].every(item => {
            const colour = this.#channels(item.colour);
            const places = placesOn(item, scale);
            return places.length === 0 || places.some(place => hasColourAt(place, colour)); // others may lie above some of them
        });
    }

    dispose() {
        cancelAnimationFrame(this.#frame);
        this.#frame = Plane.#BUSY; // nothing will be drawn any more
        this.#resizeObserver.disconnect();
        this.#listeners.abort();
        this.#items.clear();
        this.#handles.clear();
        this.#element.replaceChildren();
    }

    #listenToPointer(handle) {
        const { element } = handle;
        let grip = null; // the finger or mouse that holds the handle, and how far from the middle it does so

        const place = event => {
            const { left, top } = this.#element.getBoundingClientRect();
            return [event.clientX - left, event.clientY - top];
        };
        element.addEventListener('pointerdown', event => {
            if (event.button === 0 && !grip) {
                const { scale, left, top } = this.#layout();
                const [x, y] = place(event);
                grip = { pointer: event.pointerId, x: x - (left + handle.at[0] * scale), y: y - (top - handle.at[1] * scale) };
                element.setPointerCapture(event.pointerId);
                element.classList.add('held');
            }
        });
        element.addEventListener('pointermove', event => {
            if (event.pointerId === grip?.pointer) {
                const { scale, left, top } = this.#layout();
                const [x, y] = place(event);
                handle.wanted = [(x - grip.x - left) / scale, (top - (y - grip.y)) / scale];
                this.#request();
            }
        });
        // Comes after pointerup and pointercancel, and whenever something else takes the pointer away.
        element.addEventListener('lostpointercapture', event => {
            if (event.pointerId === grip?.pointer) {
                grip = null;
                element.classList.remove('held');
            }
        });
    }

    /** The size stays the same when the window moves to a screen with another resolution, but the picture would be blurred. */
    #watchResolution() {
        matchMedia(`(resolution: ${devicePixelRatio}dppx)`).addEventListener('change', () => {
            this.#request();
            this.#watchResolution();
        }, { once: true, signal: this.#listeners.signal });
    }

    /** After the window has become smaller, a handle could be outside, where nobody can reach it. */
    #bringHandlesBack() {
        if (this.#options.isMovable) {
            return;
        }

        const [xMin, yMin, xMax, yMax] = this.visible();
        for (const handle of this.#handles.values()) {
            const [x, y] = handle.at;
            if (x < xMin || x > xMax || y < yMin || y > yMax) {
                handle.wanted ??= [x, y]; // C# knows the edge
            }
        }
    }

    #request() {
        if (this.#frame === 0) {
            this.#frame = requestAnimationFrame(() => this.#makeFrame());
        }
    }

    /** First C# hears where the handles should go, and draws whatever depends on them. Then all of it appears together. */
    #makeFrame() {
        if (this.#frame === Plane.#BUSY) {
            return;
        }

        cancelAnimationFrame(this.#frame);
        this.#frame = Plane.#BUSY;
        try {
            for (const handle of this.#handles.values()) {
                if (handle.wanted) {
                    const wanted = handle.wanted;
                    handle.wanted = null;
                    handle.drag(...wanted);
                }
            }
        } finally {
            if (this.#element.contains(this.#canvas)) { // C# may have disposed it
                this.#frame = 0;
                this.#draw();
            }
        }
    }

    /** The value of a CSS variable. A colour such as "#ffc043" is its own value. */
    #css(variable) {
        if (variable.startsWith('#')) {
            return variable;
        }
        let value = this.#colours.get(variable);
        if (value === undefined) {
            value = getComputedStyle(this.#element).getPropertyValue(variable).trim();
            this.#colours.set(variable, value);
        }
        return value;
    }

    /** Red, green and blue of a CSS variable. */
    #channels(variable) {
        this.#context.fillStyle = this.#css(variable);
        return [1, 3, 5].map(i => parseInt(this.#context.fillStyle.slice(i, i + 2), 16)); // from "#ffc043"
    }

    /** One step to the right is as long as one step up. "left" and "top" are the place of the number 0. */
    #layout() {
        const { clientWidth: width, clientHeight: height } = this.#canvas;
        const { xMin, yMin, xMax, yMax } = this.#options;
        const scale = Math.min(width / (xMax - xMin), height / (yMax - yMin));
        return { width, height, scale, left: width / 2 - (xMin + xMax) / 2 * scale, top: height / 2 + (yMin + yMax) / 2 * scale };
    }

    #draw() {
        const layout = this.#layout();
        const { width, height, scale, left, top } = layout;
        if (width === 0 || height === 0) {
            return;
        }

        // One canvas pixel for each pixel of the screen. The drawing itself uses CSS pixels.
        const ratio = devicePixelRatio;
        const [columns, rows] = [Math.round(width * ratio), Math.round(height * ratio)];
        if (this.#canvas.width !== columns || this.#canvas.height !== rows) {
            [this.#canvas.width, this.#canvas.height] = [columns, rows];
        }
        const context = this.#context;
        context.setTransform(ratio, 0, 0, ratio, 0, 0);
        context.clearRect(0, 0, width, height);
        context.lineCap = context.lineJoin = 'round';

        const place = ([x, y]) => {
            const [toRight, down] = [left + x * scale, top - y * scale];
            const farthest = Math.max(Math.abs(toRight), Math.abs(down));
            return farthest > FARTHEST ? [toRight * FARTHEST / farthest, down * FARTHEST / farthest] : [toRight, down];
        };
        this.#drawGrid(layout);
        for (const item of this.#items.values()) {
            this.#drawItem(item, place);
        }
        // Names last, so that no line crosses them.
        for (const item of this.#items.values()) {
            this.#drawName(item, place, layout);
        }
        for (const { element, at } of this.#handles.values()) {
            const [x, y] = place(at);
            element.style.transform = `translate(${x}px, ${y}px)`;
        }
    }

    #drawGrid({ width, height, scale, left, top }) {
        const context = this.#context;
        const step = scale >= NARROW_GRID && scale <= WIDE_GRID ? 1 : roundStep(NARROW_GRID * 1.4 / scale);
        const numberStep = step * [1, 2, 5, 10].find(factor => factor * step * scale >= NUMBER_ROOM);
        const columns = multiples(step, -left / scale, (width - left) / scale);
        const { grid, locale } = this.#options;
        if (grid === 'none') {
            return;
        }
        const isLine = grid === 'line';
        const rows = isLine ? [] : multiples(step, (top - height) / scale, top / scale);
        const sharp = position => Math.floor(position) + 0.5; // the middle of a pixel, not its edge
        const upright = x => this.#line([sharp(left + x * scale), 0], [sharp(left + x * scale), height]);
        const level = y => this.#line([0, sharp(top - y * scale)], [width, sharp(top - y * scale)]);

        if (!isLine) {
            this.#pen('--board-grid', THIN_LINE);
            columns.forEach(upright);
            rows.forEach(level);
        }
        this.#pen('--chalk-soft', AXIS_LINE);
        context.globalAlpha = 0.7;
        if (isLine) {
            columns.map(x => sharp(left + x * scale)).forEach(x => this.#line([x, top - MARK], [x, top + MARK]));
        } else {
            upright(0);
        }
        level(0);
        if (this.#hasUnitCircle) {
            context.beginPath();
            context.arc(left, top, scale, 0, 2 * Math.PI);
            context.stroke();
        }
        context.globalAlpha = 1;

        // The numbers stand beside the axes, or at the edge if an axis is outside. They leave out what would be cut off.
        const write = numberWriter(step, locale);
        this.#setFont(NUMBER_SIZE, 500);
        const isNumbered = value => Math.abs(value / numberStep - Math.round(value / numberStep)) < 1e-6;
        const below = Math.min(Math.max(top + (isLine ? BELOW_LINE : 5), EDGE), height - NUMBER_SIZE - EDGE);
        context.textBaseline = 'top';
        for (const x of columns.filter(isNumbered)) {
            const text = write(x);
            const half = context.measureText(text).width / 2;
            const centre = x === 0 && !isLine ? left - half - 6 : left + x * scale; // the upright axis would cross the 0
            if (centre - half > EDGE && centre + half < width - EDGE) {
                this.#write(text, centre - half, below, '--chalk-soft');
            }
        }
        context.textBaseline = 'middle';
        for (const y of rows.filter(isNumbered)) {
            const text = y === 0 ? '' : Math.abs(y) === 1 ? `${y < 0 ? '\u2212' : ''}i` : `${write(y)}i`;
            const room = context.measureText(text).width;
            const centre = top - y * scale;
            if (centre > NUMBER_SIZE && centre < height - NUMBER_SIZE) {
                this.#write(text, Math.min(Math.max(left - 7 - room, EDGE), width - room - EDGE), centre, '--chalk-soft');
            }
        }
    }

    #drawItem(item, place) {
        switch (item.kind) {
            case 'arrow': this.#drawArrow(item, place); break;
            case 'path': this.#drawPath(item, place); break;
            case 'dots': this.#drawDots(item); break;
            case 'shape': this.#drawShape(item, place); break;
            case 'angle': this.#drawAngle(item, place); break;
            case 'goal': this.#drawGoal(item, place); break;
            case 'label':
                if (item.hasDot) {
                    this.#dot(place(item.at), DOT_RADIUS, item.colour);
                }
                break;
        }
    }

    #drawArrow({ from, to, colour, isFaint }, place) {
        const [start, end] = [place(from), place(to)];
        const length = Math.hypot(end[0] - start[0], end[1] - start[1]);
        const thickness = isFaint ? FAINT_LINE : ARROW_LINE;
        if (length < thickness) {
            this.#dot(end, thickness, colour); // the number 0 is an arrow without a length
            return;
        }

        const head = Math.min(HEAD_LENGTH * (isFaint ? 0.75 : 1), length * 0.6);
        const [right, down] = [(end[0] - start[0]) / length, (end[1] - start[1]) / length];
        this.#pen(colour, thickness, isFaint ? FAINT_DASHES : []);
        this.#line(start, [end[0] - right * head * 0.9, end[1] - down * head * 0.9]);
        this.#head(end, right, down, head, colour);
    }

    #drawPath({ points, colour, hasLine, hasDots, thickness }, place) {
        if (hasLine && ['above', 'colourful'].some(name => this.#element.classList.contains(name))) {
            // On a picture, all colours can lie below. A dark edge keeps the path visible.
            this.#pen('--board', thickness + PATH_BORDER);
            this.#trace(points, place);
            this.#context.stroke();
        }
        if (hasLine) {
            this.#pen(colour, thickness);
            this.#trace(points, place);
            this.#context.stroke();
        }
        if (hasDots) {
            for (let i = 0; i < points.length; i += 2) {
                this.#dot(place([points[i], points[i + 1]]), thickness * 1.5, colour);
            }
        }
    }

    /** Leads the pen through all points. The first one only sets the start. */
    #trace(points, place) {
        this.#context.beginPath();
        for (let i = 0; i < points.length; i += 2) {
            const [x, y] = place([points[i], points[i + 1]]);
            this.#context.lineTo(x, y);
        }
    }

    /** Sets the pixels one by one. For tens of thousands of dots, circles on the canvas would be far too slow. */
    #drawDots({ points, kinds, colours, size, isInPlane }) {
        if (kinds.length === 0) {
            return;
        }
        const { width: columns, height: rows } = this.#canvas;
        const { scale, left, top } = this.#layout();
        if (this.#dots?.width !== columns || this.#dots?.height !== rows) {
            this.#dots = this.#context.createImageData(columns, rows);
        }
        const pixels = new Uint32Array(this.#dots.data.buffer);
        pixels.fill(0);
        const inks = colours.map(colour => new Uint32Array(new Uint8ClampedArray([...this.#channels(colour), 255]).buffer)[0]);
        const side = isInPlane ? Math.ceil(size * scale * devicePixelRatio) : Math.max(1, Math.round(size * devicePixelRatio)); // no gaps in a mosaic
        for (let i = 0; i < kinds.length; i++) {
            const x = Math.round((left + points[2 * i] * scale) * devicePixelRatio - side / 2);
            const y = Math.round((top - points[2 * i + 1] * scale) * devicePixelRatio - side / 2);
            if (x >= 0 && y >= 0 && x + side <= columns && y + side <= rows) {
                const ink = inks[kinds[i]];
                for (let row = y * columns; row < (y + side) * columns; row += columns) {
                    pixels.fill(ink, row + x, row + x + side);
                }
            }
        }
        // Pixels can only replace what is on a canvas. A second one can be laid over the first.
        this.#layer.width = columns; // also clears it
        this.#layer.height = rows;
        this.#layer.getContext('2d').putImageData(this.#dots, 0, 0);
        this.#context.save();
        this.#context.setTransform(1, 0, 0, 1, 0, 0);
        this.#context.drawImage(this.#layer, 0, 0);
        this.#context.restore();
    }

    #drawShape({ points, colour }, place) {
        const context = this.#context;
        this.#pen(colour, ANGLE_LINE);
        this.#trace(points, place);
        context.closePath();
        context.fillStyle = this.#css(colour);
        context.globalAlpha = 0.22;
        context.fill();
        context.globalAlpha = 1;
        context.stroke();
    }

    #drawAngle({ at, from, to, radius, colour }, place) {
        const context = this.#context;
        const centre = place(at);
        const turn = Math.min(Math.abs(to - from), 2 * Math.PI) * Math.sign(to - from);
        const head = Math.abs(turn) * radius > 2 * ANGLE_HEAD ? ANGLE_HEAD : 0;
        const end = from + turn - Math.sign(turn) * head * 0.8 / radius;
        this.#pen(colour, ANGLE_LINE);
        context.beginPath();
        context.arc(...centre, radius, -from, -end, turn > 0); // the canvas counts with the clock
        context.stroke();
        if (head) {
            // It lies on a circle, so its direction is that in its middle, not that at its point.
            const direction = from + turn - Math.sign(turn) * head / 2 / radius;
            const tip = [centre[0] + radius * Math.cos(from + turn), centre[1] - radius * Math.sin(from + turn)];
            this.#head(tip, -Math.sin(direction) * Math.sign(turn), -Math.cos(direction) * Math.sign(turn), head, colour);
        }
    }

    #drawGoal({ at, colour, isReached }, place) {
        const context = this.#context;
        this.#pen(colour, ANGLE_LINE);
        context.beginPath();
        context.arc(...place(at), GOAL_RADIUS, 0, 2 * Math.PI);
        if (isReached) {
            context.fillStyle = this.#css(colour);
            context.globalAlpha = 0.4;
            context.fill();
            context.globalAlpha = 1;
        }
        context.stroke();
    }

    #drawName({ kind, label, from, to, at, radius, colour, hasDot, isBelow }, place, { width, height }) {
        if (!label) {
            return;
        }

        const context = this.#context;
        this.#setFont(NAME_SIZE, 600);
        context.textBaseline = 'middle';
        const [halfWidth, halfHeight] = [context.measureText(label).width / 2, NAME_SIZE * 0.55];

        // From where the name is pushed away, how far and into which direction.
        let point, distance, right, down;
        if (kind === 'arrow') {
            const start = place(from);
            point = place(to);
            const length = Math.hypot(point[0] - start[0], point[1] - start[1]);
            [right, down] = length > 1 ? [(point[0] - start[0]) / length, (point[1] - start[1]) / length] : [0.7, -0.7];
            distance = NAME_DISTANCE;
        } else if (kind === 'angle') {
            point = place(at);
            [right, down] = [Math.cos((from + to) / 2), -Math.sin((from + to) / 2)];
            // In a small angle the name has to go farther out, to where there is room for it between the two sides.
            const half = Math.min(Math.abs(to - from), Math.PI) / 2;
            const room = (Math.abs(right) * halfHeight + Math.abs(down) * halfWidth + EDGE) / Math.tan(half);
            distance = Math.max(radius + EDGE, Math.min(room, ANGLE_NAME_FARTHEST));
        } else if (kind === 'goal') {
            point = place(at);
            [right, down, distance] = [0, -1, GOAL_RADIUS + EDGE];
        } else {
            point = place(at);
            [right, down] = hasDot ? [0.7, isBelow ? 0.7 : -0.7] : [0, 0];
            const hasRing = [...this.#handles.values()].some(handle => handle.at[0] === at[0] && handle.at[1] === at[1]);
            distance = hasRing ? NAME_DISTANCE : DOT_NAME_DISTANCE;
        }

        // The box around the name touches a circle around the point.
        const push = distance + Math.abs(right) * halfWidth + Math.abs(down) * halfHeight;
        // The numbers of the upright axis are on its left. The steeper an arrow is, the more its name gives way to them.
        const aside = kind === 'arrow' && this.#options.grid === 'plane' ? Math.max(0, 1 - Math.abs(right) / STEEP) * (halfWidth + EDGE + NAME_BORDER / 2) : 0;
        const keep = (value, half, size) => Math.min(Math.max(value, half + EDGE), size - half - EDGE);
        const isFar = point[0] < 0 || point[0] > width || point[1] < 0 || point[1] > height;
        if (!isFar || kind !== 'arrow') {
            this.#write(label, keep(point[0] + right * push + aside, halfWidth, width) - halfWidth, keep(point[1] + down * push, halfHeight, height), colour, kind === 'arrow' ? NAME_BORDER : NUMBER_BORDER);
        }
    }

    #setFont(size, weight) {
        this.#context.font = `${weight} ${size}px ${this.#css('--font-ui')}`;
    }

    /** Text with a dark edge, so that it can be read on top of lines. */
    #write(text, x, y, colour, border = NUMBER_BORDER) {
        this.#pen('--board', border);
        this.#context.strokeText(text, x, y);
        this.#context.fillStyle = this.#css(colour);
        this.#context.fillText(text, x, y);
    }

    #pen(colour, thickness, dashes = []) {
        this.#context.strokeStyle = this.#css(colour);
        this.#context.lineWidth = thickness;
        this.#context.setLineDash(dashes);
    }

    #line(from, to) {
        this.#context.beginPath();
        this.#context.moveTo(...from);
        this.#context.lineTo(...to);
        this.#context.stroke();
    }

    #dot([x, y], radius, colour) {
        this.#context.fillStyle = this.#css(colour);
        this.#context.beginPath();
        this.#context.arc(x, y, radius, 0, 2 * Math.PI);
        this.#context.fill();
    }

    /** The point of an arrow. It ends exactly at the given place. */
    #head([x, y], right, down, length, colour) {
        const context = this.#context;
        const [backX, backY] = [x - right * length, y - down * length];
        const side = length * HEAD_WIDTH;
        context.fillStyle = this.#css(colour);
        context.beginPath();
        context.moveTo(x, y);
        context.lineTo(backX - down * side, backY + right * side);
        context.lineTo(backX + down * side, backY - right * side);
        context.fill();
    }
}

/** Some places in the plane that have the colour of the item, unless something else lies above them. */
function placesOn({ kind, from, to, points, kinds, at, radius, hasDot }, scale) {
    const between = ([x1, y1], [x2, y2]) => [0.2, 0.35, 0.5, 0.65, 0.8].map(share => [x1 + share * (x2 - x1), y1 + share * (y2 - y1)]);
    switch (kind) {
        case 'arrow': return between(from, to);
        case 'path': return Array.from({ length: points.length / 2 }, (_, i) => [points[2 * i], points[2 * i + 1]]);
        case 'dots': return Array.from(kinds, (kind, i) => kind === 0 ? [points[2 * i], points[2 * i + 1]] : null).filter(Boolean);
        case 'shape': return between(points.slice(0, 2), points.slice(2, 4));
        case 'angle': return [0.2, 0.4, 0.5, 0.6].map(share => from + share * (to - from))
            .map(angle => [at[0] + radius / scale * Math.cos(angle), at[1] + radius / scale * Math.sin(angle)]);
        case 'goal': return [0.1, 0.35, 0.6, 0.85].map(share => share * 2 * Math.PI)
            .map(angle => [at[0] + GOAL_RADIUS / scale * Math.cos(angle), at[1] + GOAL_RADIUS / scale * Math.sin(angle)]);
        default: return hasDot ? [at] : [];
    }
}

/** How many steps to the right and up a key means. As usual for areas, Page Up and Page Down go far up and down, Home and End far to the side. */
function stepsOf({ key, shiftKey, ctrlKey, altKey, metaKey }) {
    if (ctrlKey || altKey || metaKey) {
        return null; // belongs to the browser
    }

    const count = shiftKey ? 10 : 1;
    return {
        ArrowRight: [count, 0],
        ArrowLeft: [-count, 0],
        ArrowUp: [0, count],
        ArrowDown: [0, -count],
        PageUp: [0, 10],
        PageDown: [0, -10],
        End: [10, 0],
        Home: [-10, 0],
    }[key] ?? null;
}
