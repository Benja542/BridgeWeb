// Kører DDS uden for brugerfladens tråd. Én besked ind giver ét svar ud.
importScripts('bridge_dd.js');

const klar = BridgeDD().then(M => ({ M, kort: M._malloc(64), stik: M._malloc(32), tabel: M._malloc(80), ud: M._malloc(256) }));

function skriv(M, adresse, tal) {
    M.HEAP32.set(tal, adresse >> 2);
}

function tjek(kode) {
    if (kode !== 1) throw new Error('DDS-fejl ' + kode);
}

function udfoer({ M, kort, stik, tabel, ud }, b) {
    const laes = antal => Array.from(M.HEAP32.subarray(ud >> 2, (ud >> 2) + antal));

    switch (b.op) {
        case 'loes':
            skriv(M, kort, b.kort);
            skriv(M, stik, b.stik);
            tjek(M._dd_solve(b.trumf, b.foerst, stik, b.stik.length / 2, kort, ud));
            return laes(1 + 3 * M.HEAP32[ud >> 2]);

        case 'stik': {
            // opgaver: (trumf, spilfører) parvis; svaret er spilførerens stik for hver.
            skriv(M, kort, b.kort);
            const svar = [];
            for (let i = 0; i < b.opgaver.length; i += 2) {
                const n = M._dd_tricks(b.opgaver[i], b.opgaver[i + 1], kort);
                if (n < 0) throw new Error('DDS-fejl ' + n);
                svar.push(n);
            }
            return svar;
        }

        case 'tabel':
            skriv(M, kort, b.kort);
            tjek(M._dd_table(kort, ud));
            return laes(20);

        case 'par':
            skriv(M, tabel, b.tabel);
            tjek(M._dd_par(tabel, b.giver, b.zone, ud));
            return laes(2 + 5 * M.HEAP32[(ud >> 2) + 1]);

        default:
            throw new Error('Ukendt kald ' + b.op);
    }
}

onmessage = async ({ data }) => {
    let modul;
    try {
        modul = await klar;
        postMessage({ id: data.id, svar: udfoer(modul, data) });
    } catch (e) {
        // doed: motoren blev ikke hentet eller er gået ned, så workeren skal kasseres.
        postMessage({ id: data.id, fejl: String(e), doed: !modul || e instanceof WebAssembly.RuntimeError });
    }
};
