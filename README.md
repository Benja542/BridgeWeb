# Bridge

Blazor WebAssembly-app der melder bridge efter **dansk standard med femfarve
spar og firfarve hjerter**. Den giver et spil, melder alle fire hænder færdigt
med en begrundelse for hver melding — og lader dig øve dine egne meldinger mod
systemet.

## Kom i gang

Kræver [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

```bash
dotnet run --project src/Bridge.Web     # appen på http://localhost:5244
dotnet test                             # 474 tests
```

## Brugerfladen

**Spil** (forsiden) er et helt parti: du er syd, melder, spiller kortene og får
analysen:

- Tryk på en melding i meldeforløbet for at se, hvad den betyder, også under
  kortspillet. Begrundelsen, som bygger på hånden, vises kun for dine egne
  meldinger, indtil spillet er slut. For alle meldinger står desuden, hvad de
  viser set fra bordet: point og farvelængder over hænder, der kunne have meldt
  sådan (*Øst har indtil nu vist: 11–15 point, 5+ ♥*). For dine egne står, hvad
  makker forstår.
- *Hvad de andre har vist* under bordet samler det samme for de skjulte hænder
  og tilføjer renoncer, der er vist i spillet.
- *Kunne du have taget flere stik?* Jeres stik mod double dummy, de af dine
  kort der kostede stik, hvad der var bedst, og *Spil om herfra*. Hvert fejlkort
  regnes også i procent over fordelinger, der passer til meldingerne: var det
  det bedste kort ved bordet, og kostede det kun på grund af kortenes placering?
- *Fortryd* under kortspillet går tilbage til dit seneste valg: før dit sidste
  kort, eller dér hvor du lod computeren spille resten. *Stop* tager over igen,
  mens computeren spiller. Computerens meldinger og kort kommer med små,
  varierende pauser.
- *Gennemspilning:* når spillet er slut, bliver bordet til en afspiller. Gå kort
  for kort eller stik for stik gennem *Jeres spil* eller *Optimalt spil*, hvor
  alle fire spiller det bedste kort double dummy, fra start eller fra et af
  fejlkortene (*Se bedste spil herfra*). *Spil selv herfra* spiller videre fra
  stillingen på bordet. Under bordet står, hvor mange stik spilføreren får med
  hvert af de kort, den næste spiller kan lægge.
- *Udspillet* forklares under bordet: hvad kortet normalt viser efter
  udspilsreglerne (top af sekvens, fjerdehøjeste, makkers farve …), og om
  udspilleren har fulgt dem. Under spillet ser forklaringen kun på udspillerens
  hånd, hvis det er din egen; i gennemspilningen nævner den holdingen og
  reglernes kort.
- Øst og vest står som i et bridgediagram: én linje pr. farve, renonce som —.
- *Endte I i den rigtige kontrakt?* Jeres kontrakt mod systemets, par for den
  faktiske fordeling og P(hjem) og E[score] over 100 tilfældige Ø/V-fordelinger
  (N/S fast, evt. kun dem der passer til Ø/V's meldinger). Forskellen til den
  bedste kontrakt vurderes mod ± 2 standardfejl.

Modparten (Ø/V) spiller som standard *Perfekt*: ser alle kort og spiller altid
det bedste kort double dummy. Under *Indstillinger* kan den sættes til
*Realistisk*, så den ligesom makker kun ser sine egne kort og bordet.
Din makker ser ikke de skjulte hænder: han trækker op til 30 fordelinger, der
passer til meldingerne og spillet indtil nu, løser dem double dummy og vælger
kortet med den bedste gennemsnitlige score. Mellem lige gode kort markeres der
på makkers udspil: **lavt opfordrer, højt afviser**. Siden kan lægges på hjemmeskærmen og virker uden net.

Under *Indstillinger* vælges tema: *Som enheden* (standard; følger telefonens
eller computerens lyse/mørke tema), *Lys* eller *Mørk*, og modspil (*Perfekt*
eller *Realistisk*). Valgene gemmes på enheden.

**Bordet** starter tomt. Tryk *Giv kort*, så blandes et spil, fordeles på nord,
øst, syd og vest, og systemet melder hele forløbet igennem. Under meldeskemaet
står begrundelsen for hver enkelt melding.

**Træning** sætter dig i syd. Systemet melder de tre andre hænder, og hver
gang turen er din vælger du selv en melding i skemaet. Bagefter får du at vide
om den passer med systemet, og hvad systemet ellers ville have meldt og hvorfor.
Din egen melding bliver stående — også når den afviger — så du kan se hvor den
fører hen. Tryk på en melding i meldeforløbet for at se, hvad den betyder. Når meldingerne er slut, kan du spille kontrakten (med samme bord,
Fortryd og gennemspilning som på *Spil*) eller se alle fire hænder. Der tælles
rigtige undervejs.

- *Emne* vælger, hvad du øver: åbning, svar på UT-åbning, svar på farveåbning,
  åbners genmelding, svarers genmelding, indmelding, konkurrence eller slem.
  Spillet bliver givet, så din første melding hører til emnet. Statistikken
  føres pr. emne.
- Spil, hvor du meldte forkert, kommer i en fejlbank og vender tilbage efter 0,
  1, 3 og 7 dage (*Øv fejl*), indtil du har meldt dem rigtigt hver gang.
- Under dommen står, hvad makker forstår af dine meldinger. Hele forløbet med
  begrundelser, som afslører de andres hænder, er foldet sammen, indtil spillet
  er slut.

**Udspil** er en udspilsquiz: du er syd og skal spille ud mod modpartens
kontrakt. Udspillet vurderes over fordelinger, der passer til meldingerne: hvor
ofte det sætter kontrakten og hvor mange stik forsvaret får i snit, mod de bedste
udspil og mod double dummy med de rigtige hænder. Andelen af gode udspil gemmes.

**Simulering** viser en gemt simulering af 100.000 spil med grafer over
slutkontrakternes trin og trumffarve, doblinger, åbningsmeldinger,
slutkontrakter, honnørpoint og antal meldinger pr. spil. Du kan køre en ny
simulering selv; den starter først, når du har bekræftet det i et vindue, kører
i bidder med fremgang, så siden ikke fryser, og kan stoppes undervejs.

Den gemte simulering ligger i `src/Bridge.Web/wwwroot/data/simulering.json`.
Lav den igen, når meldesystemet er ændret (ca. 10 sekunder, altid de samme spil):

```bash
dotnet run --project tools/GemSimulering -c Release
```

**Meldelogik** beskriver hele systemet.

## Struktur

| Projekt | Indhold |
| --- | --- |
| `src/Bridge.Core` | Kort, meldeforløb og hele meldelogikken. Uafhængig af brugerfladen |
| `src/Bridge.Web` | Blazor WebAssembly-appen |
| `tests/Bridge.Core.Tests` | Tests af hånd-, melde-, spil- og analyselogikken |
| `tests/smoke.py` | Et helt parti og simuleringssiden i pc-, telefon- og iPad-format (Playwright) |
| `tools/GemSimulering` | Laver den gemte simulering, som simuleringssiden viser |
| `dds/` | C-bro og byggescript til double dummy-motoren |

`Bridge.Core` er delt i tre:

- **`Kort/`** — `Kort`, `Hånd` med honnørpoint, fordeling og hold, `Position`
  og kortgivningen.
- **`Meldinger/`** — `Melding` med korrekt rangorden, og `Auktion` der holder
  styr på hvis tur det er, hvad der lovligt kan meldes, hvornår meldingerne er
  slut og hvilken kontrakt der endte med at stå.
- **`System/`** — selve meldelogikken, delt op i `Åbning`, `Indmelding`, `Svar`,
  `Genmelding`, `Svarersgenmelding`, `SvarPåDobling`, `Slem` og `Fortsættelse`;
  de aftalte sekvenser ligger i `Konventioner` og `Aftaler`.
  `Meldekontekst` beregner meldefasen (`Meldefase`) ét sted, `Meldesystem.Foreslå`
  vælger modulet ud fra den, og hvert modul returnerer både meldingen og
  begrundelsen. Alle pointgrænser står i `Grænser`, og Stayman og overføringer
  i `UtKonventioner`.

## Double dummy

[DDS](https://github.com/dds-bridge/dds) 3.1.1 (Apache 2.0, licens i
`wwwroot/dds/`) er oversat til WebAssembly og kører i en Web Worker. De byggede
filer er tjekket ind, så `dds/build.sh` (kræver Emscripten) er kun nødvendig ved
ændringer. `node dds/test.js` sammenholder motoren med brute force.

## Udgivelse

`.github/workflows/bridge.yml` tester ved hvert push og udgiver fra `main` til
GitHub Pages: forsiden i `site/` på
[benja542.github.io/BridgeWeb](https://benja542.github.io/BridgeWeb/) og spillet
på [benja542.github.io/BridgeWeb/Bridge](https://benja542.github.io/BridgeWeb/Bridge/).
Én gang: *Settings → Pages → Source*: **GitHub Actions**.

Stien `/BridgeWeb/` står i workflowets `base href` og i `site/404.html`. Flyttes
siden til et eget domæne, skal begge rettes til `/`.

Data gemmes kun lokalt, så telefon og iPad synkroniseres ikke.

## Meldesystemet

1♠ lover mindst fem spar, 1♥ mindst fire hjerter. Honnørpoint tælles 4-3-2-1.

### Åbninger

| Åbning | Viser |
| --- | --- |
| 2♣ | 22+ point, kravmelding (udgangskrav) |
| 2UT | 20-21, jævn |
| 1UT | 15-17, jævn |
| 1♠ | 12-21 og mindst fem spar; jævn 15-17 og 20-21 går til UT først |
| 1♥ | 12-21 og mindst fire hjerter, uden femfarve spar |
| 1♦ / 1♣ | 12-21 uden femfarve spar og firfarve hjerter — længste minor |
| 2♦ / 2♥ / 2♠ | Svag to: 5-10 og en god sekskortfarve |
| 3-trinnet | Spærring: 5-10 og syv kort. Otte kort spærrer på 4-trinnet |

Reglen om 20 åbner desuden med 10-11 point, når point plus de to længste farver
når 20.

### Svar med støtte efter 1♥ og 1♠

| Hånd | Svar |
| --- | --- |
| 13+ og fire korts støtte | 2UT — **Stenberg**, udgangskrav |
| 10-12 og fire korts støtte | 3 i majoren, invitation |
| 10+ og kun tre korts støtte | Ny farve først |
| 6-9, fem korts støtte, skæv hånd | 4 i majoren, spærrende |
| 6-9 og tre korts støtte | 2 i majoren |

Åbneren svarer på Stenberg med kortfarven hvis der er en (renonce på
4-trinnet, singleton på 3-trinnet), ellers 3 i majoren med 15+ og 4 i majoren
med 12-14.

### Svar på 1UT

Overføringer med femkortsmajor (2♦ = hjerter, 2♥ = spar), 2♠ med fem-fem i
minorfarverne, 2♣ Stayman med præcis en firkortsmajor og 8+, 2UT som
invitation med 8-9, 3UT med 10-15, 4UT kvantitativt med 16-17, 6UT med 18-21
og 7UT med 22+. 2UT-åbningen besvares på samme måde et trin højere.

### Efter 2♣

2♣ er udgangskrav. Svareren melder 2♦ afventende (lover intet) eller et
positivt svar med 8+ og en god femfarve: 2♥/2♠, men 3♣/3♦ i en minor, fordi 2♦
er afventende. Åbneren hæver et positivt svar med 3+ støtte, ellers UT eller
egen farve; efter 2♦ er 2UT 22-24 jævn, 3UT 25-27 jævn og ellers den længste
farve. Svareren må ikke stoppe under udgang, undtagen 2♣–2♦–2UT med 0-2 point.

### Indmeldinger

Prioriteret rækkefølge: 1UT med 15-17 og hold; oplysningsdobling med 12+,
højst to i deres farve og mindst tre i de andre; oplysningsdobling med 18+
uanset fordeling; god femfarve på 1-trinnet med 8-17; spærrende spring med
6-10 og en god sekskortfarve; 2-trinnet med 10-17. En *god* farve har mindst
to af de tre øverste honnører eller tre af de fem.

Over modpartens UT er dobling straf (15+), og en naturlig indmelding kræver en
god femfarve på 2-trinnet med 8-15. Efter makkers strafdobling passes der, eller
der flygtes til den billigste udgave af en femfarve med 0-4 point.

Flygter modparten fra den doblede UT, er alle vores senere doblinger straf:
doblingsmanden dobler flugten med fire kort i farven, makker med fire kort eller
tre kort og 7+ point (ellers pas), og en dobling af flugten står.

### Strafdobling af slem

Modpartens slem dobles kun med sikre stik: 7UT med et es, 7 i en farve med
trumf-esset, 6UT med to esser og 6 i en farve med trumf-esset og et es mere. Har
makker strafdoblet slemmen, står doblingen.

### Svar på oplysningsdobling

Farve billigst muligt (helst en umeldt farve), spring med 9-12 på lavt trin,
spring til 4 i major 13+. 1UT viser 6-9 med hold i fjendens farve, 2UT 10-12,
3UT 13+.

### Esspørgsmål

4UT spørger efter nøglekort efter 1430: de fire esser plus trumfkongen.
5♣ = 1 eller 4, 5♦ = 0 eller 3, 5♥ = 2 eller 5 uden trumfdamen, 5♠ = 2 eller 5
med. Ved et tvetydigt svar vælges det høje tal (4, 3 eller 5), når det lave er umuligt:
modparten skulle have flere nøglekort (es 4, konge 3 point), end der er point
tilbage efter 40 minus egne point minus makkers viste minimum. Ellers det lave. Efter en spærreåbning er 4UT esspørgsmål med tre korts støtte over for
en svag to og to korts støtte over for 3-trinnet; åbneren svarer med sin farve
som trumf.

### Genmeldinger

Åbnerens styrke placeres i 12-15, 16-18 og 19+. Svarerens anden melding
lægger de to hænder sammen: 25 point rækker til udgang, 23-24 til en
invitation. Med minorfit og hold i alle farver vælges 3UT frem for fem i
minoren.

Det hele står udførligt på **Meldelogik**-siden i appen.

### Konventioner

| Situation | Aftale |
| --- | --- |
| 1♥/1♠ – dobbeltspring i ny farve | Splinter: fire trumf, højst ét kort (ikke es), 10-13 |
| 1M – 2M – ny farve | Udgangsforsøg med 16-18: her mangles hjælp |
| Tre meldte farver – den fjerde | Fjerde farve, udgangskrav |
| 1UT-genmelding – 2♣ / 2UT-genmelding – 3♣ | Checkback efter trekortsstøtte og firkortshjerter |
| Majoren aftalt på 3-trinnet – ny farve | Kontrolmelding (cuebid) |
| 4UT – svar – 5UT | Kongespørg |
| 2 i åbnerens farve (Michaels) / 2UT | Tofarvemelding, mindst 5-5 |
| Makkers indmelding – cuebid | Støtte og invitation eller bedre |

### Zone og sæde

Svag to i zonen viser 7-10 og en god farve (ellers 5-10); 3-spærring i zonen
kræver god farve; spærrende spring-indmelding i zonen 7-10 og god farve; 2-trins
indmelding i zonen 11+. 3. hånd åbner let med 10-11 og en god femfarve. 4. hånd
følger regel 15 (10-13 point åbner kun, hvis point plus spar er 15+).

### Negativ dobling og svar efter indmelding

Efter 1x–(farve til og med 2♠): cuebid (10+ med støtte), spærrende spring i
støtte (4+ støtte, 0-9), hævning (6-9), ny major på 1-trinnet (5+, 6+), ny farve
på 2-trinnet (5+, 10+), negativ dobling (7+ / 8+ på 2-trinnet; viser den
umeldte major, eller begge minorer når begge majors er meldt), 1UT 8-10, 2UT
11-12 og 3UT 13-15 med hold. Med 12+ og ingen anden passende melding dobles der
negativt som opsamling; derefter passes der ikke under udgang (4 i major med fit,
3UT med hold, ellers cuebid eller egen farve). Åbneren svarer på dobling med majoren (spring med
16+), UT med hold, sekskortfarve eller billigste firkortsfarve, og på cuebid
med minimum eller udgang.

### Genåbning

1x–(indmelding)–pas–pas (højst 2-trinnet): dobling med højst to i deres farve og
12+, ellers sekskortfarve eller UT med 18+ jævn og hold. Svareren passer
doblingen med 5+ i deres farve og 8+, ellers som på oplysningsdobling.

## Hvad systemet ikke kan

Konventionerne ovenfor gælder i uforstyrrede forløb (tofarvemeldinger og svar
på indmelding dog i konkurrence). Længere ude i forløbet bliver systemet
bevidst forsigtigt og passer hellere end at gætte. Der er ingen spærremeldinger
på 4-trinnet fra svareren, ingen støttedoblinger eller responsive doblinger, og
konkurrencemeldinger efter flere runders indblanding er holdt enkle. Systemet
melder aldrig redobling (hverken SOS eller straf), og andre modpartskontrakter
end slem og flugt fra en doblet UT dobles ikke til straf. Robotterne
læser ikke makkers markeringer. Negativ dobling og cuebid dækker kun farveindmeldinger til og med 2♠ over
en åbning på 1-trinnet. Efter 2♣ er der kun det positive svar, ingen trinsvar.
Systemet melder stadig minorudgange lidt oftere end en rutineret spiller ville.
Gunst og matchpoint indgår ikke; kun zonen.

Meldenøglens sider om åbnerens 2. melding efter hver enkelt svarmelding, og de
detaljerede fortsættelser efter 2♣ og efter makkers indmelding, er ikke
implementeret sætning for sætning — de er dækket af de generelle
styrkeintervaller i `Genmelding` og `Svarersgenmelding`.
