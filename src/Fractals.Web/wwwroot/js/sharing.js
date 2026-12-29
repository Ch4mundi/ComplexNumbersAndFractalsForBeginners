// The clipboard and the share menu of the device (Interop/Sharing.cs).

/** True on a device for fingers with a share menu that takes pictures. There, it is the way to the photos. */
export function hasMenuForPictures() {
    return matchMedia('(pointer: coarse)').matches && navigator.canShare?.({ files: [new File([], 'picture.png', { type: 'image/png' })] }) === true;
}

export function hasMenuForLinks() {
    return typeof navigator.share === 'function';
}

/** Copies the text of a field. Returns false if the browser does not allow it. Then the text is marked, and the visitor can copy it. */
export async function copy(id) {
    const field = document.getElementById(id);
    try {
        await navigator.clipboard.writeText(field.value);
        return true;
    } catch {
        field.focus();
        field.select();
        return false;
    }
}

export function shareLink(url) {
    return open({ title: document.title, url });
}

/** Opens the share menu. Browsers only do that right after a click. Closing it again is not a failure. */
export async function open(what) {
    try {
        await navigator.share(what);
        return true;
    } catch (error) {
        return error.name === 'AbortError';
    }
}
