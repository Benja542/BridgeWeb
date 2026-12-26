// Sender tastetryk på siden videre til en Blazor-komponent, så meldinger kan
// vælges med tastaturet. Taster i felter og med Ctrl/Alt/Cmd overlades til browseren.
// Der er højst én lytter ad gangen; id'et sikrer at en gammel komponent, der
// fjernes lidt efter at en ny er sat op, ikke fjerner den nyes lytter.
// Afregistrerede id'er huskes, så en registrering der indhenter en afregistrering
// (komponenten er fjernet midt i opsætningen) bliver ignoreret.
let lytter = null;
let aktivtId = null;
const afregistreret = new Set();

export function registrer(reference, id) {
    if (afregistreret.has(id)) {
        return;
    }

    fjern();
    aktivtId = id;

    lytter = (e) => {
        if (e.ctrlKey || e.altKey || e.metaKey || e.isComposing) {
            return;
        }

        const mål = e.target;
        if (mål instanceof HTMLElement && (mål.isContentEditable || /^(INPUT|SELECT|TEXTAREA)$/.test(mål.tagName))) {
            return;
        }

        if (e.key.length === 1 || e.key === "Escape") {
            // Er referencen disposed, fjernes lytteren i stedet for at fejle ved hvert tastetryk.
            reference.invokeMethodAsync("Tast", e.key).catch(() => {
                if (aktivtId === id) {
                    fjern();
                }
            });
        }
    };

    document.addEventListener("keydown", lytter);
}

export function afregistrer(id) {
    afregistreret.add(id);

    if (id === aktivtId) {
        fjern();
    }
}

function fjern() {
    if (lytter) {
        document.removeEventListener("keydown", lytter);
    }

    lytter = null;
    aktivtId = null;
}
