// Temaet (lys/mørk) sættes i <head>, før siden tegnes, så der ikke blinker et forkert tema.
// Valget gemmes på enheden; "enhed" følger enhedens indstilling og skifter med den.
(function () {
    const noegle = 'bridge.tema';
    const moerkEnhed = matchMedia('(prefers-color-scheme: dark)');

    const valgt = () => {
        try {
            const v = localStorage.getItem(noegle);
            return v === 'lys' || v === 'moerk' ? v : 'enhed';
        } catch {
            return 'enhed';
        }
    };

    const enhed = () => (moerkEnhed.matches ? 'moerk' : 'lys');

    const anvend = () => {
        const v = valgt();
        document.documentElement.dataset.tema = v === 'enhed' ? enhed() : v;
    };

    window.bridgeTema = {
        valgt,
        enhed,
        vaelg: v => {
            try {
                if (v === 'enhed') localStorage.removeItem(noegle);
                else localStorage.setItem(noegle, v);
            } catch {
                // Uden lager (fx privat vindue) gælder valget kun, til siden lukkes.
            }
            document.documentElement.dataset.tema = v === 'enhed' ? enhed() : v;
        },
    };

    anvend();
    moerkEnhed.addEventListener('change', anvend);
})();
