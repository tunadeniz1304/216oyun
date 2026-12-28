"""bulgular.json dosyasından tek dosyalık, beyaz temalı inceleme sayfası üretir.

python rapor.py Builds/inceleme/insa/bulgular.json   ->   aynı klasörde index.html
Gereken: Pillow. Fotoğraflar sayfanın içine gömülür, sayfa tek başına gönderilebilir.
"""
import base64
import html
import io
import json
import math
import sys
from pathlib import Path

from PIL import Image

KARAR = {
    "kaldir": ("Kaldır", "M5 12h14"),
    "sadelestir": ("Sadeleştir", "M4 7h16M7 12h10M10 17h4"),
    "derinlestir": ("Derinleştir", "M12 4v15M6 13l6 6 6-6"),
    "ekle": ("Ekle", "M12 5v14M5 12h14"),
    "duzelt": ("Düzelt", "M5 13l4 4L19 7"),
}
ONEM = {4: "Çok önemli", 3: "Önemli", 2: "Orta", 1: "Küçük"}
GRUP = {
    "yapabildikleri": "Oyuncunun yapabildikleri", "anlattiklari": "Oyunun anlattıkları", "kararlar": "Kararlar",
    "sayilar": "Sayılar ve sistemler", "zaman": "Zaman", "dunya": "Dünya", "saglamlik": "Karşılaştırma ve sağlamlık",
    "gorsel": "Görsel zevk", "canlilik": "Canlılık",
}
RENK = ["#257de0", "#c2571a", "#1f8a5b"]  # renk körlüğü için doğrulanmış üçlü
IS = {"S": "Küçük iş", "M": "Orta iş", "L": "Büyük iş"}
AYLAR = "Ocak Şubat Mart Nisan Mayıs Haziran Temmuz Ağustos Eylül Ekim Kasım Aralık".split()


def e(s):
    return html.escape(str(s or ""), quote=True)


def tarih(s):
    y, m, d = map(int, s.split("-"))
    return f"{d} {AYLAR[m - 1]} {y}"


def ikon(yol):
    return f'<svg viewBox="0 0 24 24" aria-hidden="true"><path d="{yol}"/></svg>'


def gom(im, kalite=82):
    b = io.BytesIO()
    im.save(b, "WEBP", quality=kalite)
    return "data:image/webp;base64," + base64.b64encode(b.getvalue()).decode()


