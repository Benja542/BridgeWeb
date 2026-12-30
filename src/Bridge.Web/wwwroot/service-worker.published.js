// Gør den udgivne app brugbar uden net: alt hentes ved installationen.
// Efter en ny udgivelse tages den i brug, næste gang appen åbnes.
self.importScripts('./service-worker-assets.js');
self.addEventListener('install', event => event.waitUntil(installer()));
self.addEventListener('activate', event => event.waitUntil(ryd()));
self.addEventListener('fetch', event => event.respondWith(hent(event)));

const praefiks = 'bridge-';
const cacheNavn = `${praefiks}${self.assetsManifest.version}`;
const medtag = [/\.dll$/, /\.pdb$/, /\.wasm$/, /\.html$/, /\.js$/, /\.json$/, /\.css$/, /\.png$/, /\.svg$/, /\.dat$/, /\.webmanifest$/, /\.txt$/];
const udelad = [/^service-worker\.js$/];
const adresser = self.assetsManifest.assets.map(a => new URL(a.url, self.location.href).href);

async function installer() {
    const filer = self.assetsManifest.assets
        .filter(a => medtag.some(m => m.test(a.url)) && !udelad.some(m => m.test(a.url)))
        .map(a => new Request(a.url, { integrity: a.hash, cache: 'no-cache' }));
    await (await caches.open(cacheNavn)).addAll(filer);
}

async function ryd() {
    const navne = await caches.keys();
    await Promise.all(navne.filter(n => n.startsWith(praefiks) && n !== cacheNavn).map(n => caches.delete(n)));
}

async function hent(event) {
    if (event.request.method === 'GET') {
        // Alle sidenavigationer (også /?spil=123) får index.html.
        const side = event.request.mode === 'navigate' && !adresser.includes(event.request.url);
        const fundet = await (await caches.open(cacheNavn)).match(side ? 'index.html' : event.request);
        // Cloudflare omdirigerer /index.html til /, og browseren afviser et omdirigeret svar
        // ved sidenavigation. Et nyt Response-objekt fjerner omdirigeringsmærket.
        if (fundet) return fundet.redirected ? new Response(fundet.body, fundet) : fundet;
    }
    return fetch(event.request);
}
