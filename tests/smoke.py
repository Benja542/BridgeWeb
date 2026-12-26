"""Spiller et spil igennem i telefon- og iPad-format mod en kørende udgave af appen.

    python smoke.py --url http://127.0.0.1:8080 --browser webkit --ud skaermbilleder

Kræver `pip install playwright` og `playwright install webkit`.
Med `--uden-net PID` stoppes serveren med det proces-id, når appen er hentet, så
resten beviseligt kører uden net (kræver service worker, altså en udgivet udgave).
"""

import argparse
import os
import pathlib
import signal
import sys

from playwright.sync_api import expect, sync_playwright

ENHEDER = {
    "iphone": "iPhone 13",
    "iphone-lille": "iPhone SE (3rd gen)",
    "ipad": "iPad (gen 7)",
    "ipad-liggende": "iPad (gen 7) landscape",
}


def overloeb(side):
    """Pixels indholdet rager ud til siden."""
    return side.evaluate("document.documentElement.scrollWidth - document.documentElement.clientWidth")


def meld_pas(side, url):
    """Finder et spil hvor man kan passe sig frem til en kontrakt, og melder det."""
    for seed in range(1001, 1041):
        side.goto(f"{url}/?spil={seed}")
        side.locator(".spilnummer", has_text=str(seed)).wait_for(timeout=90_000)
        spil_kortene = side.get_by_role("button", name="Spil kortene")
        pas = side.get_by_role("button", name="pas", exact=True)

        for _ in range(12):
            expect(pas.or_(spil_kortene).or_(side.get_by_role("heading", name="Analyse")).first).to_be_visible()
            if not pas.is_visible():
                break
            pas.click()
            side.wait_for_timeout(150)

        if spil_kortene.is_visible():
            return seed

    raise AssertionError("Intet af spillene gav en kontrakt.")


def afproev(browser, playwright, navn, url, ud, ignorer, uden_net):
    enhed = dict(playwright.devices[ENHEDER[navn]])
    enhed.pop("default_browser_type", None)
    kontekst = browser.new_context(**enhed, locale="da-DK")
    side = kontekst.new_page()
    side.set_default_timeout(60_000)
    fejl = []
    side.on("pageerror", lambda e: fejl.append(str(e)))
    side.on("console", lambda m: m.type == "error" and not any(i in m.text for i in ignorer) and fejl.append(m.text))

    maerke = f"{navn}-uden-net" if uden_net else navn

    def foto(trin, hel=False):
        side.screenshot(path=str(ud / f"{maerke}-{trin}.png"), full_page=hel)
        assert overloeb(side) <= 0, f"{navn}, {trin}: {overloeb(side)} px vandret overløb"

    if uden_net:
        side.goto(url)
        side.get_by_role("button", name="Giv kort").wait_for(timeout=90_000)
        side.evaluate("() => navigator.serviceWorker.ready.then(() => true)")
        os.kill(uden_net, signal.SIGTERM)
        kontekst.set_offline(True)

    seed = meld_pas(side, url)
    foto("1-meldinger")

    side.get_by_role("button", name="Spil kortene").click()
    kort = side.locator("button.kort--aktiv")
    kort.first.wait_for()
    side.wait_for_timeout(1_000)  # blød rulning til bordet
    foto("2-spil")
    bord = side.locator(".spilbord").bounding_box()
    bund = bord["y"] + bord["height"]
    hoejde = side.viewport_size["height"]
    print(f"{navn}: spil {seed}, bordet går fra {bord['y']:.0f} til {bund:.0f} px, skærmen er {hoejde} px")
    assert bund <= hoejde, f"{navn}: bordet kan ikke ses uden at rulle"

    # To tryk på berøringsskærme: første løfter kortet, andet spiller det.
    antal = side.locator(".spilbord__syd .haand__hp").inner_text()
    foer = side.locator(".spilbord [aria-label$='kort']").all_inner_texts()
    kort.first.click()
    expect(side.locator("button.kort--valgt")).to_have_count(1)
    side.locator("button.kort--valgt").click()
    expect(side.locator("button.kort--valgt")).to_have_count(0)
    side.wait_for_function(
        "f => [...document.querySelectorAll(\".spilbord [aria-label$='kort']\")].map(e => e.innerText).join() !== f",
        arg=",".join(foer))
    print(f"{navn}: kort spillet (syd havde {antal})")

    side.get_by_role("button", name="Lad computeren spille resten").click()
    side.get_by_role("heading", name="Analyse").wait_for()
    side.get_by_text("Analyserer kort").wait_for(state="hidden", timeout=180_000)
    side.get_by_text("Simulerer").wait_for(state="hidden", timeout=300_000)
    expect(side.locator("p.fejl")).to_have_count(0)
    expect(side.locator(".dom-linje")).to_be_visible()
    foto("3-analyse", hel=True)
    print(f"{navn}: {side.locator('.dom-linje').inner_text()}")

    om = side.get_by_role("button", name="Spil om herfra")
    if om.count():
        om.first.click()
        kort.first.wait_for()
        foto("4-spil-om")
        print(f"{navn}: spillede om")

    kontekst.close()
    assert not fejl, f"{navn}: fejl i browseren: {fejl[:5]}"


def afproev_forside(browser, url):
    side = browser.new_page()
    side.goto(url)
    side.get_by_role("link", name="Bridge").click()
    side.get_by_role("button", name="Giv kort").wait_for(timeout=90_000)
    assert side.url.endswith("/Bridge/"), side.url
    print("forsiden: knappen åbner Bridge")
    side.close()


def main():
    valg = argparse.ArgumentParser()
    valg.add_argument("--url", required=True)
    valg.add_argument("--forside", help="forsidens adresse; knappen til Bridge afprøves")
    valg.add_argument("--browser", default="webkit", choices=["webkit", "chromium"])
    valg.add_argument("--ud", default="skaermbilleder")
    valg.add_argument("--enhed", action="append", choices=ENHEDER)
    valg.add_argument("--uden-net", type=int, metavar="PID", help="serverens proces-id")
    valg.add_argument("--ignorer", action="append", default=[], help="konsolfejl der må forekomme")
    a = valg.parse_args()
    ud = pathlib.Path(a.ud)
    ud.mkdir(parents=True, exist_ok=True)

    with sync_playwright() as p:
        browser = getattr(p, a.browser).launch()
        if a.forside:
            afproev_forside(browser, a.forside)
        for navn in a.enhed or ENHEDER:
            afproev(browser, p, navn, a.url.rstrip("/"), ud, a.ignorer, a.uden_net)
        browser.close()


if __name__ == "__main__":
    sys.exit(main())
