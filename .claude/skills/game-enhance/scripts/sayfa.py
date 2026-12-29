"""fikirler.json dosyasından tek dosyalık, beyaz temalı fikir sayfası üretir.

python -X utf8 sayfa.py Builds/gelistirme/<ad>/fikirler.json   ->   aynı klasörde index.html
Ara bakış, elemeden önce: sayfa.py Builds/gelistirme/<ad>/<paket>/ham.json   ->   o klasörde puansız index.html
Gereken: Pillow. Görünüm ve fotoğraf işleri game-review'un rapor.py dosyasından gelir, iki sayfa aynı aileden kalır.
"""
import base64, json, re, subprocess, sys
from datetime import date
from pathlib import Path

from ortak import EMEK, PAKET, TUR, eksikler

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "game-review" / "scripts"))
from rapor import CSS as TEMEL, e, film, foto, tarih  # noqa: E402

BOLUM = {"yakin": "Yakında yapılır", "buyuk": "Büyük iş", "cilgin": "Çılgın"}
PUAN = {"eglence": "Eğlence", "ozgunluk": "Özgünlük", "uyum": "Uyum"}


def toplam(f):
    if not f.get("puan"):  # ham fikir
        return 0
    p = f["puan"]
    return 2 * p["eglence"] + p["ozgunluk"] + p["uyum"]


def bolum(f):
    return "cilgin" if f.get("cilgin") else "yakin" if f["emek"] in "SM" else "buyuk"


def taslak(t, klasor):
    yol = klasor / t["dosya"]
    if yol.suffix.lower() == ".svg":
        ham = yol.read_bytes()
        metin = ham.decode("utf-8", "replace")
        if re.search(r"<script|<foreignObject|\bon\w+\s*=|(?:href|src)\s*=\s*[\"'](?!#|data:image/)", metin, re.I):
            sys.exit(f"HATA: {t['dosya']} içinde betik ya da dış adres var")
        ust = f'data:image/svg+xml;base64,{base64.b64encode(ham).decode()}'
        if t.get("zemin"):  # taslak bugünkü fotoğrafın üstüne biner
            return foto({"dosya": t["zemin"], "aciklama": t["aciklama"], "alt": t["alt"]}, klasor).replace(
                "</span></button>", f'<img class="ust-katman" src="{ust}" alt=""></span></button>', 1).replace('<span class="kare">', '<span class="kare"><b class="etiket">Taslak</b>', 1)
        img = (f'<figure><button type="button" class="buyut" aria-label="Taslağı büyüt: {e(t["aciklama"])}"><span class="kare">'
               f'<img src="data:image/svg+xml;base64,{base64.b64encode(ham).decode()}" alt="{e(t["alt"])}"></span></button>'
               f'<figcaption>{e(t["aciklama"])}</figcaption></figure>')
    else:
        img = foto(t, klasor)
    return img.replace('<span class="kare">', '<span class="kare"><b class="etiket">Taslak</b>', 1)


