// Draws the pictures that no page shows, from the site's own drawings:
//
//   preview-en.jpg, preview-de.jpg                       1200 x 630, appears when somebody shares a link: the heading of the start page and its plant
//   preview-generator-en.jpg, preview-generator-de.jpg   the same for the generator, with the picture it begins with
//   icon-180.png                                         180 x 180, for the home screen of a phone: favicon.svg
//
//   node tools/pictures/make.mjs http://localhost:5490/Fractals [folder]
//
// The app has to run at this address. Without a folder, the pictures go to src/Fractals.Web/wwwroot. Make them again after a change to the
// heading of the start page, its plant, the colours of the board or the icon, and look at them before committing: the letters come from the
// fonts of this computer (Avenir Next on a Mac), and the graphics card draws the fractal.
//
// Needs Node 22 and Chrome, no packages. If Chrome is somewhere unusual, set CHROME to its full path.

import { spawn } from 'node:child_process';
import { existsSync, mkdtempSync, readFileSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { pathToFileURL } from 'node:url';

const LARGEST = 150_000; // bytes; some programs show no picture if it takes too long to load
const WIDTH = 1200, HEIGHT = 630, WORDS = 500; // pixels
const SENTENCES = { en: 'Make your own fractals', de: 'Mach deine eigenen Fraktale' };

const site = process.argv[2]?.replace(/\/$/, '');
if (!URL.canParse(site ?? '')) {
    console.error('Usage: node make.mjs <address of the running app, with its base path> [folder]');
    process.exit(1);
}

const wwwroot = new URL('../../src/Fractals.Web/wwwroot/', import.meta.url);
const folder = process.argv[3] ? pathToFileURL(process.argv[3] + '/') : wwwroot;
const profile = mkdtempSync(join(tmpdir(), 'fractal-pictures-')); // the system clears this place by itself
const chrome = spawn(findChrome(), [
    '--headless=new', '--no-first-run', '--no-default-browser-check', '--hide-scrollbars', '--force-color-profile=srgb',
    '--remote-debugging-port=0', `--user-data-dir=${profile}`, 'about:blank',
], { stdio: 'ignore' });
process.on('exit', () => chrome.kill());

const send = await connect();
await send('Emulation.setEmulatedMedia', {
    features: [{ name: 'prefers-color-scheme', value: 'light' }, { name: 'prefers-reduced-motion', value: 'reduce' }],
});

for (const language of ['en', 'de']) {
    await open(`${language}/generator`);
    await until(`document.querySelector('[data-demo=generator]')?.dataset.ready === 'true'`);
    const fractal = await photograph(WIDTH - WORDS, HEIGHT);

    await open(language);
    await compose(`[document.querySelector('h1'), document.querySelector('.hero svg')]`, 'padding: 24px 40px 0 0; align-self: end');
    await save(`preview-${language}.jpg`, WIDTH, HEIGHT);

    await compose(`[
        Object.assign(document.createElement('h1'), { textContent: ${JSON.stringify(SENTENCES[language])} }),
        Object.assign(new Image(), { src: ${JSON.stringify(fractal)} }),
    ]`, '');
    await until(`document.querySelector('img').complete`);
    await save(`preview-generator-${language}.jpg`, WIDTH, HEIGHT);
}

// A phone cuts the corners itself, so the picture fills the whole square.
const icon = readFileSync(new URL('favicon.svg', wwwroot), 'utf8').replace(' rx="7"', '');
await run(`document.body.innerHTML = ${JSON.stringify(icon)}; document.querySelector('svg').style.cssText = 'display: block; width: 180px'`);
await save('icon-180.png', 180, 180);
process.exit(0);

async function open(page) {
    await send('Emulation.setDeviceMetricsOverride', { width: WIDTH, height: HEIGHT, deviceScaleFactor: 1, mobile: false });
    await send('Page.navigate', { url: `${site}/${page}` });
    await until(`document.readyState === 'complete' && location.pathname.endsWith('/${page}') && document.fonts.status === 'loaded'`);
}

/** The picture of the generator without its rings and buttons. It fills the window, as on an iPhone, which has no full screen for pages. */
async function photograph(width, height) {
    await send('Emulation.setDeviceMetricsOverride', { width, height, deviceScaleFactor: 1, mobile: false });
    await run(`Element.prototype.requestFullscreen = undefined; document.querySelector('.tools [aria-label="Full screen"], .tools [aria-label="Vollbild"]').click()`);
    await until(`document.querySelector('.whole canvas')?.getBoundingClientRect().height === ${height}`);
    await run(`document.head.append(Object.assign(document.createElement('style'), { textContent: '.whole :is(.plane, button) { visibility: hidden !important }' }))`);
    await sleep(3000); // it is drawn finer and finer
    const { data } = await send('Page.captureScreenshot', { format: 'png' });
    return `data:image/png;base64,${data}`;
}

/** Only a heading, a drawing and the name of the site stay, on the board and with their own colours. */
async function compose(headingAndDrawing, style) {
    await run(`(() => {
        const [heading, drawing] = ${headingAndDrawing};
        const words = document.createElement('div');
        const name = document.querySelector('.site-name') ?? Object.assign(document.createElement('p'), { className: 'site-name', textContent: document.querySelector('.home').textContent });
        words.append(heading, name);
        const board = document.createElement('div');
        board.append(words, drawing);
        document.body.replaceChildren(board);
        board.className = 'board';
        board.style.cssText = 'display: grid; grid-template-columns: ${WORDS}px ${WIDTH - WORDS}px; align-items: center; width: ${WIDTH}px; height: ${HEIGHT}px; overflow: hidden';
        words.style.padding = '0 32px 0 60px';
        heading.style.fontSize = '58px';
        heading.style.lineHeight = '1.1';
        name.style.cssText = 'margin-top: 32px; font: 600 28px var(--font-ui); color: var(--chalk-soft)';
        drawing.style.cssText = 'display: block; box-sizing: border-box; width: 100%; max-height: ${HEIGHT}px; ${style}';
        scrollTo(0, 0);
    })()`);
}

/** Saves the window, as a JPEG with the best quality that is still small enough. */
async function save(name, width, height) {
    await send('Emulation.setDeviceMetricsOverride', { width, height, deviceScaleFactor: 1, mobile: false });
    await sleep(300);
    const qualities = name.endsWith('.png') ? [undefined] : [92, 88, 84, 80, 76, 72, 68, 64, 60];
    for (const quality of qualities) {
        const { data } = await send('Page.captureScreenshot', quality ? { format: 'jpeg', quality } : { format: 'png' });
        const picture = Buffer.from(data, 'base64');
        if (picture.length <= LARGEST) {
            writeFileSync(new URL(name, folder), picture);
            console.log(`${name}: ${width} x ${height}, ${Math.round(picture.length / 1000)} KB${quality ? `, quality ${quality}` : ''}`);
            return;
        }
    }
    throw new Error(`${name} is too large`);
}

async function run(expression) {
    const { result, exceptionDetails } = await send('Runtime.evaluate', { expression, returnByValue: true });
    if (exceptionDetails) {
        throw new Error(exceptionDetails.exception?.description ?? exceptionDetails.text);
    }
    return result.value;
}

async function until(condition) {
    for (const start = Date.now(); !(await run(condition)); await sleep(100)) {
        if (Date.now() - start > 20_000) {
            throw new Error(`waited in vain for ${condition}. Does the app run at ${site}?`);
        }
    }
}

/** Connects to the first tab. Returns a function that sends commands. */
async function connect() {
    let tab;
    for (const start = Date.now(); !tab; await sleep(100)) {
        if (chrome.exitCode !== null || Date.now() - start > 20_000) {
            throw new Error('Chrome does not start');
        }
        try {
            const port = readFileSync(join(profile, 'DevToolsActivePort'), 'utf8').split('\n')[0];
            tab = (await (await fetch(`http://127.0.0.1:${port}/json`)).json()).find(({ type }) => type === 'page');
        } catch {
            // not ready yet
        }
    }

    const socket = new WebSocket(tab.webSocketDebuggerUrl);
    await new Promise(resolve => socket.onopen = resolve);
    const answers = new Map();
    socket.onmessage = ({ data }) => {
        const { id, result, error } = JSON.parse(data);
        answers.get(id)?.(error ? Promise.reject(new Error(error.message)) : result);
        answers.delete(id);
    };
    let lastId = 0;
    return (method, params = {}) => new Promise(resolve => {
        answers.set(++lastId, resolve);
        socket.send(JSON.stringify({ id: lastId, method, params }));
    });
}

function findChrome() {
    const path = process.env.CHROME ?? [
        '/Applications/Google Chrome.app/Contents/MacOS/Google Chrome',
        '/usr/bin/google-chrome',
        '/usr/bin/chromium',
        'C:\\Program Files\\Google\\Chrome\\Application\\chrome.exe',
    ].find(existsSync);
    if (!path) {
        console.error('Chrome was not found. Set CHROME to its full path.');
        process.exit(1);
    }
    return path;
}

function sleep(milliseconds) {
    return new Promise(resolve => setTimeout(resolve, milliseconds));
}
