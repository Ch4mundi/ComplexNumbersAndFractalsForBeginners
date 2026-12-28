// What the visitor does with a picture that can be moved and zoomed: mouse, wheel, trackpad, fingers and keys. Everything is collected and reported once
// per frame, all in pixels of the picture. Used by fractal.js and drawn.js.

const ZOOM_PER_WHEEL_PIXEL = 0.0022;
const ZOOM_PER_PINCH_PIXEL = 0.011; // a trackpad reports two fingers as a wheel with the Ctrl key, in much smaller steps
const FASTEST_ZOOM = 3; // per frame
const KEY_MOVE = 0.1; // of the width
const GLIDE_TIME = 260; // ms for a zoom with a button
const NOTE_PAUSE = 1000; // ms until the same explanation is given again

export class Gestures {
    #canvas;
    #around;
    #tell;
    #request;
    #drag = [0, 0]; // what the visitor has done since the last report
    #zoom = { factor: 1, x: 0, y: 0 };
    #gliding = null;
    #isActive = false; // clicked, so the wheel belongs to the picture
    #lastNote = 0;

    /**
     * "tell" has the functions of C#: "moved" gets how far the visitor has dragged the picture to the right and down, "zoomed" a factor and the place
     * that should stay where it is, and "noted" "wheel" or "finger" if the visitor tries something that needs an explanation, or "home" for the key 0.
     * "request" asks for a frame, in which "report" has to be called.
     */
    constructor(element, canvas, signal, tell, request) {
        [this.#canvas, this.#tell, this.#request] = [canvas, tell, request];
        this.#around = element.parentElement; // with whatever lies on the picture, for example a ring to drag
        this.#listen(signal);
    }

    /** True while the picture still moves after a button or a key. */
    get isGliding() {
        return this.#gliding !== null;
    }

    glide(factor, x = this.#canvas.width / 2, y = this.#canvas.height / 2) {
        const rest = Math.log(factor) + (this.#gliding?.rest ?? 0);
        const isShort = matchMedia('(prefers-reduced-motion: reduce)').matches;
        this.#gliding = { rest, x, y, end: performance.now() + (isShort ? 0 : GLIDE_TIME), last: performance.now() };
        this.#request();
    }

    /** Ends a zoom that is still on its way. */
    stay() {
        this.#gliding = null;
    }

    report(now) {
        const [right, down] = this.#drag;
        if (right !== 0 || down !== 0) {
            this.#drag = [0, 0];
            this.#tell.moved(right, down);
        }
        if (this.#gliding) {
            // The same share of what is left in the same time, and all of it at the end.
            const { rest, x, y, end, last } = this.#gliding;
            const step = now >= end ? rest : rest * Math.min(1, Math.max(0, 2 * (now - last) / (end - last)));
            this.#gliding = now >= end ? null : { rest: rest - step, x, y, end, last: now };
            this.#zoomBy(Math.exp(step), x, y);
        }
        const { factor, x, y } = this.#zoom;
        if (factor !== 1) {
            this.#zoom = { factor: 1, x, y };
            this.#tell.zoomed(Math.min(FASTEST_ZOOM, Math.max(1 / FASTEST_ZOOM, factor)), x, y);
        }
    }

    #zoomBy(factor, x, y) {
        this.#zoom = { factor: this.#zoom.factor * factor, x, y };
        this.#request();
    }

    #moveBy(right, down) {
        this.#drag = [this.#drag[0] + right, this.#drag[1] + down];
        this.#request();
    }

