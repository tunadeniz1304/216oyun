"""Sayfaya girecek fikirler.json dosyasını abartı, emek ve denge kurallarına göre denetler.

python -X utf8 denetle.py Builds/gelistirme/<ad>/fikirler.json
Hata varsa çıkış kodu 1'dir. Uyarılar bilgi içindir; eleme.md'deki kurallara göre düzeltilir.
"""
import json, sys
from collections import Counter
from pathlib import Path

from ortak import EMEK, PAKET, abarti_uyarilari, eksikler, emek_uyarisi, tasima_uyarisi

yol = Path(sys.argv[1])
v = json.loads(yol.read_text(encoding="utf-8"))
fs = v.get("fikirler", [])
ham = bool(v.get("ham", False))
hata, uyari = [], []

if not fs:
    hata.append("hiç fikir yok")

ad = set()
for f in fs:
    kimlik = f.get("id", "?")
    if kimlik in ad:
        hata.append(f"{kimlik}: aynı id iki kez kullanılmış")
    ad.add(kimlik)
    for s in eksikler(f, not ham):
        hata.append(f"{kimlik}: {s}")
    if f.get("paket") not in PAKET:
        continue
    cilgin = f.get("paket") == "cilgin" or f.get("cilgin")
    for a in abarti_uyarilari(f):
        (uyari if cilgin else hata).append(f"{kimlik}: abartı kalıbı ({a})")
    t = tasima_uyarisi(f)
    if t:
        uyari.append(f"{kimlik}: {t}")
    e = emek_uyarisi(f)
    if e:
        uyari.append(f"{kimlik}: {e}")

for f in fs:
    for x in f.get("guclendirir", []):
        if x not in ad:
            hata.append(f"{f.get('id')}: guclendirir içindeki {x} listede yok")

paket = Counter(f.get("paket") for f in fs)
emek = Counter(f.get("emek") for f in fs)
if not ham:
    if emek["S"] < 2:
        uyari.append(f"yalnız {emek['S']} S fikir var; en az 2 olmalı (eleme.md 6. madde)")
    if emek["XL"] > 2:
        uyari.append(f"{emek['XL']} XL fikir var; en fazla 2 olmalı (eleme.md 6. madde)")

print(f"{yol}: {len(fs)} fikir, {len(hata)} hata, {len(uyari)} uyarı")
print("Paket: " + ", ".join(f"{PAKET[p][0]} {n}" for p, n in sorted(paket.items())))
print("Emek: " + ", ".join(f"{k} {emek[k]}" for k in EMEK if emek[k]))
for s in hata:
    print("HATA " + s)
for s in uyari:
    print("UYARI " + s)
sys.exit(1 if hata else 0)
