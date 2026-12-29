// Lets a long calculation go on while nobody can see the page (Interop/Turn.cs).
//
// Between two portions of its work, a page has to give the browser a turn. The usual way is a timer, but in a hidden tab, browsers
// let timers run only about once per second. A message that the page sends to itself arrives at once, also there.

const { port1: inbox, port2: outbox } = new MessageChannel();

/** "goOn" is called once for each message of send(), as soon as the browser has done everything that was waiting before it. */
export function listen(goOn) {
    inbox.onmessage = () => goOn();
}

export function send() {
    outbox.postMessage(null);
}

/** The same for JavaScript: waits for so many milliseconds, but in a hidden tab only until the browser has done everything else. */
export function pause(time) {
    return new Promise(resolve => {
        if (document.hidden) {
            const { port1, port2 } = new MessageChannel();
            port1.onmessage = () => {
                port1.close();
                resolve();
            };
            port2.postMessage(null);
        } else {
            setTimeout(resolve, time);
        }
    });
}

/** True if nobody can see the page: it is in another tab, or the window is minimized or covered. */
export function isHidden() {
    return document.hidden;
}
