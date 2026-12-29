// For whoever uses the keyboard. What the Tab key reaches is always to be seen as a whole.
//
// Rings and pictures also obey the keys, but nobody can see that. So whoever reaches one of them with the Tab key gets a line that says which keys,
// until they have been used once. With the mouse or a finger, it never appears.
//
// The sentences are in MainLayout.razor, in the language of the page.

const SHOWN = 6000; // milliseconds
const MOVING = new Set(['ArrowRight', 'ArrowLeft', 'ArrowUp', 'ArrowDown']);

const hint = document.createElement('p');
hint.className = 'hint';

const known = new Set(); // "ring" or "picture"
let timer = 0;
let isTab = false; // whether the last key was the Tab key

const kindOf = element => element.matches('.plane-handle') ? 'ring' : element.matches('[data-demo] .fractal canvas') ? 'picture' : null;

function show(element, kind) {
    const sentence = document.getElementById('keys')?.dataset[kind];
    if (!sentence) {
        return;
    }

    const around = element.parentElement;
    hint.textContent = sentence;
    hint.classList.remove('up');
    around.querySelector('canvas').after(hint); // below the rings, or it would cover one
    const ring = element.getBoundingClientRect();
    hint.classList.toggle('up', kind === 'ring' && ring.bottom > hint.getBoundingClientRect().top);

    const voice = document.getElementById('voice');
    if (voice) {
        voice.textContent = sentence;
    }
    clearTimeout(timer);
    timer = setTimeout(hide, SHOWN);
}

function hide() {
    clearTimeout(timer);
    hint.remove();
}

document.addEventListener('focusin', ({ target }) => {
    if (!target.matches(':focus-visible')) {
        return;
    }

    // Firefox is content when a part of it can be seen, and the rest may be behind the picture that stays at the upper edge.
    // The style sheets say how far away from there it has to be. Only for the Tab key: after the full view, the page stays where it was.
    if (isTab && target.matches(':is(.pinned, .bench) :is(button, input, select, a, .plane-handle)')) {
        target.scrollIntoView({ block: 'nearest', inline: 'nearest', behavior: 'instant' });
    }

    const kind = kindOf(target);
    if (kind && !known.has(kind)) {
        show(target, kind);
    }
});

document.addEventListener('focusout', hide);

document.addEventListener('keydown', ({ key }) => {
    isTab = key === 'Tab';
}, true); // before anybody else hears of the key and moves on

document.addEventListener('keydown', ({ key, target }) => {
    const kind = kindOf(target);
    if (kind && MOVING.has(key)) {
        known.add(kind);
        hide();
    }
});
