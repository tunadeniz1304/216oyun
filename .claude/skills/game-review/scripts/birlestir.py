"""Grup klasörlerindeki bulgular.json dosyalarını tek dosyada toplar.

python -X utf8 birlestir.py Builds/inceleme/full insa=Builds/inceleme/insa
Klasörün altındaki her <grup>/bulgular.json alınır. ad=klasör ile dışarıdan inceleme eklenir (grubu yoksa "yapabildikleri" olur).
Sonuç <klasör>/bulgular.json; süzgeçler (doğrulama, kök neden, sıra) bunun üstünde elle uygulanır.
"""
import json, os, sys
from pathlib import Path

kok = Path(sys.argv[1])
kaynak = {p.parent.name: p.parent for p in sorted(kok.glob("*/bulgular.json"))}
kaynak.update((a.split("=", 1)[0], Path(a.split("=", 1)[1])) for a in sys.argv[2:])
son = {"oyun": "", "kapsam": "Tam oyun", "sonuc": "", "nasil": "", "bulgular": [], "iyi": [], "sor": [], "envanter": [], "bakilmadi": []}
for ad, kl in kaynak.items():
    v = json.loads((kl / "bulgular.json").read_text(encoding="utf-8"))
    yol = os.path.relpath(kl, kok).replace("\\", "/") + "/"
    for k in ("oyun", "tarih", "surum"):
        son[k] = son.get(k) or v[k]
    for b in v["bulgular"]:
        b.setdefault("grup", "yapabildikleri")
        b["kaynak"] = ad
        for f in b.get("fotolar", []):
            f["dosya"] = yol + f["dosya"]
        for f in b.get("filmler", []):
            f["kareler"] = yol + f["kareler"]
        if any(x["id"] == b["id"] for x in son["bulgular"]):
            b["id"] = f'{ad}-{b["id"]}'
        son["bulgular"].append(b)
    for k in ("iyi", "sor", "envanter", "bakilmadi"):
        son[k] += v.get(k, [])
    print(ad, len(v["bulgular"]), "bulgu", len(v.get("envanter", [])), "döküm")
(kok / "bulgular.json").write_text(json.dumps(son, ensure_ascii=False, indent=1), encoding="utf-8")
print("toplam", len(son["bulgular"]))
