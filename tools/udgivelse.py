"""Gør den udgivne app klar til GitHub Pages og Cloudflare Pages. Køres efter `dotnet publish`.

    python tools/udgivelse.py publish/wwwroot
    python tools/udgivelse.py --sider _site

Den første indsætter en Content-Security-Policy i index.html og skriver de samme
regler som rigtige headers i _headers, som Cloudflare Pages læser (GitHub Pages kan
ikke sætte headers). Den retter også filens hash i service workerens manifest og
laver en kopi af index.html til hver side, så et direkte link til fx /bordet ikke
ender på 404.

Den anden sætter en Content-Security-Policy på de statiske sider i roden af
GitHub Pages-udgaven: forsiden og 404-siden.
"""

import base64
import hashlib
import pathlib
import re
import sys

SIDER = pathlib.Path(__file__).resolve().parent.parent / "src" / "Bridge.Web" / "Pages"
CHARSET = '<meta charset="utf-8" />'


def sha256(data):
    return "sha256-" + base64.b64encode(hashlib.sha256(data).digest()).decode()


def lf_tekst(fil):
    # Browseren regner hashen på LF, så filerne skrives med LF.
    return fil.read_bytes().decode("utf-8-sig").replace("\r\n", "\n")


def med_csp(html, regler, navn):
    if CHARSET not in html:
        sys.exit(f"{navn} mangler {CHARSET}")
    meta = f'<meta http-equiv="Content-Security-Policy" content="{"; ".join(regler)}" />'
    return html.replace(CHARSET, f"{CHARSET}\n    {meta}", 1)


def app_regler(html):
    # Det eneste inline-script må være import-kortet, som .NET skriver ved udgivelsen.
    inline = [(attributter, tekst)
              for attributter, tekst in re.findall(r"<script([^>]*)>(.*?)</script>", html, re.S)
              if "src=" not in attributter]
    if len(inline) != 1 or "importmap" not in inline[0][0]:
        sys.exit("index.html må kun have ét inline-script: import-kortet.")

    return [
        "default-src 'self'",
        f"script-src 'self' 'wasm-unsafe-eval' '{sha256(inline[0][1].encode())}'",
        # Komponenterne sætter bredder og antal kort i style-attributter; <style>-elementer
        # er ikke tilladt. Browsere uden style-src-elem/-attr bruger style-src.
        "style-src 'self' 'unsafe-inline'",
        "style-src-elem 'self'",
        "style-src-attr 'unsafe-inline'",
        "img-src 'self' data:",
        "object-src 'none'",
        "base-uri 'self'",
        "form-action 'self'",
    ]


def side_regler(html, navn):
    # Forsiden og 404-siden henter intet; kun deres egne inline-scripts og -styles må køre.
    if re.search(r"<script[^>]*\ssrc=|<link[^>]*stylesheet|\sstyle=", html):
        sys.exit(f"{navn} må kun have inline-scripts og <style>-elementer.")

    def hashes(mønster):
        return " ".join(f"'{sha256(d.encode())}'" for d in re.findall(mønster, html, re.S)) or "'none'"

    return [
        "default-src 'none'",
        f"script-src {hashes(r'<script[^>]*>(.*?)</script>')}",
        f"style-src {hashes(r'<style[^>]*>(.*?)</style>')}",
        "img-src 'self'",
        "base-uri 'none'",
        "form-action 'none'",
    ]


def app(rod):
    symbolfiler = sorted(p.relative_to(rod).as_posix() for p in rod.rglob("*") if ".pdb" in p.suffixes)
    if symbolfiler:
        sys.exit(f"Udgivelsen må ikke indeholde .pdb-filer: {', '.join(symbolfiler[:3])}")

    index = rod / "index.html"
    html = lf_tekst(index)
    regler = app_regler(html)
    data = med_csp(html, regler, "index.html").encode()
    index.write_bytes(data)

    # Kun en header kan forhindre, at siden vises i en anden sides ramme.
    header_csp = "; ".join(regler + ["frame-ancestors 'none'"])
    (rod / "_headers").write_text(
        "/*\n"
        f"  Content-Security-Policy: {header_csp}\n"
        "  X-Frame-Options: DENY\n"
        "  Strict-Transport-Security: max-age=31536000\n",
        encoding="utf-8", newline="\n")

    manifest = rod / "service-worker-assets.js"
    tekst = manifest.read_text(encoding="utf-8-sig")
    tekst, antal = re.subn(r'("hash": ")[^"]+(",\s*"url": "index\.html")', rf"\g<1>{sha256(data)}\g<2>", tekst)
    if antal != 1:
        sys.exit("index.html blev ikke fundet i service-worker-assets.js")
    # Ny version, så en installeret app også henter en ændret politik.
    version = sha256(tekst.encode())[7:15]
    tekst = re.sub(r'("version": ")[^"]+', rf"\g<1>{version}", tekst, count=1)
    manifest.write_text(tekst, encoding="utf-8", newline="\n")

    # De komprimerede udgaver svarer ikke længere til filerne.
    for fil in (index, manifest):
        for endelse in (".br", ".gz"):
            fil.with_name(fil.name + endelse).unlink(missing_ok=True)

    for razor in SIDER.glob("*.razor"):
        for rute in re.findall(r'^@page "/([^"{]+)"', razor.read_text(encoding="utf-8-sig"), re.M):
            (rod / f"{rute}.html").write_bytes(data)


def sider(rod):
    for side in sorted(rod.glob("*.html")):
        html = lf_tekst(side)
        side.write_bytes(med_csp(html, side_regler(html, side.name), side.name).encode())


if __name__ == "__main__":
    if sys.argv[1:2] == ["--sider"]:
        sider(pathlib.Path(sys.argv[2]))
    else:
        app(pathlib.Path(sys.argv[1]))
