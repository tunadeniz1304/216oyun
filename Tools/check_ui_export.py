"""ui-export/ paketini denetler (#1176): Unity'nin bilmediği stil, eksik token, kırık yol, kaçak yazı. Hata varsa 1 döner.

    python Tools/check_ui_export.py
"""
import json, re, sys
from pathlib import Path
import export_ui as x


def problems():
    out = []
    for name in x.sheets():
        file = x.OUT / f"styles/{name}.css"
        if not file.exists(): out.append(f"styles/{name}.css yok"); continue
        found, _, bad = x.diff(name)
        out += [f"styles/{b}: Unity'de yok" for b in bad]
        out += [f"styles/{name}.css oyundan farklı, `export_ui.py geri` ile bak: {l.strip()}" for l in found]
    # her token iki yanda da aynı
    ours = {k: v for _, d, _ in x.rules(x.uss("Tokens").read_text(encoding="utf-8")) for k, v in d.items() if k.startswith("--")}
    theirs = {k: v for _, d, _ in x.web_rules("Tokens") for k, v in d.items() if k.startswith("--")}
    out += [f"token {k}: oyunda {ours.get(k)}, web'de {theirs.get(k)}" for k in sorted(ours.keys() | theirs.keys()) if ours.get(k) != theirs.get(k)]
    data = json.loads((x.OUT / "migration-map.json").read_text(encoding="utf-8"))
    paths = [s["uss"] for s in data["styles"].values()] + [p for s in data["screens"].values() for p in s["uss"] + s["code"]] + [c.split(":")[0] for e in data["classes"].values() for c in e["code"]]
    out += [f"migration-map.json: {p} depoda yok" for p in sorted(set(paths)) if not (x.ROOT / p).exists()]
    out += [f"migration-map.json: {s['html']} yok" for s in data["screens"].values() if not (x.OUT / s["html"]).exists()]
    # sayfaların çağırdığı her dosya pakette
    for page in [*x.OUT.glob("screens/*.html"), *x.OUT.glob("*.html"), *x.OUT.glob("styles/*.css")]:
        text = re.sub(r"/\*.*?\*/", "", page.read_text(encoding="utf-8"), flags=re.S)
        for ref in set(re.findall(r'(?:src|href)="([^"#]+)"|url\(["\']?([^)"\']+)', text)):
            ref = ref[0] or ref[1]
            if ref.startswith("data:"): continue
            if re.match(r"\w+:", ref): out.append(f"{page.name}: dış adres {ref}")
            elif not (page.parent / ref).exists(): out.append(f"{page.name}: {ref} yok")
    return out


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8")
    found = problems()
    print("\n".join(found[:60]))
    print(f"{len(found)} sorun" if found else "Temiz")
    sys.exit(1 if found else 0)
