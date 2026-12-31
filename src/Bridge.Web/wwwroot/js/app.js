window.bridge = {
    erTouch: () => matchMedia('(pointer: coarse)').matches,
    // Kun hvis elementet ikke allerede kan ses helt; et klæbende bord på en bred skærm bliver stående.
    scrollTil: id => {
        const e = document.getElementById(id);
        const r = e?.getBoundingClientRect();
        if (r && (r.top < 0 || r.bottom > innerHeight)) e.scrollIntoView({ block: 'start', behavior: 'smooth' });
    },
    visDialog: dialog => dialog?.showModal(),
};

// Blazor startes herfra, så en fejlet opstart kan vises i stedet for et evigt "Henter Bridge ...".
(function () {
    const visFejl = tekst => {
        const boks = document.querySelector('#app .app-loading');
        const besked = boks?.querySelector('p');
        if (!besked || boks.querySelector('button')) return;

        besked.setAttribute('role', 'alert');
        besked.textContent = tekst;

        const igen = document.createElement('button');
        igen.type = 'button';
        igen.className = 'knap knap--primaer';
        igen.textContent = 'Prøv igen';
        igen.addEventListener('click', () => location.reload());
        boks.append(igen);
    };

    // Inde i en anden sides ramme kunne siden bruges til at narre brugeren til at klikke.
    const visIRamme = () => {
        const besked = document.querySelector('#app .app-loading p');
        if (!besked) return;

        const link = document.createElement('a');
        link.href = location.href;
        link.target = '_blank';
        link.rel = 'noopener';
        link.textContent = 'Åbn Bridge';
        besked.textContent = 'Bridge virker kun i sit eget vindue. ';
        besked.append(link);
    };

    const fejlet = 'Bridge kunne ikke starte. Tjek forbindelsen til nettet, og prøv igen.';

    // Scriptet fra _framework hentes efter dette; det er der, når dokumentet er læst.
    document.addEventListener('DOMContentLoaded', async () => {
        if (typeof WebAssembly !== 'object') {
            visFejl('Din browser understøtter ikke WebAssembly, som Bridge kræver. Opdater browseren, eller brug en anden.');
            return;
        }

        if (window.top !== window.self) {
            visIRamme();
            return;
        }

        try {
            await Blazor.start();
        } catch (e) {
            console.error(e);
            visFejl(fejlet);
        }
    });
})();

// "Spring til indhold": med <base href> ville linket ellers føre til forsiden.
// Fanges før Blazors navigation, som lader et afværget klik ligge.
document.addEventListener('click', e => {
    if (!e.target.closest?.('.spring')) return;

    e.preventDefault();
    document.getElementById('indhold')?.focus({ preventScroll: true });
    scrollTo(0, 0);
}, true);

if ('serviceWorker' in navigator) navigator.serviceWorker.register('service-worker.js', { updateViaCache: 'none' });