def kart(f, ad, klasor):
    i, b = e(f["id"]), bolum(f)
    gor = [foto(x, klasor).replace('<span class="kare">', '<span class="kare"><b class="etiket">Bugün</b>', 1) for x in f.get("fotolar", [])]
    gor += [film(x, klasor).replace('class="genis"', '', 1) for x in f.get("filmler", [])]
    if f.get("taslak"):
        gor.append(taslak(f["taslak"], klasor))
    ilham = "".join("<li>" + (f'<a href="{e(x["adres"])}" rel="noreferrer" target="_blank">{e(x["ad"])}</a>' if x.get("adres") else e(x["ad"])) +
                    (f'<span>. {e(x["ne"])}</span>' if x.get("ne") else "") + "</li>" for x in f.get("ilham", []))
    bag = "".join(f'<li><a href="#f-{e(x)}" data-git="{e(x)}">{e(ad[x])}</a></li>' for x in f.get("guclendirir", []))
    dok = "".join(f"<li><code>{e(x)}</code></li>" for x in f.get("dokunur", []))
    ham = not f.get("puan")
    puan = "" if ham else "".join(f"<li>{PUAN[k]} <b>{f['puan'][k]}/5</b></li>" for k in PUAN)
    metin = "" if ham else f'''
    <div><h3>Nasıl çalışır</h3><ol>{"".join(f"<li>{e(x)}</li>" for x in f["nasil_calisir"])}</ol></div>
    <div><h3>Bugün ne var</h3><p>{e(f["bugun"])}</p><h3 class="ara">Oyuna ne katar</h3><p>{e(f["neden"])}</p></div>'''
    deneme = "" if ham else f'''
    <div><h3>En küçük deneme</h3><p>{e(f["ilk_deneme"])}</p></div>
    <div><h3>Neden tutmayabilir</h3><p>{e(f["risk"])}</p></div>'''
    return f'''
<article class="bulgu" id="f-{i}" data-id="{i}" data-bolum="{b}" data-paket="{f["paket"]}" data-puan="{toplam(f)}" aria-labelledby="t-{i}" hidden>
  <p class="ust"><span class="karar b-{b}">{BOLUM[b]}</span><span>{PAKET[f["paket"]][0]}</span><span>{EMEK[f["emek"]]}</span>{"" if ham else f"<span>Puan <b>{toplam(f)}</b>/20</span>"}</p>
  <h2 id="t-{i}" tabindex="-1">{e(f["baslik"])}</h2>
  <p class="ozet">{e(f["ozet"])}</p>
  {f'<div class="fotolar adet{min(len(gor), 2)}">{"".join(gor)}</div>' if gor else ""}
  <div class="metin">
    <div class="oneri"><h3>Oyuncunun yaşayacağı an</h3><p>{e(f["an"])}</p></div>{metin}
  </div>
  <details><summary>{"Kaynak" if ham else "İlk deneme, risk ve kaynak"}</summary><div class="ayrinti">{deneme}
    <div><h3>İlham</h3>{f"<ul>{ilham}</ul>" if ilham else "<p>Kaynak yok, kendi fikrimiz.</p>"}</div>
    <div><h3>{"Tür" if ham else "Puan (tahmin)"}</h3>{f"<ul>{puan}</ul>" if puan else ""}<p class="kaynak">Eğlence türü: {", ".join(TUR[t] for t in f["eglence_turu"])}. Bakış {f["bakis"]}.</p></div>
    {f"<div><h3>Bununla güçlenir</h3><ul>{bag}</ul></div>" if bag else ""}
    {f"<div><h3>Dokunacağı dosyalar</h3><ul>{dok}</ul></div>" if dok else ""}</div></details>
  <fieldset class="cevap"><legend>Ne dersin?</legend>
    <label><input type="radio" name="c-{i}" value="İSTİYORUM"><span>İstiyorum</span></label>
    <label><input type="radio" name="c-{i}" value="BELKİ"><span>Belki</span></label>
    <label><input type="radio" name="c-{i}" value="HAYIR"><span>Hayır</span></label>
    <label class="not"><span>Not (isteğe bağlı)</span><input type="text" name="n-{i}" autocomplete="off"></label>
  </fieldset>
</article>'''


CSS = TEMEL + """
.b-yakin{color:var(--ana)}.b-buyuk{color:var(--mavi)}.b-cilgin{color:var(--mor)}
.bulgu{padding-block:2.5rem}.ozet{font-size:1.1875rem;max-width:62ch;margin-top:.6rem}
.metin ol,.liste ul{padding-inline-start:1.25rem}.ara{margin-top:1rem}
.metin .oneri{grid-column:1/-1}
.etiket{position:absolute;top:.6rem;left:.6rem;z-index:1;background:#fff;color:var(--yazi);border:1px solid var(--kenar);border-radius:.375rem;padding:.1rem .6rem;font-size:.9375rem}
.kare .ust-katman{position:absolute;inset:0;width:100%;height:100%}
.secim{display:flex;flex-wrap:wrap;gap:.5rem 1rem;align-items:center;padding-block:.625rem}
.secim label{display:flex;align-items:center;gap:.5rem}
.adet{color:var(--soluk);margin:0 0 1.5rem}
.sayfalar{display:flex;flex-wrap:wrap;gap:1rem;align-items:center;justify-content:center;padding-block:1.5rem 3rem}
.sayfalar button{min-height:2.75rem;padding:.25rem 1.1rem;background:var(--zemin);border:1px solid var(--kenar);border-radius:.5rem}
.sayfalar button:hover:not(:disabled){background:var(--yuzey)}.sayfalar button:disabled{color:var(--soluk);border-style:dashed;cursor:default}
.icerik1{max-width:62rem;margin:0 auto;padding:2rem var(--aralik) 3rem}
@media(max-width:47.99rem){.cubukust{position:static}html{scroll-padding-top:1rem}}
@media(max-width:30rem){.secim label{flex:1 1 100%;justify-content:space-between}.secim select{max-width:65%}}
@media print{.bulgu[hidden]{display:block!important}.sayfalar{display:none}}
"""

