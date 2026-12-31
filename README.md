# Bridge

Blazor WebAssembly-app der melder bridge efter **dansk standard med femfarve
spar og firfarve hjerter**. Den giver et spil, melder alle fire hænder færdigt
med en begrundelse for hver melding — og lader dig øve dine egne meldinger mod
systemet.

## Kom i gang

Kræver [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

```bash
dotnet run --project src/Bridge.Web     # appen på http://localhost:5244
dotnet test                             # 545 tests
```

## Brugerfladen

**Spil** (forsiden) er et helt parti: du er syd, melder, spiller kortene og får
analysen:

- *Dagens spil* giver alle de samme kort samme dag, og *Del spillet* kopierer et link.
- *Niveau:* begynderen får et forslag til hver melding og en ordliste.
- *Samlet dom* øverst i analysen samler melding, spil og resultat med den største
  fejl først.
- *Din udvikling* viser de seneste 20 spil mod de 20 før. Kun første forsøg på et
  spil tæller.
- Er nord spilfører, vendes bordet, så spilføreren sidder nederst.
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
- Computerens udspil følger altid udspilsreglerne, også i *Optimalt spil*. Et udspil,
  der kun er bedre med alle kort synlige, nævnes i en note.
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

Modparten (Ø/V) spiller som standard *Realistisk*: ser ligesom makker kun sine
egne kort og bordet. Under *Indstillinger* kan den sættes til *Perfekt*, så den
ser alle kort og altid spiller det bedste kort double dummy.
Din makker ser ikke de skjulte hænder: han trækker op til 30 fordelinger,
løser dem double dummy og vælger kortet med den bedste gennemsnitlige score.
Fordelinger, der passer til meldingerne og spillet indtil nu, foretrækkes; er der
ikke nok, bruges også nogle med afvigende meldinger. *Lad computeren spille resten* bruger færre.
Mellem lige gode kort markeres der på makkers udspil: **lavt opfordrer, højt
afviser** ("kan lide" er dame eller højere); ved afkast afviser et højt småkort
farven. Siden kan lægges på hjemmeskærmen og virker uden net.

Under *Indstillinger* vælges tema: *Som enheden* (standard; følger telefonens
eller computerens lyse/mørke tema), *Lys* eller *Mørk*, niveau (*Begynder* eller *Øvet*) og
modspil (*Realistisk* eller *Perfekt*). Valgene gemmes på enheden.

♠ *Bridge* lægger spillet væk og fører tilbage til forsiden. Menuen har *Spil*, *Træning* (*Meldinger* og *Udspil*), *Opslag* (*Meldelogik*, *Bordet*,
*Simulering* og *Om*) og indstillinger (⚙).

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

Efter `dotnet publish` kører `tools/udgivelse.py`, som sætter en
Content-Security-Policy i appen, skriver de samme regler som headers i `_headers`
til Cloudflare og laver en `.html`-fil til hver side, så direkte links virker.
Appen må derfor ikke få inline-scripts, `on*`-attributter eller `<style>`-elementer.
Med `--sider` får forsiden og 404-siden deres egen politik.

[bridgegame.dk](https://bridgegame.dk/) er Cloudflare Pages-projektet *bridgegame*.
Det bygger fra `main` med byggekommandoen `bash tools/byg-cloudflare.sh` og
output-mappen `publish/wwwroot`.

Dependabot (`.github/dependabot.yml`) foreslår ugentligt opdateringer af actions,
NuGet og Playwright. `wwwroot/dds/bridge_dd.js` opdateres i hånden.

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
når 20; den går forud for svag to og spærring. En jævn hånd med 15-17 eller 20-21
går til UT før en farveåbning. Minor: den længste, ved 4-4 ruder, ved 3-3 klør.

### Svar med støtte efter 1♥ og 1♠

| Hånd | Svar |
| --- | --- |
| 13+ og fire korts støtte | 2UT — **Stenberg**, udgangskrav (efter en farveindmelding naturligt 11-12) |
| 10-12 og fire korts støtte | 3 i majoren, invitation |
| 10+ og kun tre korts støtte | Ny farve først |
| 6-9, fem korts støtte, skæv hånd | 4 i majoren, spærrende |
| 6-9 og tre korts støtte | 2 i majoren |

Splinter (10-13 hp) går forud for Stenberg og 3 i majoren. Stenberg måles i
honnørpoint, 3 i majoren i honnørpoint plus fordelingspoint. Med fire korts
støtte og 13+ med fordeling, men under 13 hp, meldes 4 i majoren. Med tre korts
støtte, 10+ og ingen ny farve meldes 3UT, 2UT eller 1UT. Med tre korts støtte og
6-9 honnørpoint hæves der altid til 2 i majoren.

Efter 1♣ og 1♦ kræver en hævning fire korts støtte: 2 i minoren viser 6-9, 3 i
minoren 10-12 med skæv hånd (eller 13+ med fordeling, men under 10 hp), 3UT 13+
jævn med hold i alle farver. Med 10+ hæves der aldrig til 2 i minoren; 13+ uden
3UT melder en ny farve med mindst tre kort, helst den anden minor.

Åbneren svarer på Stenberg med kortfarven hvis der er en (renonce på
4-trinnet, dog på 3-trinnet hvis 4-trinnet går over udgang; singleton på
3-trinnet), ellers 3 i majoren med 15+ og 4 i majoren med under 15.

### Svar uden støtte

En ny farve går forud for UT: en firkortsmajor på 1-trinnet med 6+ (ved 4-4 og
5-5 den laveste først), 1♦ over 1♣ med fire ruder og ingen firkortsmajor, og en
ny farve på 2-trinnet med 10+ (hjerter over spar kræver femfarve). Med
klørstøtte og 6-9 hæves 1♣ til 2♣ frem for 1♦.
Ellers 3UT med 13+ jævn, 2UT (invitation) med 11-12 jævn og 1UT med resten.
Under 6 passes der.

### Svar på 1UT

Overføringer med femkortsmajor (2♦ = hjerter, 2♥ = spar), 2♠ med fem-fem i
minorfarverne, 2♣ Stayman med præcis en firkortsmajor og 8+, 2UT som
invitation med 8-9, 3UT med 10-15 (3 i minoren med skæv hånd og sekskortfarve),
4UT kvantitativt med 16-17, 6UT med 18-21 og 7UT med 22+. Under 8 passes der
(uden femkortsmajor eller 5-5 i minor).

### Svar på 2UT

Overføring med femkortsmajor (3♦ = hjerter, 3♥ = spar), 6UT med 13+, 3♣ Stayman
med firkortsmajor og 4+, ellers 3UT med 4-12 og pas under 4.

### Svar på spærreåbninger

20+ med støtte: 4UT (tre korts støtte over for en svag to, to over for 3- og
4-trinnet). 15-19 og tre korts støtte i major: udgang. 15+ med hold i alle
farver: 3UT. Højst 12 med fire korts støtte i major: udgang, spærrende. Højst 12
med tre korts støtte: hæv ét trin, spærrende, men aldrig over udgang.

### Efter 2♣

2♣ er udgangskrav. Svareren melder 2♦ afventende (lover intet) eller et
positivt svar med 8+ og en god femfarve: 2♥/2♠, men 3♣/3♦ i en minor, fordi 2♦
er afventende. Åbneren hæver et positivt svar med 3+ støtte, ellers UT eller
egen farve; efter 2♦ er 2UT 22-24 jævn, 3UT 25+ jævn og ellers den længste
farve. Svareren må ikke stoppe under udgang, undtagen 2♣–2♦–2UT med 0-2 point.
Kravet håndhæves dog ikke ved pas over modpartens bud, eller når auktionen er
doblet eller redoblet.

### Indmeldinger

Prioriteret rækkefølge: tofarvemelding (5-5, mindst 5 honnørpoint i de to
farver, kun direkte over åbningen); 1UT med 15-17, jævn og hold;
oplysningsdobling med 12+,
højst to i deres farve og mindst tre i de andre; oplysningsdobling med 18+
uanset fordeling; god femfarve på 1-trinnet med 8-17; spærrende spring med
6-10 og en god sekskortfarve; 2-trinnet med 10-17 og en god femfarve. En *god*
farve har mindst to af de tre øverste honnører eller tre af de fem. Efter egen
dobling meldes der kun igen med 18+ og højst over et bud på 2-trinnet.

Over modpartens 1UT er dobling straf (15+), og en naturlig indmelding kræver en
god femfarve på 2-trinnet med 8-15. Efter makkers strafdobling passes der, eller
der flygtes til den billigste udgave af en femfarve med 0-4 point.

Flygter modparten fra den doblede 1UT, er alle vores senere doblinger straf:
doblingsmanden dobler flugten med fire kort i farven, makker med fire kort eller
tre kort og 7+ point (ellers pas), og en dobling af flugten står.

### Strafdobling af slem

Modpartens slem dobles kun med sikre stik: 7UT med et es, 7 i en farve med
trumf-esset, 6UT med to esser og 6 i en farve med trumf-esset og et es mere. Har
makker strafdoblet slemmen, står doblingen.

### Svar på oplysningsdobling

Farve billigst muligt (helst en umeldt farve), spring med 9-12 på lavt trin,
spring til 4 i major 13+. 1UT viser 6-9 med hold i fjendens farve, 2UT 10-12,
3UT 13+, begge med hold. Cuebid i deres farve viser 13+ uden femfarve i major og
uden hold (udgangskrav). Dobleren svarer med en firkortsmajor, UT med hold eller
sin længste umeldte farve, og cuebidderen melder så 4 i major med tre kort, 5 i
minor med fire, ellers 3UT. UT går forud for spring, og spring og 4 i major regnes
med fordelingspoint. Byder modparten over doblingen, springes der ikke, og med
under 6 passes der. En dobling på 4-trinnet eller højere lades normalt stå.

### Svar på indmelding og doblerens anden melding

Med tre korts støtte til indmeldingen: 4 i major med 14+, cuebid med 11+, ellers
simpel støtte med 6+ (8+ når modparten har meldt videre). Med hold: 3UT med 14+,
UT med 8+ (2UT fra 12). Efter indmelding på 2-trinnet er 14, 12 og 11 to point
lavere. Ellers egen femfarve med 10+. En spærrende spring-indmelding hæves kun
til 4 i major (tre korts støtte og 15+, eller fire og under 10). Over makkers
1UT: 4 i en seksfarve major med 9+, 3UT med 10+, 2UT med 8+.

Indmelderen melder efter cuebid 4 i major med 13+, 3UT med 14+, ellers egen
farve; efter makkers 1UT 3UT med 17+ og 2UT med 15-16, efter 2UT 3UT med 15+.
Dobleren melder med 14+ og point nok til udgang 4 i major med fit eller 3UT med
hold, hæver med 16+ og fit, og viser med 18+ egen femfarve eller UT med hold.

### Esspørgsmål

4UT spørger efter nøglekort efter 1430: de fire esser plus trumfkongen.
5♣ = 1 eller 4, 5♦ = 0 eller 3, 5♥ = 2 eller 5 uden trumfdamen, 5♠ = 2 eller 5
med. Ved et tvetydigt svar vælges det høje tal (4, 3 eller 5), når det lave er umuligt:
modparten skulle have flere nøglekort (es 4, konge 3 point), end der er point
tilbage efter 40 minus egne point minus makkers viste minimum. Giver det høje
tal over fem nøglekort tilsammen, vælges det lave. Ellers også det lave. Mangler
der to, standses der på 5 i trumf; derfor spørges der kun, når alle svar, der kan
vise to manglende nøglekort, giver plads til det (ellers lilleslem direkte eller
udgang). Med alle nøglekort, trumfdamen og point nok spørger 5UT efter konger,
før der meldes lilleslem. Efter en
spærreåbning er 4UT esspørgsmål med tre korts støtte over for en svag to og to
korts støtte over for 3- og 4-trinnet; åbneren svarer med sin farve som trumf.

### Genmeldinger

Åbnerens styrke placeres i 12-15, 16-18 og 19+. Svarerens anden melding
lægger de to hænder sammen: 25 point rækker til udgang, 23-24 til en
invitation. 16-18 giver kun spring med støtte eller egen sekskortfarve, og 19+
med sekskortfarve over for ny farve springer kun. Jævn med 18+ melder 2UT, når
der ikke er andet at vise. Åbneren vælger 3UT frem for 5 i den hævede minor med
18+ og hold i alle farver; med 14-17 over for en invitation meldes 5. Svareren
melder med minorfit 3UT, når de umeldte farver er holdt, og uden fit 3UT også
uden hold. Ved 33 point går svareren efter slem med 4UT eller direkte 6.

Det hele står udførligt på **Meldelogik**-siden i appen.

### Konventioner

| Situation | Aftale |
| --- | --- |
| 1♥/1♠ – dobbeltspring i ny farve | Splinter: fire trumf, højst ét kort (ikke es), 10-13 |
| 1M – 2M – ny farve | Udgangsforsøg med 16-18: her mangles hjælp (uden svag sidefarve: 3 i majoren) |
| Tre meldte farver – den fjerde | Fjerde farve, udgangskrav. 1♣-1♦-1♥-1♠ er naturligt; ikke med kendt fit, og med eget hold kun med 5+ i egen major |
| 1UT-genmelding – 2♣ / 2UT-genmelding – 3♣ | Checkback efter trekortsstøtte og firkortshjerter; kræver 5+ i svarerens major eller 1♠-svar med 4+ hjerter |
| Majoren aftalt på 3-trinnet – ny farve | Kontrolmelding (cuebid) fra 19 (invitation), 16 (spring) eller 17 (Stenberg) med fordeling |
| 4UT – svar – 5UT | Kongespørg |
| 2 i åbnerens farve (Michaels) / 2UT | Tofarvemelding, mindst 5-5 og 5 honnørpoint i farverne, kun direkte over åbningen |
| Makkers indmelding – cuebid | Støtte og invitation eller bedre |

### Zone og sæde

Svag to i zonen viser 7-10 og en god farve (ellers 5-10); 3-spærring i zonen
kræver god farve; spærrende spring-indmelding i zonen 7-10 og god farve; 2-trins
indmelding i zonen 11+. Sædet påvirker kun åbninger. 3. hånd åbner let med 10-11
og en god femfarve (ikke 7+ kort). 4. hånd
følger regel 15 (10-13 point åbner kun, hvis point plus spar er 15+), og svag to
og spærring i 4. hånd kræver det også.

### Negativ dobling og svar efter indmelding

Efter 1x–(farve til og med 2♠): cuebid (10+ med støtte), spærrende spring i
støtte ét trin over den billigste hævning (4+ støtte, 0-9), simpel hævning (6-9,
den billigste, også på 3-trinnet; åbneren byder kun videre med ekstra styrke), ny major på 1-trinnet (5+, 6+), ny farve
på 2-trinnet (5+, 10+), negativ dobling (7+ / 8+ på 2-trinnet; viser den
umeldte major, eller begge minorer når begge majors er meldt), 1UT 8-10, 2UT
11-12 og 3UT 13-15 med hold. Med 12+ og ingen anden passende melding dobles der
negativt som opsamling; derefter passes der ikke under udgang (4 i major med fit,
3UT med hold, ellers cuebid eller egen farve, sidst 3UT uden hold); det gælder,
indtil svareren selv har budt. Med 6+ og begge majorer umeldte meldes en
firkortsmajor på 1-trinnet, når dobling ikke kan bruges. Med under 12 hæves
makkers farve efter dobling med fire kort: 10+ inviterer, 13+ melder udgang.
Åbneren svarer på dobling med majoren (spring med 16+), 3UT med jævn 18+ og hold,
UT med hold, sekskortfarve, billigste firkortsfarve eller egen farve igen, og på
cuebid med minimum eller udgang.

### Genåbning

1x–(indmelding)–pas–pas (højst 2-trinnet): dobling med højst to i deres farve og
12+, ellers sekskortfarve eller UT med 18+ jævn og hold. Svareren passer
doblingen med 5+ i deres farve og 8+, ellers som på oplysningsdobling.

## Hvad systemet ikke kan

Konventionerne ovenfor gælder i uforstyrrede forløb (tofarvemeldinger og svar
på indmelding dog i konkurrence). Længere ude i forløbet bliver systemet
bevidst forsigtigt og passer hellere end at gætte. Der er ingen støttedoblinger
eller responsive doblinger, og konkurrencemeldinger efter flere runders indblanding er holdt enkle. Systemet
melder aldrig redobling (hverken SOS eller straf), og andre modpartskontrakter
end modpartens 1UT, flugten derfra og slem dobles ikke til straf. Robotterne
læser ikke makkers markeringer. Negativ dobling og cuebid dækker kun farveindmeldinger til og med 2♠ over
en åbning på 1-trinnet. Efter 2♣ er der kun det positive svar, ingen trinsvar.
Systemet melder stadig minorudgange lidt oftere end en rutineret spiller ville.
Gunst og matchpoint indgår ikke; kun zonen.

Meldenøglens sider om åbnerens 2. melding efter hver enkelt svarmelding, og de
detaljerede fortsættelser efter 2♣ og efter makkers indmelding, er ikke
implementeret sætning for sætning — de er dækket af de generelle
styrkeintervaller i `Genmelding` og `Svarersgenmelding`.