    #explain(what) {
        const now = performance.now();
        if (now - this.#lastNote > NOTE_PAUSE) {
            this.#lastNote = now;
            this.#tell.noted(what);
        }
    }

    /** Where something happened, in pixels of the picture. */
    #placeOf({ clientX, clientY }) {
        const { left, top, width } = this.#canvas.getBoundingClientRect();
        const ratio = this.#canvas.width / width;
        return [(clientX - left) * ratio, (clientY - top) * ratio];
    }

    /** Two pictures can lie at the same place, and only one of them can be seen. */
    get #isHidden() {
        return this.#canvas.clientWidth === 0;
    }

    /** In full screen, there is no page to scroll. Then one finger is enough, and the wheel always zooms. */
    get #isAlone() {
        return this.#around.closest('.whole') !== null;
    }

    #listen(signal) {
        const canvas = this.#canvas;
        const on = (type, listener, more = {}) => canvas.addEventListener(type, listener, { signal, ...more });

        // The mouse drags. Fingers are below: with one finger the visitor scrolls the page.
        let held = null;
        on('pointerdown', event => {
            if (event.button === 0 && event.pointerType !== 'touch') {
                this.#isActive = true;
                canvas.setPointerCapture(event.pointerId);
                canvas.classList.add('held');
                held = this.#placeOf(event);
                this.#gliding = null;
            }
        });
        on('pointermove', event => {
            if (held) {
                const place = this.#placeOf(event);
                this.#moveBy(place[0] - held[0], place[1] - held[1]);
                held = place;
            }
        });
        on('lostpointercapture', () => {
            held = null;
            canvas.classList.remove('held');
        });
        on('dblclick', event => this.glide(2, ...this.#placeOf(event)));

        // The wheel scrolls the page until the picture has been clicked, and again after the page has been scrolled elsewhere.
        let isOver = false;
        const around = this.#around;
        around.addEventListener('pointerenter', () => { isOver = true; }, { signal });
        around.addEventListener('pointerleave', () => { isOver = false; }, { signal });
        window.addEventListener('scroll', () => { this.#isActive &&= isOver; }, { signal, passive: true });
        around.addEventListener('wheel', event => {
            if (this.#isHidden) {
                return;
            }
            if (!this.#isActive && !event.ctrlKey && !this.#isAlone) {
                this.#explain('wheel');
                return;
            }
            event.preventDefault();
            this.#gliding = null;
            const pixels = event.deltaY * [1, 16, canvas.clientHeight][event.deltaMode];
            this.#zoomBy(Math.exp(-pixels * (event.ctrlKey ? ZOOM_PER_PINCH_PIXEL : ZOOM_PER_WHEEL_PIXEL)), ...this.#placeOf(event));
        }, { signal, passive: false });

        // Two fingers move and zoom. The point between them stays between them.
        let fingers = null;
        const grip = touches => {
            const [[ax, ay], [bx, by]] = [this.#placeOf(touches[0]), this.#placeOf(touches[touches.length - 1])];
            return { x: (ax + bx) / 2, y: (ay + by) / 2, distance: Math.max(1, Math.hypot(bx - ax, by - ay)) };
        };
        const canGrip = ({ touches }) => touches.length === 2 || (touches.length === 1 && this.#isAlone);
        on('touchstart', event => {
            fingers = canGrip(event) ? grip(event.touches) : null;
            if (fingers) {
                event.preventDefault(); // otherwise the browser zooms the page
                this.#gliding = null;
            }
        }, { passive: false });
        on('touchmove', event => {
            if (!fingers) {
                this.#explain('finger');
                return;
            }
            if (event.cancelable) {
                event.preventDefault();
            }
            const now = grip(event.touches);
            this.#moveBy(now.x - fingers.x, now.y - fingers.y);
            this.#zoomBy(now.distance / fingers.distance, now.x, now.y);
            fingers = now;
        }, { passive: false });
        for (const type of ['touchend', 'touchcancel']) {
            on(type, event => { fingers = canGrip(event) ? grip(event.touches) : null; });
        }

        on('keydown', event => {
            if (event.ctrlKey || event.altKey || event.metaKey) {
                return; // belongs to the browser
            }
            const step = canvas.width * KEY_MOVE;
            const action = {
                ArrowRight: () => this.#moveBy(-step, 0),
                ArrowLeft: () => this.#moveBy(step, 0),
                ArrowUp: () => this.#moveBy(0, step),
                ArrowDown: () => this.#moveBy(0, -step),
                '+': () => this.glide(2),
                '=': () => this.glide(2), // the same key without Shift
                '-': () => this.glide(1 / 2),
                0: () => this.#tell.noted('home'),
            }[event.key];
            if (action) {
                event.preventDefault();
                action();
            }
        });
    }
}