JS = """
(function(){
var BOY=8,ANAHTAR='game-enhance:'+document.body.dataset.ad,kayit={},sayfa=0;
try{kayit=JSON.parse(localStorage.getItem(ANAHTAR))||{}}catch(_){}
function yaz(){try{localStorage.setItem(ANAHTAR,JSON.stringify(kayit))}catch(_){}}
function el(i){return document.getElementById(i)}
var kartlar=[].slice.call(document.querySelectorAll('.bulgu')),bolum=el('bolum'),paket=el('paket'),cevap=el('cevap'),sira=el('sira'),kutu=el('kartlar');
var yeri=new Map(kartlar.map(function(k,i){return [k,i]}));
function uyan(){
  var l=kartlar.filter(function(k){var c=(kayit[k.dataset.id]||{}).c||'';
    return (!bolum.value||k.dataset.bolum===bolum.value)&&(!paket.value||k.dataset.paket===paket.value)&&(!cevap.value||(cevap.value==='yok'?!c:c===cevap.value))});
  if(sira.value==='puan')l.sort(function(a,b){return b.dataset.puan-a.dataset.puan||yeri.get(a)-yeri.get(b)});
  return l;
}
function ciz(){
  var l=uyan(),son=Math.max(1,Math.ceil(l.length/BOY));sayfa=Math.min(sayfa,son-1);
  kartlar.forEach(function(k){k.hidden=true});
  l.forEach(function(k){kutu.appendChild(k)});
  l.slice(sayfa*BOY,(sayfa+1)*BOY).forEach(function(k){k.hidden=false;
    k.querySelectorAll('img[data-g]').forEach(function(g){g.src=G[g.dataset.g];g.removeAttribute('data-g')})});
  el('durum').textContent=l.length?l.length+' fikir. Sayfa '+(sayfa+1)+'/'+son+'.':'Bu seçimde fikir yok.';
  el('kac').textContent='Sayfa '+(sayfa+1)+'/'+son;el('geri').disabled=sayfa===0;el('ileri').disabled=sayfa>=son-1;
  el('bos').hidden=l.length>0;document.querySelector('.sayfalar').hidden=son<2;
}
function git(id){
  bolum.value=paket.value=cevap.value='';
  var i=uyan().findIndex(function(k){return k.dataset.id===id});if(i<0)return;
  sayfa=Math.floor(i/BOY);ciz();var h=el('t-'+id);h.scrollIntoView({block:'start'});h.focus({preventScroll:true});
}
[bolum,paket,cevap,sira].forEach(function(s){s.addEventListener('change',function(){sayfa=0;ciz()})});
function cevir(n){sayfa+=n;ciz();el('icerik').scrollIntoView({block:'start'});el('icerik').focus({preventScroll:true})}
el('geri').addEventListener('click',function(){cevir(-1)});el('ileri').addEventListener('click',function(){cevir(1)});
el('hepsi').addEventListener('click',function(){bolum.value=paket.value=cevap.value='';sayfa=0;ciz()});
document.querySelectorAll('[data-git]').forEach(function(a){a.addEventListener('click',function(o){o.preventDefault();git(a.dataset.git)})});
function say(){
  var n={};kartlar.forEach(function(k){var c=(kayit[k.dataset.id]||{}).c;if(c)n[c]=(n[c]||0)+1});
  var t=(n['İSTİYORUM']||0)+(n['BELKİ']||0)+(n['HAYIR']||0);
  el('sayi').textContent=t?kartlar.length+' fikrin '+t+' tanesine cevap verdin: '+(n['İSTİYORUM']||0)+' istiyorum, '+(n['BELKİ']||0)+' belki, '+(n['HAYIR']||0)+' hayır.':'Henüz cevap vermedin.';
}
kartlar.forEach(function(k){
  var id=k.dataset.id,v=kayit[id]||{};
  k.querySelectorAll('input[type=radio]').forEach(function(r){r.checked=v.c===r.value;
    r.addEventListener('change',function(){kayit[id]=Object.assign(kayit[id]||{},{c:r.value});yaz();say()})});
  var n=k.querySelector('input[type=text]');n.value=v.n||'';
  n.addEventListener('input',function(){kayit[id]=Object.assign(kayit[id]||{},{n:n.value});yaz()});
});
el('kopyala').addEventListener('click',function(){
  var m='game-enhance cevapları: '+document.body.dataset.ad+'\\n';
  kartlar.forEach(function(k){var v=kayit[k.dataset.id];if(!v||!v.c&&!v.n)return;
    m+='- '+(v.c||'NOT')+' ['+k.dataset.id+'] '+k.querySelector('h2').textContent+(v.n?' | '+v.n:'')+'\\n'});
  var alan=el('metin'),bilgi=el('bilgi');alan.value=m;alan.hidden=false;
  function elle(){alan.focus();alan.select();bilgi.textContent='Kopyalanamadı. Seçili metni Ctrl+C ile kopyala.'}
  if(navigator.clipboard)navigator.clipboard.writeText(m).then(function(){bilgi.textContent="Kopyalandı. Claude'a yapıştır."},elle);else elle();
});
var pencere=document.querySelector('dialog');
document.querySelectorAll('.buyut').forEach(function(d){d.addEventListener('click',function(){
  var k=d.querySelector('.kare').cloneNode(true);
  if(d.dataset.film){k.querySelector('.oynat').remove();k.querySelector('img').src=G[d.dataset.film];k.querySelector('img').removeAttribute('height')}
  pencere.querySelector('.yer').replaceChildren(k);
  pencere.querySelector('.basi p').textContent=d.parentNode.querySelector('figcaption').textContent;pencere.showModal()})});
pencere.querySelector('button').addEventListener('click',function(){pencere.close()});
pencere.addEventListener('click',function(o){if(o.target===pencere)pencere.close()});
say();ciz();if(location.hash.indexOf('#f-')===0)git(decodeURIComponent(location.hash.slice(3)));
})();
"""


