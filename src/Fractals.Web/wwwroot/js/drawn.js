// A picture that C# draws piece by piece and that the visitor can move and zoom (Interop/DrawnView.cs). C# calculates every pixel. This puts them on a
// canvas, and draws the last picture larger, smaller or moved until the next one is there.

import { Gestures } from './gestures.js';

const pictures = new Map(); // element id -> Picture

/**
 * "resized" gets the size of the picture in pixels, also at the beginning, and "seen" whether the visitor can see it. For "moved", "zoomed" and "noted"
 * see gestures.js.
 */
export function create(id, description, resized, seen, moved, zoomed, noted) {
    dispose(id);
    const element = document.getElementById(id);
    if (element) { // it is gone if the visitor left the page while this file was loading
        const picture = new Picture(element, description, { resized, seen, moved, zoomed, noted });
        pictures.set(id, picture);
        picture.begin();
    }
}

/**
 * Puts a new picture on the canvas. "pixels" has one number for each pixel, row by row from the top: red in the lowest eight bits, then green, blue, and
 * 255, or 0 for the background. It can be coarser than the canvas. "background" is a colour, or empty for the board.
 */
export function show(id, pixels, width, height, background) {
    pictures.get(id)?.show(pixels, width, height, background);
}

/** Where the last picture lies within the present view: so many times larger, and so many pixels of the canvas to the right and up. */
export function place(id, factor, right, up) {
    pictures.get(id)?.place(factor, right, up);
}

export function glide(id, factor) {
    pictures.get(id)?.gestures.glide(factor);
}

/** Ends a zoom that is still on its way, because the program goes somewhere else. */
export function stay(id) {
    pictures.get(id)?.gestures.stay();
}

export function dispose(id) {
    pictures.get(id)?.dispose();
    pictures.delete(id);
}

class Picture {
    #element;
    #canvas = document.createElement('canvas');
    #context = this.#canvas.getContext('2d');
    #last = document.createElement('canvas'); // the picture as C# has drawn it
    #image = null;
    #place = { factor: 1, right: 0, up: 0 };
    #tell;
    #frame = 0;
    #listeners = new AbortController();
    #resizeObserver;
    #sightObserver;

    constructor(element, description, tell) {
        [this.#element, this.#tell] = [element, tell];
        this.#canvas.setAttribute('role', 'img');
        this.#canvas.setAttribute('aria-label', description);
        this.#canvas.tabIndex = 0;
        this.#last.width = 0;
        element.replaceChildren(this.#canvas);
        this.gestures = new Gestures(element, this.#canvas, this.#listeners.signal, tell, () => this.#request());
        this.#resizeObserver = new ResizeObserver(() => {
            if (!element.isConnected) {
                dispose(element.id); // the page has changed
            } else {
                this.#resize();
            }
        });
        this.#sightObserver = new IntersectionObserver(entries => tell.seen(entries.at(-1).isIntersecting));
    }

    begin() {
        this.#resize(); // C# answers with place(), which has to find this picture
        this.#resizeObserver.observe(this.#canvas);
        this.#sightObserver.observe(this.#canvas);
        this.#watchResolution();
    }

    show(pixels, width, height, background) {
        if (this.#image?.width !== width || this.#image?.height !== height) {
            this.#image = new ImageData(width, height);
            [this.#last.width, this.#last.height] = [width, height];
        }
        pixels.copyTo(new Int32Array(this.#image.data.buffer));
        this.#last.getContext('2d').putImageData(this.#image, 0, 0);
        this.#element.style.background = background;
        this.#request();
    }

    place(factor, right, up) {
        this.#place = { factor, right, up };
        this.#request();
    }

    dispose() {
        this.#listeners.abort();
        this.#resizeObserver.disconnect();
        this.#sightObserver.disconnect();
        cancelAnimationFrame(this.#frame);
        this.#canvas.remove();
    }

    #request() {
        if (this.#frame === 0) {
            this.#frame = requestAnimationFrame(now => {
                this.gestures.report(now); // C# answers with place(), and this frame shows it already
                this.#frame = 0;
                this.#paint();
                if (this.gestures.isGliding) {
                    this.#request();
                }
            });
        }
    }

    #paint() {
        const [{ width, height }, { factor, right, up }] = [this.#canvas, this.#place];
        this.#context.clearRect(0, 0, width, height);
        if (this.#last.width > 0) {
            // Until there is a sharper picture, a blurred one is more pleasant than squares. A complete one is copied pixel by pixel.
            const [w, h] = [width * factor, width * factor * this.#last.height / this.#last.width];
            this.#context.imageSmoothingEnabled = w !== this.#last.width || right !== 0 || up !== 0;
            this.#context.drawImage(this.#last, (width - w) / 2 + right, (height - h) / 2 - up, w, h);
        }
    }

    /** As sharp as the screen, but not sharper than twice the pixels of the page. */
    #resize() {
        const ratio = Math.min(devicePixelRatio, 2);
        const [width, height] = [Math.round(this.#canvas.clientWidth * ratio), Math.round(this.#canvas.clientHeight * ratio)];
        if (width > 0 && height > 0 && (width !== this.#canvas.width || height !== this.#canvas.height)) {
            [this.#canvas.width, this.#canvas.height] = [width, height];
            this.#tell.resized(width, height);
            this.#paint(); // at once, or there would be a flash
        }
    }

    /** The size stays the same when the window moves to a screen with another resolution. */
    #watchResolution() {
        matchMedia(`(resolution: ${devicePixelRatio}dppx)`).addEventListener('change', () => {
            this.#resize();
            this.#watchResolution();
        }, { once: true, signal: this.#listeners.signal });
    }
}
