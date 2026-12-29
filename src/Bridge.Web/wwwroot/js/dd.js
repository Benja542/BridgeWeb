// Løfter omkring double dummy-workeren.
let worker = null;
let naeste = 0;
const venter = new Map();

function stop(besked) {
    worker?.terminate();
    worker = null;
    for (const { nej } of venter.values()) nej(new Error(besked));
    venter.clear();
}

function start() {
    worker = new Worker(new URL('../dds/worker.js', import.meta.url));
    worker.onmessage = ({ data }) => {
        if (data.doed) return stop(data.fejl);
        const kald = venter.get(data.id);
        if (!kald) return;
        venter.delete(data.id);
        if (data.fejl) kald.nej(new Error(data.fejl));
        else kald.ok(data.svar);
    };
    worker.onerror = () => stop('Double dummy-motoren kunne ikke startes.');
}

// Når workeren ikke svarer: næste kald starter en ny.
export function genstart() {
    stop('Double dummy-motoren svarede ikke.');
}

export function kald(besked) {
    if (!worker) start();
    const id = ++naeste;
    return new Promise((ok, nej) => {
        venter.set(id, { ok, nej });
        worker.postMessage({ ...besked, id });
    });
}
