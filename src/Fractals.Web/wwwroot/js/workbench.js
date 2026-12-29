// The page around the workbench (Interop/WorkbenchPage.cs): its address and the full screen. The recipe of the picture stands behind the #, so
// that the address of the page is always a link to this picture.

const PAUSE = 500; // milliseconds. Safari allows only a hundred changes of the address in thirty seconds

let listeners = null;
let waiting = null; // the text that has not been written yet
let timer = 0;
let whole = null; // while a picture fills the screen: how to put everything back, and whom to tell

/** "changed" gets the text behind the # whenever somebody else than write() has changed it. "id" is the element with the picture. */
export function begin(id, changed) {
    end();
    listeners = new AbortController();
    const { signal } = listeners;
    addEventListener('hashchange', () => {
        waiting = null; // the visitor's address is newer
        passOn(read());
        changed(read());
        show(id);
    }, { signal });
    addEventListener('pagehide', flush, { signal });
    addEventListener('keydown', event => {
        if (event.key === 'Enter' && event.target.enterKeyHint === 'done') {
            event.target.blur(); // the keyboard of a phone disappears, and the picture can be seen
        }
    }, { signal });
    passOn(read());
}

export function read() {
    return location.hash.slice(1);
}

/** The address follows at most twice per second. It replaces the old one: "back" leaves the page and does not take back every change. */
export function write(text) {
    waiting = text;
    passOn(text);
    if (timer === 0) {
        flush();
        timer = setTimeout(() => {
            timer = 0;
            if (waiting !== null) {
                write(waiting);
            }
        }, PAUSE);
    }
}

/** Whoever opens a picture with a link further down on the page wants to see it, and to go on there with the keyboard. */
function show(id) {
    const element = document.getElementById(id);
    if (element && element.getBoundingClientRect().top < 0) {
        element.scrollIntoView({ behavior: matchMedia('(prefers-reduced-motion: reduce)').matches ? 'instant' : 'smooth' });
        element.focus({ preventScroll: true });
    }
}

/** Scrolls the row around this element, and nothing else. */
export function reveal(id) {
    const element = document.getElementById(id);
    const row = element?.parentElement;
    if (row) {
        row.scrollLeft = element.offsetLeft - (row.clientWidth - element.offsetWidth) / 2;
    }
}

/**
 * Lets an element fill the screen, or at least the window: an iPhone gives the whole screen only to films. "left" is called when that is over,
 * no matter by which way. The element gets its new size from its class.
 */
export function enlarge(id, left) {
    const element = document.getElementById(id);
    if (!element || whole) {
        return;
    }

    const room = element.parentElement;
    room.style.minHeight = `${room.getBoundingClientRect().height}px`; // so that the page does not move meanwhile
    const others = [];
    for (let inside = element; inside !== document.body; inside = inside.parentElement) {
        for (const other of inside.parentElement.children) {
            if (other !== inside && !other.inert) {
                other.inert = true; // nobody can see it, so neither the Tab key nor a screen reader may reach it
                others.push(other);
            }
        }
    }

    const listener = new AbortController();
    const { signal } = listener;
    whole = {
        putBack() {
            whole = null;
            listener.abort();
            room.style.minHeight = '';
            others.forEach(other => { other.inert = false; });
            document.documentElement.classList.remove('has-whole');
        },
        left,
    };
    document.documentElement.classList.add('has-whole');
    document.addEventListener('fullscreenchange', () => {
        if (!document.fullscreenElement) {
            leave();
        }
    }, { signal });
    document.addEventListener('keydown', event => {
        if (event.key === 'Escape') {
            reduce();
        }
    }, { signal });
    element.requestFullscreen?.({ navigationUI: 'hide' }).catch(() => {}); // the window is large enough
}

/** The way back from enlarge(). */
export function reduce() {
    if (document.fullscreenElement) {
        document.exitFullscreen().catch(leave);
    } else {
        leave();
    }
}

function leave() {
    if (whole) {
        const { putBack, left } = whole;
        putBack();
        left();
    }
}

/** Types something into a text field where its cursor is, as if it had come from the keyboard. */
export function type(id, text) {
    const field = document.getElementById(id);
    if (field) {
        field.focus({ preventScroll: true });
        field.setRangeText(text, field.selectionStart, field.selectionEnd, 'end');
        field.dispatchEvent(new Event('input', { bubbles: true }));
    }
}

export function end() {
    whole?.putBack(); // the visitor has gone "back" in full screen
    listeners?.abort();
    listeners = null;
    clearTimeout(timer);
    timer = 0;
    waiting = null;
}

function flush() {
    if (waiting !== null && waiting !== read()) {
        // Not only "#...", which would belong to the <base> of the page.
        history.replaceState(history.state, '', `${location.pathname}${location.search}#${waiting}`);
    }
    waiting = null;
}

/** In the other language, the visitor sees the same picture. */
function passOn(text) {
    const link = document.querySelector('header a.language');
    if (link) {
        link.hash = text;
    }
}
