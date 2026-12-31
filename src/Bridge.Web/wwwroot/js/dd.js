// Løfter omkring double dummy-workerne. Flere regner på hver sin fordeling.
// Højst fire: hver har sin egen kopi af motoren, og telefoner har begrænset hukommelse.
const antal = Math.max(1, Math.min(4, (navigator.hardwareConcurrency || 2) - 1));
let workere = [];
let naeste = 0;
const venter = new Map();
// Hver worker får én opgave ad gangen, så det, brugeren venter på, kan komme foran baggrunden.
const koe = [];
const baggrundskoe = [];

function stop(besked) {
    for (const { worker } of workere) worker.terminate();
    workere = [];
    koe.length = 0;
    baggrundskoe.length = 0;
    for (const { nej } of venter.values()) nej(new Error(besked));
    venter.clear();
}

function start() {
    const post = { worker: new Worker(new URL('../dds/worker.js', import.meta.url)), travl: false };
    post.worker.onmessage = ({ data }) => {
        if (data.doed) return stop(data.fejl);
        const kald = venter.get(data.id);
        if (!kald) return;
        venter.delete(data.id);
        post.travl = false;
        if (data.fejl) kald.nej(new Error(data.fejl));
        else kald.ok(data.svar);
        fordel();
    };
    post.worker.onerror = () => stop('Double dummy-motoren kunne ikke startes.');
    workere.push(post);
    return post;
}

function fordel() {
    while (koe.length || baggrundskoe.length) {
        const post = workere.find(w => !w.travl) ?? (workere.length < antal ? start() : null);
        if (!post) return;
        post.travl = true;
        post.worker.postMessage(koe.shift() ?? baggrundskoe.shift());
    }
}

// Når workeren ikke svarer: næste kald starter en ny.
export function genstart() {
    stop('Double dummy-motoren svarede ikke.');
}

export function kald(besked, baggrund) {
    const id = ++naeste;
    return new Promise((ok, nej) => {
        venter.set(id, { ok, nej });
        (baggrund ? baggrundskoe : koe).push({ ...besked, id });
        fordel();
    });
}
