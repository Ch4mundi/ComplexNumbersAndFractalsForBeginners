// A picture for a file, drawn by the graphics card. It can have more pixels than any screen, and more than the card could hold at once. So it is drawn
// in tiles, one after the other, and each of them goes into the file (file.js) as soon as it is finished.
//
// It has the same functions as the picture on the page (fractal.js), so C# does not have to know the difference. But it has a drawing on the card of its
// own: the visitor can go on playing meanwhile.

import { boardColour, Card } from './card.js';
import { putImage, sizeOf } from './file.js';
import { countShader, fileShader, LOOKS } from './shaders.js';
import { pause } from './turn.js';

const TILE = 512; // pixels of the file from one side to the other

export class Tiles {
    #id;
    #gl;
    #card;
    #finer;
    #isTransparent;
    #progressed;
    #wanted = null;
    #isGone = false;
    #isLost = false;

    constructor(id, gl, finer, isTransparent, progressed) {
        [this.#id, this.#gl, this.#finer, this.#isTransparent, this.#progressed] = [id, gl, finer, isTransparent, progressed];
        this.#card = new Card(gl);
        gl.canvas.addEventListener('webglcontextlost', () => { this.#isLost = true; });
    }

    /** C# answers with show() and paint(). */
    begin(resized) {
        const { width, height } = sizeOf(this.#id);
        resized(width, height);
    }

    show(wanted) {
        this.#wanted = wanted;
    }

    setOrbit(points) {
        this.#card.setOrbit(points);
    }

    paint(colours) {
        this.#card.setColours(colours);
    }

    /** There is no movement that could end. */
    stay() {
    }

    /** Draws everything. Fulfilled when the last tile is in the file, or when somebody has stopped it. Fails if the browser takes the card away. */
    async finished() {
        const { width, height } = sizeOf(this.#id);
        const isBody = Boolean(this.#wanted.rule.body);
        const [finer, looks] = isBody ? [1, LOOKS] : [this.#finer, 1]; // a body has its looks in the first program
        const [count, colour] = [await this.#translated(countShader(this.#wanted.rule)), await this.#translated(fileShader(isBody, finer, this.#isTransparent))];
        if (this.#isGone) {
            return;
        }

        const [numbers, pixels] = [this.#card.numbers(finer * TILE, finer * TILE), this.#card.pixels(TILE, TILE)];

        let ready = 0;
        for (let top = 0; top < height; top += TILE) {
            for (let left = 0; left < width; left += TILE) {
                const [tileWidth, tileHeight] = [Math.min(TILE, width - left), Math.min(TILE, height - top)];
                const [columns, rows] = [finer * tileWidth, finer * tileHeight];
                for (let done = 0; done < rows;) {
                    done += this.#card.count(count, numbers, this.#wanted, {
                        width: finer * width, height: finer * height, left: finer * left, bottom: finer * (height - top - tileHeight), // the card counts from below
                        pixelStep: this.#wanted.pixelStep / finer, looks, columns, rows, done,
                    });
                    await this.#free();
                    if (this.#isGone) {
                        return;
                    }
                    this.#progressed((ready + done * tileWidth / finer) / (width * height));
                }

                ready += tileWidth * tileHeight;
                putImage(this.#id, this.#develop(colour, { target: numbers, columns, rows, atLeast: this.#wanted.atLeast }, pixels, tileWidth, tileHeight), left, top);
            }
        }
    }

    dispose() {
        this.#isGone = true;
        this.#card.forget();
        this.#gl.getExtension('WEBGL_lose_context')?.loseContext(); // browsers allow only a few, and free them late
    }

    #develop(colour, tile, pixels, width, height) {
        const gl = this.#gl;
        gl.bindFramebuffer(gl.FRAMEBUFFER, pixels.framebuffer);
        gl.viewport(0, 0, width, height);
        this.#card.useColours(colour, tile, boardColour());
        gl.uniform1f(colour.places.rows, height);
        gl.drawArrays(gl.TRIANGLES, 0, 3);
        const image = new ImageData(width, height);
        gl.readPixels(0, 0, width, height, gl.RGBA, gl.UNSIGNED_BYTE, new Uint8Array(image.data.buffer));
        return image;
    }

    async #translated(shader) {
        let program;
        while (!(program = this.#card.program(shader))) {
            await this.#pause(10);
        }
        return program;
    }

    async #free() {
        do {
            await this.#pause(1);
        } while (!this.#isGone && !this.#card.isFree());
    }

    async #pause(time) {
        await pause(time);
        if (this.#isLost && !this.#isGone) {
            throw new Error('The browser needs the graphics card for something else.');
        }
    }
}
