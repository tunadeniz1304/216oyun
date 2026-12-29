"""Paketlerin ham.json dosyalarını toplar, eksikleri ve benzerleri yazar.

python -X utf8 topla.py Builds/gelistirme/<ad> [--paket strateji,ses]
--paket verilirse yalnız o paketlerin tam olması beklenir. Sonuç <klasör>/ham-hepsi.json. Eleme elle yapılır.
"""
import json, re, sys
from collections import Counter
from itertools import combinations
from pathlib import Path

from ortak import EMEK, PAKET, TUR, abarti_uyarilari, eksikler, emek_uyarisi, tasima_uyarisi

AZ = 4  # bakış başına en az ham fikir
kok = Path(sys.argv[1])
beklenen = sys.argv[3].split(",") if len(sys.argv) > 3 and sys.argv[2] == "--paket" else list(PAKET)
if any(p not in PAKET for p in beklenen):
    sys.exit("Tanınmayan paket. Olanlar: " + ", ".join(PAKET))

hepsi, kusurlar, bakilmadi, sorun, abarti, tasima = [], [], [], 0, 0, 0
for p in PAKET:
    yol = kok / p / "ham.json"
    if not yol.exists():
        if p in beklenen:
            print(f"EKSİK PAKET {p}")
            sorun += 1
        continue
    v = json.loads(yol.read_text(encoding="utf-8"))
    for f in v["fikirler"]:
        f["paket"] = p
        for s in eksikler(f, False):
            print(f"HATA {p}/{f.get('id')}: {s}")
            sorun += 1
        uyarilar = abarti_uyarilari(f)
        if uyarilar:
            abarti += 1
            if p == "cilgin" or f.get("cilgin"):
                print(f"UYARI ABARTI (çılgın) {p}/{f.get('id')}: {', '.join(uyarilar)}")
            else:
                print(f"ABARTI {p}/{f.get('id')}: {', '.join(uyarilar)}")
                sorun += 1
        t = tasima_uyarisi(f)
        if t:
            tasima += 1
            print(f"UYARI TAŞINMA {p}/{f.get('id')}: {t}")
        e = emek_uyarisi(f)
        if e:
            print(f"UYARI EMEK {p}/{f.get('id')}: {e}")
        if any(x.get("id") == f.get("id") for x in hepsi):
            f["id"] = f"{p}-{f.get('id')}"
        hepsi.append(f)
    kusurlar += v.get("kusurlar", [])
    bakilmadi += v.get("bakilmadi", [])
    print(f"{p}: {len(v['fikirler'])} fikir, {sum(bool(f.get('ilham')) for f in v['fikirler'])} tanesi kaynaklı")
    if p in beklenen:
        n = Counter(f.get("bakis") for f in v["fikirler"])
        for b in range(PAKET[p][1], PAKET[p][2] + 1):
            if n[b] < AZ:
                print(f"EKSİK BAKIŞ {b} ({p}): {n[b]}/{AZ} fikir")
                sorun += 1


def kok_kelime(f):  # Türkçe ekler yüzünden kelimenin ilk beş harfi karşılaştırılır
    return {k[:5] for k in re.findall(r"\w{4,}", f"{f.get('baslik', '')} {f.get('ozet', '')}".replace("İ", "i").lower())}


kume = [kok_kelime(f) for f in hepsi]
benzer = []
for i, j in combinations(range(len(hepsi)), 2):
    ort = len(kume[i] & kume[j]) / (min(len(kume[i]), len(kume[j])) or 1)
    if ort >= .45:
        benzer.append((ort, i, j))
print(f"\nBenzer olabilecek {len(benzer)} çift (yalnız kelimeye bakar):")
for o, i, j in sorted(benzer, reverse=True)[:60]:
    print(f"  %{o * 100:.0f} {hepsi[i]['paket']}/{hepsi[i]['id']} ~ {hepsi[j]['paket']}/{hepsi[j]['id']}")

kalip = Counter()
for f in hepsi:
    m = " ".join(str(f.get(k, "")) for k in ("baslik", "ozet", "an")).replace("İ", "i").lower()
    if "yılda birkaç gece" in m:
        kalip["yılda birkaç gece"] += 1
    if re.search(r"bir gece.{0,80}(taşın|göç)", m):
        kalip["bir gece ... taşınır"] += 1
if kalip:
    print("\nKalıp sayısı: " + ", ".join(f"{k} {n}" for k, n in kalip.items()))
    if max(kalip.values(), default=0) > 2:
        print("UYARI KALIP TEKRARI: aynı kalıptan çok var; en fazla biri kalır (eleme.md)")

emek = Counter(f.get("emek") for f in hepsi)
print("\nEmek: " + ", ".join(f"{k} {emek[k]}" for k in EMEK if emek[k]))
if hepsi and not emek["S"]:
    print("UYARI: hiç S fikir yok; en az birkaçı tek dokunuşluk his olmalı")
if hepsi and (emek["L"] + emek["XL"]) > len(hepsi) * .5:
    print("UYARI: fikirlerin yarısından çoğu L/XL; küçük fikirleri de dene")

tur = Counter(t for f in hepsi for t in f.get("eglence_turu", []))
print("\nEğlence türleri: " + ", ".join(f"{TUR[t]} {tur[t]}" for t in TUR))
for t in TUR:
    if not tur[t]:
        print(f"BOŞ TÜR {TUR[t]}")
(kok / "ham-hepsi.json").write_text(json.dumps({"fikirler": hepsi, "kusurlar": kusurlar, "bakilmadi": bakilmadi}, ensure_ascii=False, indent=1), encoding="utf-8")
print(f"\nToplam {len(hepsi)} ham fikir, {sorun} sorun, {abarti} abartı, {tasima} taşınma şüphesi")
sys.exit(1 if sorun else 0)
