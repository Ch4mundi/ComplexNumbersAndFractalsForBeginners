// The address of the workbench (Interop/WorkbenchPage.cs). The recipe of the picture stands behind the #, so that the address of the page
// is always a link to this picture.

const PAUSE = 500; // milliseconds. Safari allows only a hundred changes of the address in thirty seconds

let listeners = null;
let waiting = null; // the text that has not been written yet
let timer = 0;

/** "changed" gets the text behind the # whenever somebody else than write() has changed it. */
export function begin(changed) {
    end();
    listeners = new AbortController();
    const { signal } = listeners;
    addEventListener('hashchange', () => {
        waiting = null; // the visitor's address is newer
        passOn(read());
        changed(read());
    }, { signal });
    addEventListener('pagehide', flush, { signal });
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

/** Scrolls the row around this element, and nothing else. */
export function reveal(id) {
    const element = document.getElementById(id);
    const row = element?.parentElement;
    if (row) {
        row.scrollLeft = element.offsetLeft - (row.clientWidth - element.offsetWidth) / 2;
    }
}

export function end() {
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