def sayfa(v, klasor):
    fs = v["fikirler"]
    ham = v.get("ham", False)
    ad = {f.get("id"): f.get("baslik") for f in fs}
    hata = [f"{f.get('id')}: {s}" for f in fs for s in eksikler(f, not ham)]
    hata += [f"{f['id']}: guclendirir içindeki {x} listede yok" for f in fs for x in f.get("guclendirir", []) if x not in ad]
    if len(ad) != len(fs):
        hata.append("aynı id iki kez kullanılmış")
    if hata:
        sys.exit("HATA\n" + "\n".join(hata))
    if not ham and sum(f["puan"]["eglence"] >= 4 for f in fs) > len(fs) / 2:
        print("UYARI: fikirlerin yarısından çoğunun eğlence puanı 4 ve üstü, puanlamaya yeniden bak (eleme.md)")
    sira = list(PAKET)
    fs = sorted(fs, key=lambda f: (sira.index(f["paket"]), -toplam(f), f["bakis"]))

    def sec(kimlik, yazi, secenek):
        return f'<label for="{kimlik}"><span>{yazi}</span><select id="{kimlik}">' + "".join(f'<option value="{a}">{b}</option>' for a, b in secenek) + "</select></label>"
    secim = (sec("bolum", "Tür", [("", f"Hepsi ({len(fs)})")] + [(k, f"{a} ({n})") for k, a in BOLUM.items() if (n := sum(bolum(f) == k for f in fs))]) +
             sec("paket", "Paket", [("", "Hepsi")] + [(k, f"{PAKET[k][0]} ({n})") for k in PAKET if (n := sum(f["paket"] == k for f in fs))]) +
             sec("cevap", "Cevabın", [("", "Hepsi"), ("yok", "Cevapsız"), ("İSTİYORUM", "İstiyorum"), ("BELKİ", "Belki"), ("HAYIR", "Hayır")]) +
             sec("sira", "Sıra", [("paket", "Bakışa göre")] if ham else [("puan", "En yüksek puan"), ("paket", "Pakete göre")]))

    def ek(baslik, alt, satir):
        return f'<section class="bolum"><h2>{baslik}</h2><p>{alt}</p><details><summary>{len(satir)} satırı göster</summary><ul class="liste">{"".join(satir)}</ul></details></section>' if satir else ""
    elenen = [f'<li><h3>{e(x["baslik"])}</h3><p>{e(PAKET.get(x.get("paket"), ("",))[0])}. {e(x["neden"])}</p></li>' for x in v.get("elenenler", [])]
    baslik = f'{e(v["oyun"])} nasıl gelişir'
    G = {}

    def bir_kez(m):  # aynı görüntü sayfaya bir kez girer, kart açılınca yüklenir
        k = G.setdefault(m[2], f"g{len(G)}")
        return f'data-g="{k}"' if m[1] == "src" else f'data-film="{k}"'
    kartlar = re.sub(r'(src|data-film)="(data:image/[^"]+)"', bir_kez, "".join(kart(f, ad, klasor) for f in fs))
    G = json.dumps({k: v for v, k in G.items()})
    return f'''<!DOCTYPE html>
<html lang="tr"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>{baslik}</title><style>{CSS}</style></head>
<body data-ad="{e(klasor.name)} {e(v["surum"])}">
<a class="atla" href="#icerik">Fikirlere geç</a>
<header><div class="orta"><h1>{baslik}</h1><p class="sonuc">{e(v["sonuc"])}</p>
<p class="kunye">{e(v["kapsam"])}. {e(v["nasil"])} {tarih(v["tarih"])}, sürüm {e(v["surum"])}. {"Süreler" if ham else "Puanlar ve süreler"} tahmindir.</p></div></header>
<div class="cubukust"><div class="orta secim" role="group" aria-label="Fikirleri süz">{secim}</div></div>
<main class="icerik1" id="icerik" tabindex="-1"><p id="durum" class="adet" role="status"></p>
<div id="kartlar">{kartlar}</div>
<div id="bos" hidden><p>Süzgeci değiştir ya da hepsine dön.</p><p><button type="button" class="ana" id="hepsi">Hepsini göster</button></p></div>
<nav class="sayfalar" aria-label="Sayfalar"><button type="button" id="geri">Önceki</button><span id="kac"></span><button type="button" id="ileri">Sonraki</button></nav>
<section class="bolum"><h2>Cevaplarını gönder</h2><p id="sayi"></p><div class="gonder"><button type="button" class="ana" id="kopyala">Cevapları kopyala</button><p id="bilgi" role="status"></p></div>
<textarea id="metin" hidden readonly aria-label="Cevapların"></textarea></section>
{ek("Elenen fikirler", "Beğendiğin varsa söyle, geri alınır.", elenen)}
{ek("Gezerken görülen kusurlar", "Bunlar fikir değil, game-review'un işi.", [f"<li><p>{e(x)}</p></li>" for x in v.get("kusurlar", [])])}
{ek("Bakılmayanlar", "Yapılamayan ya da doğrulanamayan şeyler.", [f"<li><p>{e(x)}</p></li>" for x in v.get("bakilmadi", [])])}
</main>
<dialog aria-label="Büyük görüntü"><div class="icerik"><div class="basi"><p></p><button type="button">Kapat</button></div><div class="yer"></div></div></dialog>
<script>var G={G};{JS}</script></body></html>'''


if __name__ == "__main__":
    yol = Path(sys.argv[1]).resolve()
    veri = json.loads(yol.read_text(encoding="utf-8"))
    if yol.name == "ham.json":
        ad = yol.parent.name
        for f in veri["fikirler"]:
            f["paket"] = ad
        git = subprocess.run(["git", "rev-parse", "--short=8", "HEAD"], capture_output=True, text=True, cwd=yol.parent).stdout.strip()
        veri = {"oyun": "House Edge", "kapsam": f"{PAKET[ad][0]} paketi", "tarih": date.today().isoformat(), "surum": git, "ham": True,
                "sonuc": f"{len(veri['fikirler'])} ham fikir. Daha elenmedi ve puanlanmadı.", "nasil": "Ara bakış.", **veri}
    cikti = yol.parent / "index.html"
    cikti.write_text(sayfa(veri, yol.parent), encoding="utf-8")
    print(f"{cikti}  {len(veri['fikirler'])} fikir, {cikti.stat().st_size / 1e6:.1f} MB")
