// A picture that becomes a file (Interop/PictureFile.cs). It is put together on a canvas that nobody sees: by C# row by row, or by the graphics card in
// tiles (tiles.js). Nothing of it ever leaves the device, unless the visitor passes it on.

import { open } from './sharing.js';

const TIME_FOR_SAVING = 60_000; // ms. The browser still reads the file after the click, and does not say when it has finished

const files = new Map(); // id -> { canvas, context, picture }

/** Returns false if the browser has no room for a picture of this size. */
export function begin(id, width, height) {
    end(id);
    const canvas = document.createElement('canvas');
    [canvas.width, canvas.height] = [width, height];
    const context = canvas.getContext('2d');
    if (!context) {
        return false;
    }

    files.set(id, { canvas, context, picture: null });
    return true;
}

/** The size in pixels. */
export function sizeOf(id) {
    const { width, height } = files.get(id).canvas;
    return { width, height };
}

/** Puts a part into the picture. It is gone if the visitor has stopped in the meantime. */
export function putImage(id, image, left, top) {
    files.get(id)?.context.putImageData(image, left, top);
}

/** Some complete rows from C#. "pixels" has one number for each pixel: red in the lowest eight bits, then green, blue, and 255, or 0 for nothing. */
export function putRows(id, pixels, width, top) {
    const image = new ImageData(width, pixels.length / width);
    pixels.copyTo(new Int32Array(image.data.buffer));
    putImage(id, image, 0, top);
}

/** The colours of some pixels, for tests: red, green, blue and opacity of each. */
export function read(id, columns, rows) {
    const { context } = files.get(id);
    return Array.from(columns).flatMap((column, i) => [...context.getImageData(column, rows[i], 1, 1).data]);
}

/**
 * Makes the PNG. "background" is the colour behind it, the name of a colour of the page such as "--board", or empty if there is none. Returns the number
 * of its bytes, or 0 if the browser cannot do it.
 */
export async function finish(id, background) {
    const file = files.get(id);
    const { canvas, context } = file;
    if (background) {
        context.globalCompositeOperation = 'destination-over';
        context.fillStyle = background.startsWith('--') ? getComputedStyle(document.documentElement).getPropertyValue(background).trim() : background;
        context.fillRect(0, 0, canvas.width, canvas.height);
    }

    file.picture = await new Promise(resolve => canvas.toBlob(resolve, 'image/png'));
    [canvas.width, canvas.height] = [0, 0]; // that was the largest part of the memory
    return file.picture?.size ?? 0;
}

/** Saves the PNG, as if the visitor had clicked on a link to it. */
export function save(id, name) {
    const link = document.createElement('a');
    link.href = URL.createObjectURL(files.get(id).picture);
    link.download = name;
    link.click();
    setTimeout(() => URL.revokeObjectURL(link.href), TIME_FOR_SAVING);
}

/** Opens the share menu with the PNG. Returns false if the browser does not. */
export function share(id, name) {
    return open({ files: [new File([files.get(id).picture], name, { type: 'image/png' })] });
}

export function end(id) {
    const file = files.get(id);
    if (file) {
        [file.canvas.width, file.canvas.height] = [0, 0];
        files.delete(id);
    }
}