def film(f, klasor):
    """Kareleri 3 sütunlu tek resme dizer; tıklanınca hareketli hali açılır."""
    kx, ky, kw, kh = f.get("kirp") or (0, 0, 100, 100)
    kareler = []
    for i in range(f["adet"]):
        im = Image.open(klasor / f'{f["kareler"]}_{i:02}.png').convert("RGB")
        W, H = im.size
        im = im.crop((round(kx * W / 100), round(ky * H / 100), round((kx + kw) * W / 100), round((ky + kh) * H / 100)))
        kareler.append(im.resize((900, round(im.height * 900 / im.width)), Image.LANCZOS))
    w, h = 480, round(kareler[0].height * 480 / 900)
    sec = [kareler[round(i * (len(kareler) - 1) / 5)] for i in range(6)] if len(kareler) > 6 else kareler
    sut = min(3, len(sec))
    dizi = Image.new("RGB", (sut * w + (sut - 1) * 6, -(-len(sec) // sut) * (h + 6) - 6), "white")
    for i, im in enumerate(sec):
        dizi.paste(im.resize((w, h), Image.LANCZOS), (i % sut * (w + 6), i // sut * (h + 6)))
    b = io.BytesIO()
    kareler[0].save(b, "WEBP", save_all=True, append_images=kareler[1:], duration=round(f["aralik"] * 1000), loop=0, quality=70)
    oynar = "data:image/webp;base64," + base64.b64encode(b.getvalue()).decode()
    return (f'<figure class="genis"><button type="button" class="buyut" data-film="{oynar}" aria-label="Kareleri oynat: {e(f["aciklama"])}">'
            f'<span class="kare"><img src="{gom(dizi)}" width="{dizi.width}" height="{dizi.height}" alt="{e(f["alt"])}"><span class="oynat">{ikon("M8 5v14l11-7z")}Oynat</span></span></button>'
            f'<figcaption>{e(f["aciklama"])} Kareler {str(f["aralik"]).replace(".", ",")} saniye arayla.</figcaption></figure>')


def tablo_ciz(t):
    v = set(t.get("vurgu", []))
    bas = "".join(f'<th scope="col">{e(x)}</th>' for x in t["sutunlar"])
    sat = "".join(f'<tr{" class=vurgu" if i in v else ""}>' + "".join(f"<td>{e(x)}</td>" for x in r) + "</tr>" for i, r in enumerate(t["satirlar"]))
    return (f'<figure class="genis veri"><figcaption>{e(t["baslik"])}</figcaption><div class="tablo dar" tabindex="0" role="region" aria-label="{e(t["baslik"])}">'
            f'<table><thead><tr>{bas}</tr></thead><tbody>{sat}</tbody></table></div><p class="kaynak">Kaynak: {e(t.get("kaynak", "belirtilmemiş"))}</p></figure>')


def say(v):
    return f"{v:,.0f}".replace(",", ".") if abs(v) >= 100 or v == int(v) else f"{v:.2f}".rstrip("0").rstrip(".").replace(".", ",")


def adimlar_eksen(lo, hi):
    ham = (hi - lo) / 4 or 1
    us = 10 ** math.floor(math.log10(ham))
    adim = next(k * us for k in (1, 2, 2.5, 5, 10) if k * us >= ham)
    a = math.floor(lo / adim) * adim
    return [a + i * adim for i in range(int(math.ceil((hi - a) / adim - 1e-9)) + 1)]


def grafik(g):
    W, H, L, R, T, B = 720, 300, 64, 130, 16, 44
    sr = g["seriler"][:3]
    xs = [p[0] for q in sr for p in q["noktalar"]]
    ys = [p[1] for q in sr for p in q["noktalar"]]
    x0, x1 = min(xs), max(xs)
    yt = adimlar_eksen(min(0, *ys), max(ys))
    xt = [t for t in adimlar_eksen(x0, x1) if x0 <= t <= x1]

    def X(v): return L + (v - x0) / ((x1 - x0) or 1) * (W - L - R)
    def Y(v): return H - B - (v - yt[0]) / ((yt[-1] - yt[0]) or 1) * (H - T - B)
    o = [f'<line class="izgara" x1="{L}" x2="{W - R}" y1="{Y(t):.1f}" y2="{Y(t):.1f}"/><text x="{L - 8}" y="{Y(t) + 4:.1f}" text-anchor="end">{say(t)}</text>' for t in yt]
    o += [f'<text x="{X(t):.1f}" y="{H - B + 18}" text-anchor="middle">{say(t)}</text>' for t in xt]
    o.append(f'<text x="{(L + W - R) / 2}" y="{H - 6}" text-anchor="middle">{e(g["x"])}</text>')
    if g.get("isaret"):
        x = X(g["isaret"]["x"])
        o.append(f'<line class="esik" x1="{x:.1f}" x2="{x:.1f}" y1="{T}" y2="{H - B}"/><text x="{x + 6:.1f}" y="{T + 10}">{e(g["isaret"]["ad"])}</text>')
    son = sorted(((Y(q["noktalar"][-1][1]), i) for i, q in enumerate(sr)))
    yer, once = {}, -99
    for y, i in son:
        once = yer[i] = max(y, once + 18)
    for i, q in enumerate(sr):
        n = q["noktalar"]
        o.append(f'<polyline fill="none" stroke="{RENK[i]}" points="{" ".join(f"{X(a):.1f},{Y(b):.1f}" for a, b in n)}"/>')
        o += [f'<circle cx="{X(a):.1f}" cy="{Y(b):.1f}" r="4" fill="{RENK[i]}"><title>{e(q["ad"])}: {say(a)} için {say(b)}</title></circle>' for a, b in n]
        o.append(f'<rect x="{W - R + 10}" y="{yer[i] - 5:.1f}" width="10" height="10" rx="2" fill="{RENK[i]}"/><text x="{W - R + 26}" y="{yer[i] + 4:.1f}">{e(q["ad"])}</text>')
    tum = sorted(set(xs))
    satir = [[say(x)] + [next((say(b) for a, b in q["noktalar"] if a == x), "") for q in sr] for x in tum]
    veri = "".join("<tr>" + "".join(f"<td>{c}</td>" for c in r) + "</tr>" for r in satir)
    bas = "".join(f'<th scope="col">{e(c)}</th>' for c in [g["x"], *(q["ad"] for q in sr)])
    return (f'<figure class="genis veri"><figcaption>{e(g["baslik"])} <span class="kaynak">Dikey eksen: {e(g["y"])}</span></figcaption>'
            f'<div class="tablo" tabindex="0" role="region" aria-label="{e(g["baslik"])}"><svg class="grafik" viewBox="0 0 {W} {H}" role="img" aria-label="{e(g["baslik"])}">{"".join(o)}</svg></div>'
            f'<details><summary>Sayıları göster</summary><div class="tablo dar" tabindex="0" role="region" aria-label="{e(g["baslik"])}, sayılar"><table><thead><tr>{bas}</tr></thead><tbody>{veri}</tbody></table></div></details>'
            f'<p class="kaynak">Kaynak: {e(g.get("kaynak", "belirtilmemiş"))}</p></figure>')


def foto(f, klasor):
    """Resmi kırpar, küçültür, gömer; işareti kırpılmış resme göre taşır."""
    im = Image.open(klasor / f["dosya"]).convert("RGB")
    W, H = im.size
    kx, ky, kw, kh = f.get("kirp") or (0, 0, 100, 100)
    kx, ky = max(0, kx), max(0, ky)
    kw, kh = min(kw, 100 - kx), min(kh, 100 - ky)
    im = im.crop((round(kx * W / 100), round(ky * H / 100), round((kx + kw) * W / 100), round((ky + kh) * H / 100)))
    if im.width > 1400:
        im = im.resize((1400, round(im.height * 1400 / im.width)), Image.LANCZOS)
    isaret = ""
    if f.get("isaret"):
        x, y, w, h = f["isaret"]
        x1, y1 = max(0, (x - kx) / kw * 100), max(0, (y - ky) / kh * 100)
        x2, y2 = min(100, (x + w - kx) / kw * 100), min(100, (y + h - ky) / kh * 100)
        if x2 > x1 and y2 > y1:
            isaret = f'<span class="isaret" style="left:{x1:.2f}%;top:{y1:.2f}%;width:{x2 - x1:.2f}%;height:{y2 - y1:.2f}%"></span>'
        else:
            print(f"UYARI: {f['dosya']} işareti kırpmanın dışında kalıyor")
    return (f'<figure><button type="button" class="buyut" aria-label="Fotoğrafı büyüt: {e(f["aciklama"])}">'
            f'<span class="kare"><img src="{gom(im)}" width="{im.width}" height="{im.height}" '
            f'alt="{e(f["alt"])}">{isaret}</span></button><figcaption>{e(f["aciklama"])}</figcaption></figure>')


def onem_isareti(n):
    return '<span class="cubuk" aria-hidden="true">' + "".join(f'<i class="{"dolu" if i < n else ""}"></i>' for i in range(4)) + "</span>"


def karar_etiketi(k):
    ad, yol = KARAR[k]
    return f'<span class="karar {k}">{ikon(yol)}{ad}</span>'


def bulgu(b, no, klasor):
    fl = b.get("fotolar", [])
    fotolar = "".join(foto(f, klasor) for f in fl) + "".join(film(f, klasor) for f in b.get("filmler", []))
    fotolar += "".join(grafik(g) for g in b.get("grafikler", [])) + "".join(tablo_ciz(t) for t in b.get("tablolar", []))
    ek = ""
    if b.get("benzer_oyun"):
        ek += f'<div><h3>Benzer oyunlarda</h3><p>{e(b["benzer_oyun"])}</p></div>'
    if b.get("tersi"):
        ek += f'<div><h3>Böyle kalması için en iyi gerekçe</h3><p>{e(b["tersi"])}</p></div>'
    if b.get("karar_notu"):
        ek += f'<div><h3>Ekip kararıyla ilişkisi</h3><p>{e(b["karar_notu"])}</p></div>'
    adimlar = "".join(f"<li>{e(a)}</li>" for a in b.get("adimlar", []))
    kanit = "".join(f'<li><code>{e(k["yer"])}</code><span>{e(k["not"])}</span></li>' for k in b["kanit"])
    kurallar = "".join(f'<li><b>{e(k["kod"])}</b> {e(k["ad"])}</li>' for k in b["kurallar"])
    supheli = '<span class="supheli">Emin değiliz, elle bakılmalı</span>' if b.get("guven") == "elle bak" else ""
    i = e(b["id"])
    grup_ad = "<span>" + GRUP[b["grup"]] + "</span>" if b.get("grup") in GRUP else ""
    return f'''
<article class="bulgu" id="b-{i}" data-karar="{e(b["karar"])}" data-grup="{e(b.get("grup"))}" data-id="{i}" aria-labelledby="t-{i}">
  <p class="ust"><span class="no">{no}</span>{karar_etiketi(b["karar"])}<span class="onem">{onem_isareti(b["onem"])}{ONEM[b["onem"]]}</span><span>{IS[b["is"]]}</span>{grup_ad}{supheli}</p>
  <h2 id="t-{i}">{e(b["baslik"])}</h2>
  <div class="fotolar adet{min(len(fl), 2)}">{fotolar}</div>
  <div class="metin">
    <div><h3>Ne oluyor</h3><p>{e(b["ne_oluyor"])}</p></div>
    <div><h3>Neden sorun</h3><p>{e(b["neden_sorun"])}</p></div>
    <div class="oneri"><h3>Ne yapalım</h3><p>{e(b["oneri"])}</p></div>
  </div>
  <details><summary>Gerekçeler ve kanıt</summary><div class="ayrinti">{ek}
    {f"<div><h3>Kendin görmek için</h3><ol>{adimlar}</ol></div>" if adimlar else ""}
    <div><h3>Kaldığı kurallar</h3><ul class="kurallar">{kurallar}</ul></div>
    <div class="genis"><h3>Kodda nerede</h3><ul class="kanit">{kanit}</ul></div></div></details>
  <fieldset class="cevap"><legend>Sence?</legend>
    <label><input type="radio" name="c-{i}" value="evet"><span>Katılıyorum</span></label>
    <label><input type="radio" name="c-{i}" value="hayir"><span>Katılmıyorum</span></label>
    <label class="not"><span>Not (isteğe bağlı)</span><input type="text" name="n-{i}" autocomplete="off"></label>
  </fieldset>
</article>'''


CSS = """
:root{color-scheme:light;--zemin:#fff;--yuzey:#f4f7f6;--yazi:#16211c;--soluk:#47564f;--cizgi:#d9e1dd;--kenar:#6f7d77;--ana:#125c45;--ana-koyu:#0c4333;
--kirmizi:#a3271c;--kahve:#7a4600;--mavi:#1b57a0;--mor:#5b3a97;--isaret:#e0251b;--aralik:clamp(1rem,4vw,2.5rem)}
*{box-sizing:border-box}
html{scroll-padding-top:4.5rem}
body{margin:0;background:var(--zemin);color:var(--yazi);font:1.0625rem/1.6 "Segoe UI Variable Text","Segoe UI",system-ui,-apple-system,"Helvetica Neue",Arial,sans-serif;overflow-wrap:break-word}
h1,h2,h3,p,ul,ol,figure{margin:0}
h1,h2{font-family:"Segoe UI Variable Display","Segoe UI",system-ui,-apple-system,"Helvetica Neue",Arial,sans-serif;line-height:1.2;text-wrap:balance}
h1{font-size:clamp(1.75rem,1.2rem + 2.2vw,2.75rem);font-weight:650;letter-spacing:-.02em}
h2{font-size:clamp(1.35rem,1.1rem + 1vw,1.85rem);font-weight:650;letter-spacing:-.012em}
h3{font-size:.9375rem;font-weight:650;color:var(--soluk);margin-bottom:.25rem}
a{color:var(--ana)}
:focus-visible{outline:3px solid var(--mavi);outline-offset:3px;border-radius:4px}
.atla{position:absolute;top:.5rem;inset-inline-start:.5rem;transform:translateY(-300%);background:var(--zemin);padding:.75rem 1rem;z-index:9}.atla:focus{transform:none}
.orta{max-width:78rem;margin:0 auto;padding:0 var(--aralik)}
header{padding:clamp(2rem,6vw,4rem) 0 2rem}
header .orta>p{max-width:46rem;margin-top:1rem}
.sonuc{font-size:1.25rem;line-height:1.5}
.kunye{color:var(--soluk);font-size:1rem}
.cubukust{position:sticky;top:0;background:var(--zemin);border-block:1px solid var(--cizgi);z-index:5}
.suzgec{display:flex;gap:.5rem;padding-block:.625rem;overflow-x:auto;scrollbar-width:thin}
button{font:inherit;color:inherit;cursor:pointer}
.suzgec button{flex:none;display:flex;align-items:center;gap:.4rem;min-height:2.75rem;padding:.25rem .9rem;background:var(--zemin);border:1px solid var(--kenar);border-radius:.5rem}
.suzgec button:hover{background:var(--yuzey)}
.suzgec button[aria-pressed=true]{background:var(--ana);border-color:var(--ana);color:#fff;font-weight:600}
svg{width:1.1rem;height:1.1rem;fill:none;stroke:currentColor;stroke-width:2.6;stroke-linecap:round;stroke-linejoin:round;flex:none}
.govde{display:grid;gap:3rem;padding-block:2rem 3rem}
.dizin ol{list-style:none;padding:0;display:grid}
.dizin a{display:grid;grid-template-columns:1.75rem 1fr;gap:.25rem;padding:.55rem .5rem;color:var(--yazi);text-decoration:none;border-radius:.375rem;font-size:.9688rem;line-height:1.4}
.dizin a:hover{background:var(--yuzey);text-decoration:underline}
.dizin b{color:var(--soluk);font-weight:600;font-variant-numeric:tabular-nums}
.bulgu{padding-block:3rem;border-top:1px solid var(--cizgi)}
.bulgu:first-of-type{border-top:0;padding-top:0}
.ust{display:flex;flex-wrap:wrap;align-items:center;gap:.4rem 1.1rem;color:var(--soluk);font-size:.9688rem;margin-bottom:.6rem}
.no{font-weight:650;color:var(--yazi);font-variant-numeric:tabular-nums}
.karar{display:inline-flex;align-items:center;gap:.35rem;font-weight:650}
.kaldir{color:var(--kirmizi)}.sadelestir{color:var(--kahve)}.derinlestir{color:var(--mavi)}.ekle{color:var(--ana)}.duzelt{color:var(--mor)}
.onem{display:inline-flex;align-items:center;gap:.45rem}
.cubuk{display:inline-flex;gap:3px}.cubuk i{width:.55rem;height:.9rem;border:1px solid var(--kenar);border-radius:2px}.cubuk i.dolu{background:var(--yazi);border-color:var(--yazi)}
.supheli{color:var(--kahve);font-weight:600}
.fotolar{display:grid;gap:1.25rem;margin-top:1.25rem;align-items:start}
.buyut{display:block;width:100%;padding:0;border:0;background:none;cursor:zoom-in}
.kare{position:relative;display:block;border-radius:.5rem;overflow:hidden;border:1px solid var(--cizgi)}
.kare img{display:block;width:100%;height:auto}
.isaret{position:absolute;border:3px solid var(--isaret);border-radius:.375rem;box-shadow:0 0 0 2px #fff,inset 0 0 0 1.5px #fff}
figcaption{color:var(--soluk);font-size:.9688rem;line-height:1.45;margin-top:.5rem;max-width:60ch}
.metin{display:grid;gap:1.25rem;margin-top:1.5rem}
.metin p,.ayrinti p{max-width:65ch}
.oneri{background:var(--yuzey);border-radius:.5rem;padding:1rem 1.15rem}.oneri h3{color:var(--ana)}
details{margin-top:1.25rem}
summary{cursor:pointer;min-height:2.75rem;display:flex;align-items:center;gap:.5rem;width:fit-content;color:var(--ana);font-weight:600;list-style:none}
summary::-webkit-details-marker{display:none}
summary::before{content:"";width:.5rem;height:.5rem;border:solid;border-width:0 2px 2px 0;transform:rotate(-45deg);margin-inline:.2rem}
details[open]>summary::before{transform:rotate(45deg)}
summary:hover{text-decoration:underline}
.ayrinti{display:grid;gap:1.25rem;padding-top:.5rem}
.ayrinti ol,.ayrinti ul{padding-inline-start:1.25rem}
.kanit li{margin-bottom:.5rem}.kanit code{display:block}
code{font:.9rem/1.5 "Cascadia Mono",Consolas,ui-monospace,monospace;overflow-wrap:anywhere}
.cevap{display:flex;flex-wrap:wrap;gap:.75rem;align-items:end;border:0;padding:0;margin:1.5rem 0 0;min-width:0}
.cevap legend{font-weight:650;padding:0;margin-bottom:.4rem}
.cevap label:not(.not){display:flex;align-items:center;gap:.5rem;min-height:2.75rem;padding:.25rem 1rem;border:1px solid var(--kenar);border-radius:.5rem}
.cevap label:not(.not):hover{background:var(--yuzey)}
.cevap label:has(:checked){border-color:var(--ana);box-shadow:inset 0 0 0 1px var(--ana);font-weight:600}
input[type=radio]{accent-color:var(--ana);width:1.5rem;height:1.5rem;margin:0}
.not{flex:1 1 14rem;font-size:.9688rem;color:var(--soluk)}
.not input{display:block;width:100%;min-height:2.75rem;font:inherit;color:var(--yazi);background:var(--zemin);border:1px solid var(--kenar);border-radius:.5rem;padding:.25rem .75rem;margin-top:.2rem}
.grupsec{flex:none;display:flex;align-items:center;gap:.5rem;margin-inline-start:.5rem}
select{font:inherit;color:inherit;min-height:2.75rem;padding:.25rem .6rem;background:var(--zemin);border:1px solid var(--kenar);border-radius:.5rem}
.dizin summary{color:var(--yazi);width:100%}.dizin details{margin:0}
.ilk{padding-bottom:3rem}.ilk>p,.ilk span{color:var(--soluk)}.ilk ol{padding-inline-start:1.5rem;margin-top:.75rem}.ilk li{padding-block:.3rem}.ilk a{display:inline-block;min-height:1.5rem}
.genis{grid-column:1/-1}.veri figcaption{color:var(--yazi);font-weight:600;font-size:1.0625rem;margin:0 0 .5rem}.kaynak{color:var(--soluk);font-size:.9375rem;font-weight:400;margin-top:.4rem;overflow-wrap:anywhere}
.dar{margin-top:0}.dar table{min-width:0}.vurgu td{background:#fdf0ee;font-weight:600}.dar td,.dar th{padding-inline:.6rem}
.grafik{width:100%;min-width:34rem;height:auto;stroke:none;fill:none}.grafik text{fill:var(--soluk);font-size:14px}.grafik polyline{stroke-width:2;stroke-linejoin:round}.izgara{stroke:var(--cizgi);stroke-width:1}.esik{stroke:var(--soluk);stroke-width:1.5;stroke-dasharray:6 4}.grafik circle{stroke:#fff;stroke-width:2}
.oynat{position:absolute;left:.75rem;bottom:.75rem;display:flex;align-items:center;gap:.4rem;background:#fff;color:var(--yazi);border:1px solid var(--kenar);border-radius:.5rem;padding:.35rem .8rem;font-weight:600}.oynat svg{fill:currentColor}
.bos{padding-block:2rem}
.govde,.fotolar,.metin,.ayrinti,.liste{grid-template-columns:minmax(0,1fr)}
.bolum{border-top:1px solid var(--cizgi);padding-block:3rem}
.bolum>p{max-width:65ch;margin-top:.5rem;color:var(--soluk)}
.liste{display:grid;gap:1.25rem 2.5rem;margin-top:1.25rem;padding:0;list-style:none}
.liste p{max-width:60ch}.liste h3{color:var(--yazi);font-size:1.0625rem}
.ana{min-height:3rem;padding:.5rem 1.25rem;background:var(--ana);color:#fff;border:1px solid var(--ana);border-radius:.5rem;font-weight:600}
.ana:hover{background:var(--ana-koyu)}
.gonder{display:flex;flex-wrap:wrap;align-items:center;gap:1rem;margin-top:1.25rem}
#metin{width:100%;min-height:9rem;font:inherit;margin-top:1rem;padding:.75rem;border:1px solid var(--kenar);border-radius:.5rem;color:var(--yazi);background:var(--zemin)}
.tablo{overflow-x:auto;margin-top:1rem;position:relative}
table{border-collapse:collapse;width:100%;min-width:52rem;font-size:.9688rem;line-height:1.45}
th,td{text-align:start;vertical-align:top;padding:.6rem .9rem .6rem 0;border-bottom:1px solid var(--cizgi)}th{color:var(--soluk);font-weight:650;border-color:var(--kenar)}
dialog{border:0;padding:0;background:var(--zemin);width:min(96vw,1700px);max-width:none;max-height:96vh;border-radius:.5rem}
dialog::backdrop{background:rgb(10 20 16/.75)}
dialog .icerik{padding:.75rem}
dialog .basi{display:flex;justify-content:space-between;align-items:center;gap:1rem;margin-bottom:.75rem}
dialog button{min-height:2.75rem;padding:.25rem 1rem;background:var(--zemin);border:1px solid var(--kenar);border-radius:.5rem}
[hidden]{display:none!important}
@media(min-width:48rem){.metin{grid-template-columns:repeat(2,minmax(0,1fr))}.oneri{grid-column:1/-1}.ayrinti,.liste{grid-template-columns:repeat(2,minmax(0,1fr));column-gap:2.5rem}.genis{grid-column:1/-1}.adet2{grid-template-columns:repeat(2,minmax(0,1fr))}.adet2 figure:last-child:nth-child(odd){grid-column:1/-1}.adet2 .genis{grid-column:1/-1}}
@media(min-width:70rem){.govde{grid-template-columns:17rem minmax(0,1fr)}.dizin{position:sticky;top:5rem;align-self:start;max-height:calc(100vh - 6rem);overflow-y:auto}}
@media(prefers-contrast:more){:root{--soluk:#24302b;--cizgi:#4b5852;--kenar:#33403a;--ana:#0a4030;--kirmizi:#7c160d;--kahve:#583200;--mavi:#0e3f7d;--mor:#43256f}.ana,.suzgec button[aria-pressed=true]{background:var(--zemin);color:var(--yazi);border:3px solid var(--yazi)}}
@media(forced-colors:active){.suzgec button[aria-pressed=true],.ana{border:3px solid Highlight}.cubuk i.dolu{background:CanvasText;forced-color-adjust:none}.isaret{border-color:Highlight}a,summary,.buyut,.tablo{border:1px solid ButtonBorder}}
@media(prefers-reduced-motion:no-preference){html{scroll-behavior:smooth}}
@media print{.cubukust,.dizin,.cevap,.gonder,#metin{display:none}.bulgu{break-inside:avoid}}
"""

JS = """
(function(){
var ANAHTAR='game-review:'+document.body.dataset.ad, kayit={};
try{kayit=JSON.parse(localStorage.getItem(ANAHTAR))||{}}catch(_){}
function yaz(){try{localStorage.setItem(ANAHTAR,JSON.stringify(kayit))}catch(_){}}
var bulgular=[].slice.call(document.querySelectorAll('.bulgu'));
var dugmeler=[].slice.call(document.querySelectorAll('.suzgec button')), bos=document.querySelector('.bos'), durum=document.getElementById('durum');
var grupSec=document.getElementById('grup'),secili='';
function suz(k){
  var n=0,g=grupSec?grupSec.value:'';secili=k;
  bulgular.forEach(function(b){var ac=(!k||b.dataset.karar===k)&&(!g||b.dataset.grup===g);b.hidden=!ac;if(ac)n++;
    document.querySelector('.dizin a[href="#'+b.id+'"]').parentNode.hidden=!ac});
  dugmeler.forEach(function(d){d.setAttribute('aria-pressed',String(d.dataset.karar===k))});
  bos.hidden=n>0;durum.textContent=n+' bulgu gösteriliyor';
}
dugmeler.forEach(function(d){d.addEventListener('click',function(){suz(d.dataset.karar)})});
if(grupSec)grupSec.addEventListener('change',function(){suz(secili)});
[].slice.call(document.querySelectorAll('.ilk a')).forEach(function(a){a.addEventListener('click',function(){if(grupSec)grupSec.value='';suz('')})});
document.getElementById('hepsi').addEventListener('click',function(){if(grupSec)grupSec.value='';suz('')});

var sayi=document.getElementById('sayi');
function say(){
  var n=bulgular.filter(function(b){return (kayit[b.dataset.id]||{}).c}).length;
  sayi.textContent=n?bulgular.length+' bulgunun '+n+' tanesine cevap verdin.':'Henüz cevap vermedin. Her bulgunun altında iki seçenek var.';
}
bulgular.forEach(function(b){
  var id=b.dataset.id,k=kayit[id]||{};
  b.querySelectorAll('input[type=radio]').forEach(function(r){r.checked=k.c===r.value;
    r.addEventListener('change',function(){kayit[id]=Object.assign(kayit[id]||{},{c:r.value});yaz();say()})});
  var n=b.querySelector('input[type=text]');n.value=k.n||'';
  n.addEventListener('input',function(){kayit[id]=Object.assign(kayit[id]||{},{n:n.value});yaz()});
});
say();
document.getElementById('kopyala').addEventListener('click',function(){
  var m='game-review cevapları: '+document.body.dataset.ad+'\\n';
  bulgular.forEach(function(b){var k=kayit[b.dataset.id];if(!k||!k.c&&!k.n)return;
    m+='- '+(k.c==='evet'?'DOĞRU':k.c==='hayir'?'YANLIŞ':'NOT')+' ['+b.dataset.id+'] '+b.querySelector('h2').textContent+(k.n?' | '+k.n:'')+'\\n'});
  var alan=document.getElementById('metin');alan.value=m;alan.hidden=false;
  var bilgi=document.getElementById('bilgi');
  function elle(){alan.focus();alan.select();bilgi.textContent='Kopyalanamadı. Seçili metni Ctrl+C ile kopyala.'}
  if(navigator.clipboard)navigator.clipboard.writeText(m).then(function(){bilgi.textContent='Kopyalandı. Claude\\'a yapıştır.'},elle);else elle();
});
var pencere=document.querySelector('dialog'),yer=pencere.querySelector('.yer'),ad=pencere.querySelector('.basi p');
document.querySelectorAll('.buyut').forEach(function(d){d.addEventListener('click',function(){
  var k=d.querySelector('.kare').cloneNode(true);if(d.dataset.film){k.querySelector('.oynat').remove();k.querySelector('img').src=d.dataset.film;k.querySelector('img').removeAttribute('height')}yer.replaceChildren(k);ad.textContent=d.parentNode.querySelector('figcaption').textContent;pencere.showModal()})});
pencere.querySelector('button').addEventListener('click',function(){pencere.close()});
pencere.addEventListener('click',function(o){if(o.target===pencere)pencere.close()});
})();
"""


def sayfa(v, klasor):
    sira = {g: i for i, g in enumerate(GRUP)}
    bs = sorted(v["bulgular"], key=lambda b: (sira.get(b.get("grup"), 99), -b["onem"], "SML".index(b["is"])))
    if len({b["id"] for b in bs}) != len(bs):
        sys.exit("HATA: aynı id iki kez kullanılmış")
    for b in bs:
        if b["karar"] not in KARAR or b["onem"] not in ONEM or b["is"] not in IS or not any(b.get(k) for k in ("fotolar", "filmler", "tablolar", "grafikler")) or not b.get("kanit"):
            sys.exit(f"HATA: {b.get('id')}: karar, önem, iş, fotoğraf ya da kanıt eksik")
    say = {k: sum(b["karar"] == k for b in bs) for k in KARAR}
    suzgec = f'<button type="button" id="s-hepsi" data-karar="" aria-pressed="true">Hepsi {len(bs)}</button>' + "".join(
        f'<button type="button" id="s-{k}" data-karar="{k}" aria-pressed="false">{ikon(KARAR[k][1])}{KARAR[k][0]} {n}</button>' for k, n in say.items() if n)
    gruplar = [g for g in GRUP if any(b.get("grup") == g for b in bs)]

    def satirlar(g):
        return "".join(f'<li><a href="#b-{e(b["id"])}"><b>{i}</b><span>{e(b["baslik"])}</span></a></li>' for i, b in enumerate(bs, 1) if g is None or b.get("grup") == g)
    if len(gruplar) > 1:
        dizin = "".join(f'<details{" open" if k == 0 else ""}><summary>{GRUP[g]} ({sum(b.get("grup") == g for b in bs)})</summary><ol>{satirlar(g)}</ol></details>' for k, g in enumerate(gruplar))
        suzgec += '<label class="grupsec"><span>Grup</span><select id="grup"><option value="">Hepsi</option>' + "".join(f'<option value="{g}">{GRUP[g]}</option>' for g in gruplar) + "</select></label>"
    else:
        dizin = f"<ol>{satirlar(None)}</ol>"
    once = sorted((b for b in bs if b["onem"] >= 3), key=lambda b: (-b["onem"], "SML".index(b["is"])))[:10]
    ilk = ""
    if len(gruplar) > 1 and once:
        ilk = ('<section class="ilk"><h2>Önce bunlar</h2><p>Oyuncuya etkisi en büyük, işi en küçük olanlar.</p><ol>' +
               "".join(f'<li><a href="#b-{e(b["id"])}">{e(b["baslik"])}</a> <span>{KARAR[b["karar"]][0]}, {IS[b["is"]].lower()}</span></li>' for b in once) + "</ol></section>")
    no = {b["id"]: i for i, b in enumerate(bs, 1)}
    govde = "".join(bulgu(b, i, klasor) for i, b in enumerate(bs, 1))

    def bolum(baslik, alt, ic):
        return f'<section class="bolum"><h2>{baslik}</h2>{f"<p>{alt}</p>" if alt else ""}{ic}</section>' if ic else ""

    iyi = "".join(f'<li><h3>{e(x["baslik"])}</h3><p>{e(x["neden"])}</p></li>' for x in v.get("iyi", []))
    sor = "".join(f'<li><h3>{e(x["dene"])}</h3><p>{e(x["bak"])}</p></li>' for x in v.get("sor", []))
    bak = "".join(f"<li><p>{e(x)}</p></li>" for x in v.get("bakilmadi", []))

    def sonuc(r):
        if r.get("bulgu") in no:
            return f'<a href="#b-{e(r["bulgu"])}">Bulgu {no[r["bulgu"]]}</a>'
        return e(r["sonuc"])

    satir = "".join(f'<tr><td>{e(r["yer"])}</td><td>{e(r["kontrol"])}</td><td>{e(r["olcek"])}</td><td>{e(r["degistirdigi"])}</td><td>{sonuc(r)}</td></tr>'
                    for r in v.get("envanter", []))
    tablo = (f'<details><summary>Bakılan {len(v.get("envanter", []))} kontrolün tamamı</summary><div class="tablo" tabindex="0" role="region" aria-label="Bakılan kontroller">'
             f'<table><thead><tr><th scope="col">Yer</th><th scope="col">Kontrol</th><th scope="col">Ölçek</th><th scope="col">Neyi değiştiriyor</th><th scope="col">Sonuç</th></tr></thead>'
             f'<tbody>{satir}</tbody></table></div></details>') if satir else ""
    baslik = f'{e(v["oyun"])}, {e(v["kapsam"][0].lower() + v["kapsam"][1:])} incelemesi'
    return f'''<!DOCTYPE html>
<html lang="tr"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>{baslik}</title><style>{CSS}</style></head>
<body data-ad="{e(klasor.name)} {e(v["surum"])}">
<a class="atla" href="#icerik">Bulgulara geç</a>
<header><div class="orta"><h1>{baslik}</h1><p class="sonuc">{e(v["sonuc"])}</p>
<p class="kunye">{e(v["nasil"])} {tarih(v["tarih"])}, sürüm {e(v["surum"])}.</p></div></header>
<div class="cubukust"><div class="orta suzgec" role="group" aria-label="Karara göre süz">{suzgec}</div></div>
<p id="durum" class="atla" role="status"></p>
<div class="orta"><div class="govde">
<nav class="dizin" aria-label="Bulgular">{dizin}</nav>
<main id="icerik">{ilk}{govde}
<div class="bos" hidden><p>Bu seçimde bulgu yok.</p><button type="button" class="ana" id="hepsi">Hepsini göster</button></div>
<section class="bolum"><h2>Cevaplarını gönder</h2><p id="sayi"></p><div class="gonder"><button type="button" class="ana" data-primary id="kopyala">Cevapları kopyala</button><p id="bilgi" role="status"></p></div>
<textarea id="metin" hidden readonly aria-label="Cevapların"></textarea></section>
{bolum("İyi olanlar", "Bunlara dokunulmasın.", f'<ul class="liste">{iyi}</ul>' if iyi else "")}
{bolum("Oynayarak bakılacaklar", "Bunları ancak elle oynayan biri söyleyebilir.", f'<ul class="liste">{sor}</ul>' if sor else "")}
{bolum("Bakılmayanlar", "", f'<ul class="liste">{bak}</ul>' if bak else "")}
{bolum("Döküm", "Oyuncunun bu bölümde dokunabildiği her şey ve sonucu.", tablo)}
</main></div></div>
<dialog aria-label="Büyük fotoğraf"><div class="icerik"><div class="basi"><p></p><button type="button">Kapat</button></div><div class="yer"></div></div></dialog>
<script>{JS}</script></body></html>'''


if __name__ == "__main__":
    yol = Path(sys.argv[1]).resolve()
    veri = json.loads(yol.read_text(encoding="utf-8"))
    cikti = yol.parent / "index.html"
    cikti.write_text(sayfa(veri, yol.parent), encoding="utf-8")
    print(f"{cikti}  {len(veri['bulgular'])} bulgu, {cikti.stat().st_size / 1e6:.1f} MB")
