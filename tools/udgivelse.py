"""Gør den udgivne app klar til GitHub Pages. Køres efter `dotnet publish`.

    python tools/udgivelse.py publish/wwwroot

Indsætter en Content-Security-Policy i index.html, retter filens hash i service
workerens manifest og laver en kopi af index.html til hver side, så et direkte
link til fx /bordet ikke ender på 404.
"""

import base64
import hashlib
import pathlib
import re
import sys

SIDER = pathlib.Path(__file__).resolve().parent.parent / "src" / "Bridge.Web" / "Pages"


def sha256(data):
    return "sha256-" + base64.b64encode(hashlib.sha256(data).digest()).decode()


def csp(html):
    # Det eneste inline-script må være import-kortet, som .NET skriver ved udgivelsen.
    inline = [(attributter, tekst)
              for attributter, tekst in re.findall(r"<script([^>]*)>(.*?)</script>", html, re.S)
              if "src=" not in attributter]
    if len(inline) != 1 or "importmap" not in inline[0][0]:
        sys.exit("index.html må kun have ét inline-script: import-kortet.")

    return "; ".join([
        "default-src 'self'",
        f"script-src 'self' 'wasm-unsafe-eval' '{sha256(inline[0][1].encode())}'",
        # Komponenterne sætter bredder og antal kort i style-attributter.
        "style-src 'self' 'unsafe-inline'",
        "img-src 'self' data:",
        "object-src 'none'",
        "base-uri 'self'",
        "form-action 'self'",
    ])


def main(rod):
    index = rod / "index.html"
    # Browseren regner hashen på LF, så filen skrives med LF.
    html = index.read_bytes().decode("utf-8-sig").replace("\r\n", "\n")

    charset = '<meta charset="utf-8" />'
    if charset not in html:
        sys.exit(f"index.html mangler {charset}")
    meta = f'<meta http-equiv="Content-Security-Policy" content="{csp(html)}" />'
    data = html.replace(charset, f"{charset}\n    {meta}", 1).encode()
    index.write_bytes(data)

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


if __name__ == "__main__":
    main(pathlib.Path(sys.argv[1]))
