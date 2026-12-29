// What a screen reader says about an experiment without being asked. The sentence of an experiment can change many times a second, while a ring is
// dragged or something moves. If it were read aloud directly, a screen reader would still be reading all versions of it long after the movement
// is over. So this waits until the sentence stays as it is, and then passes it on to one place that is read aloud (MainLayout.razor).
//
// The whole document is watched, and not each experiment: when Blazor shows another page, there are others.

const QUIET = 700; // milliseconds without a change. Longer than the pause before a key that is held down begins to repeat

let used = null; // the experiment that the visitor has used last. The others change because they have been loaded, or are finishing something
const waiting = new Map(); // sentence -> timer
const said = new WeakMap(); // sentence -> its text when it was last quiet

const textOf = sentence => sentence.innerText.replace(/\s+/g, ' ').trim(); // without what is invisible

function wait(sentence) {
    if (sentence.ariaBusy === 'true') {
        said.delete(sentence); // the end of this work is news, even if the sentence is the same as after the last one
    }
    clearTimeout(waiting.get(sentence));
    waiting.set(sentence, setTimeout(() => {
        waiting.delete(sentence);
        speak(sentence);
    }, QUIET));
}

function speak(sentence) {
    if (!sentence.isConnected || sentence.ariaBusy === 'true') {
        return; // when it is no longer busy, that is another change
    }

    const text = textOf(sentence);
    const isNew = text !== said.get(sentence);
    said.set(sentence, text);
    const voice = document.getElementById('voice');
    if (voice && isNew && used?.contains(sentence)) {
        voice.textContent = text;
    }
}

new MutationObserver(changes => {
    for (const sentence of new Set(changes.map(change => (change.target.closest ? change.target : change.target.parentElement)?.closest('.reading')))) {
        if (sentence) {
            wait(sentence);
        }
    }
}).observe(document.body, { subtree: true, childList: true, characterData: true, attributes: true, attributeFilter: ['aria-busy'] });

for (const type of ['pointerdown', 'keydown', 'input']) {
    document.addEventListener(type, event => {
        used = event.target.closest?.('[data-demo]') ?? used;
    }, { capture: true, passive: true });
}
