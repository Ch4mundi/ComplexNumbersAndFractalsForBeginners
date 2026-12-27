// A picture that grows while C# counts hits (Interop/CloudView.cs). C# calculates every pixel. This only puts them on a canvas, and says how
// many there is room for and whether the visitor can see them.

const clouds = new Map(); // element id -> Cloud

/** "changed" is called whenever the size of the picture is another one, or when it comes into sight or disappears. */
export function create(id, description, mostPixels, changed) {
    dispose(id);
    const element = document.getElementById(id);
    if (element) { // it is gone if the visitor left the page while this file was loading
        clouds.set(id, new Cloud(element, description, mostPixels, changed));
    }
}

/** Width and height of the picture in pixels, or null if it is gone. */
export function size(id) {
    return clouds.get(id)?.size ?? null;
}

export function isInSight(id) {
    return clouds.get(id)?.isInSight ?? false;
}

/** "pixels" has one number for each pixel, row by row from the top: red in the lowest eight bits, then green, blue and 255. */
export function show(id, pixels, width, height) {
    clouds.get(id)?.show(pixels, width, height);
}

/** Draws the picture larger or smaller than it is, and moves it by a share of its width and height to the right and up. */
export function move(id, factor, right, up) {
    clouds.get(id)?.move(factor, right, up);
}

export function dispose(id) {
    clouds.get(id)?.dispose();
    clouds.delete(id);
}

class Cloud {
    isInSight = false;

    #canvas = document.createElement('canvas');
    #context = this.#canvas.getContext('2d');
    #image = null;
    #mostPixels;
    #resizeObserver;
    #sightObserver;

    constructor(element, description, mostPixels, changed) {
        this.#mostPixels = mostPixels;
        this.#canvas.setAttribute('role', 'img');
        this.#canvas.setAttribute('aria-label', description);
        element.prepend(this.#canvas);
        this.size = this.#room();
        this.#resizeObserver = new ResizeObserver(() => {
            const [width, height] = this.#room();
            if (width > 0 && height > 0 && (width !== this.size[0] || height !== this.size[1])) {
                this.size = [width, height];
                changed();
            }
        });
        this.#resizeObserver.observe(this.#canvas);
        this.#sightObserver = new IntersectionObserver(entries => {
            this.isInSight = entries.at(-1).isIntersecting;
            changed();
        });
        this.#sightObserver.observe(this.#canvas);
    }

    show(pixels, width, height) {
        if (this.#image?.width !== width || this.#image?.height !== height) {
            this.#image = new ImageData(width, height);
            [this.#canvas.width, this.#canvas.height] = [width, height];
        }
        pixels.copyTo(new Int32Array(this.#image.data.buffer));
        this.#context.putImageData(this.#image, 0, 0);
    }

    move(factor, right, up) {
        this.#canvas.style.transform = factor === 1 && right === 0 && up === 0 ? '' : `translate(${100 * right}%, ${-100 * up}%) scale(${factor})`;
    }

    dispose() {
        this.#resizeObserver.disconnect();
        this.#sightObserver.disconnect();
        this.#canvas.remove();
    }

    // As sharp as the screen, but not more pixels than C# can count and colour while the picture grows.
    #room() {
        const { clientWidth: width, clientHeight: height } = this.#canvas;
        const sharpness = Math.min(devicePixelRatio, 2, Math.sqrt(this.#mostPixels / Math.max(1, width * height)));
        return [Math.round(width * sharpness), Math.round(height * sharpness)];
    }
}
