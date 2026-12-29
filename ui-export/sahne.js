// Sayfayı pencereye sığdırır, örnek yazıları yerine koyar ve prototip için tıklamaları kabuğa iletir.
const main = document.querySelector("main");
const KABUKTA = window.parent !== window;
const MOCK = window.MOCK || {};
let sonDurum = null;
let hamMod = true;

// Ham ekran sayfası sabit ölçülü bir sahnedir (Unity tuvali). Görünümü kırpmak ve dar pencerede
// sayfanın yatay kaymamasını sağlamak için sabit bir çerçeveye alınır; ekranın adı tek h1 olur.
const sahne = document.createElement("div");
sahne.id = "sahne";
sahne.style.cssText = "position:fixed;inset:0;overflow:clip;";
main.parentNode.insertBefore(sahne, main);
sahne.append(main);
if (!document.querySelector("h1")) {
  const h1 = document.createElement("h1");
  h1.className = "ekran-baslik";
  h1.textContent = document.title.replace(/^House Edge:\s*/, "") || "House Edge";
  h1.style.cssText = "position:absolute;inset-inline-start:-9999px;top:0;width:1px;height:1px;margin:0;padding:0;border:0;white-space:nowrap;clip-path:inset(50%);";
  document.body.insertBefore(h1, sahne);
}

const sigdir = () => main.style.setProperty("--olcek", Math.min(innerWidth / parseFloat(main.style.width), innerHeight / parseFloat(main.style.height)));
addEventListener("resize", sigdir);
sigdir();
for (const l of document.querySelectorAll("[data-text]")) l.innerText = MOCK[l.dataset.text] ?? "";

// Prototip: imleç ve basma geri bildirimi. Yalnız tarayıcıda çalışır, ekranın kendi stillerine dokunmaz.
// Boş katmanlar tıklamayı yutmasın: yalnız denetimler ve perdeler (scrim) fare alır.
const ekStil = document.createElement("style");
ekStil.textContent = "u-box{pointer-events:none}u-box::before,u-box::after{pointer-events:none}u-box.btn,u-box.menu,.tab,.x,.card,.open,.sv-level,.br-pick,.wear-fund-opt,.edge-rule,.staff-role-btn,.he-top-btn,.poster-trigger,.ev-anchor,.ev-pin,.ev-strip-row{pointer-events:auto;cursor:pointer;transition:filter .08s}.scrim{pointer-events:auto}.pt-bas{filter:brightness(1.4)}";
document.head.append(ekStil);

const sec = (s, k = document) => k.querySelector(s);
const secHepsi = (s, k = document) => Array.from(k.querySelectorAll(s));
const yaz = (el, metin) => { if (el && el.innerText !== metin) el.innerText = metin; };
const para = n => (n < 0 ? "-$" : "$") + Math.round(Math.abs(n)).toLocaleString("en-US");
const yuzdeBicim = new Intl.NumberFormat("en-US", { style: "percent", maximumFractionDigits: 1 });
const isaretli = n => (n >= 0 ? "+" : "-") + "$" + Math.round(Math.abs(n)).toLocaleString("en-US");
const isiDurum = h => h <= 15 ? "Calm" : h <= 60 ? "Safe" : h <= 80 ? "Warm" : "Hot";
const sayi = s => { const m = /-?[\d.,]+/.exec(s || ""); return m ? parseInt(m[0].replace(/[.,]/g, ""), 10) : NaN; };

function gonder(mesaj) { if (KABUKTA) parent.postMessage({ prototip: true, ...mesaj }, "*"); }

// ---------- tıklanan öğeyi tarif etme ----------
const TIK_SECICI = [
  ".x", ".he-menu", ".tab", ".menu", ".btn", ".ev-choice", ".ev-next", ".loan-offer", ".map-go",
  ".sv-pick-btn", ".staff-btn", ".goals-buy", ".cr-tab", ".paper-btn", ".drawer-close", ".sv-cancel",
  ".open", ".card", ".he-act", ".sv-level", ".br-pick", ".wear-fund-opt", ".edge-rule", ".staff-role-btn",
  ".he-top-btn", ".ev-anchor", ".ev-pin", ".ev-strip", ".ev-strip-row", ".poster-trigger"
].join(",");

function etiketBul(el) {
  const parcalar = [];
  for (const l of el.querySelectorAll("[data-text]")) {
    const t = (l.innerText || "").trim();
    if (t) parcalar.push(t);
  }
  if (!parcalar.length) {
    const t = (el.innerText || "").trim().replace(/\s+/g, " ");
    if (t) parcalar.push(t);
  }
  return parcalar.join(" | ");
}

function ikonBul(el) {
  for (const b of el.querySelectorAll("[style*='background-image']")) {
    const m = /assets\/img\/([^)"']+)/.exec(b.getAttribute("style") || "");
    if (m) return m[1].replace(/\.[a-z0-9]+$/i, "");
  }
  const im = el.querySelector("img");
  if (im) {
    const m = /assets\/img\/([^)"']+)/.exec(im.getAttribute("src") || "");
    if (m) return m[1].replace(/\.[a-z0-9]+$/i, "");
  }
  return "";
}

function kartBilgi(kart) {
  const fiyatMetin = (sec(".card-price", kart)?.innerText || "").trim();
  const m = /\$([\d.,]+)/.exec(fiyatMetin);
  return {
    ad: (sec(".card-name", kart)?.innerText || "").trim(),
    fiyatMetin,
    fiyat: m ? parseInt(m[1].replace(/[.,]/g, ""), 10) : null,
    fx: (sec(".card-fx", kart)?.innerText || "").trim(),
    birim: (sec(".card-unit", kart)?.innerText || "").trim(),
    ikon: ikonBul(kart),
    kilit: kart.classList.contains("shut"),
  };
}

function baglamBul(el) {
  const b = {};
  if (el.closest(".he-tray")) b.cekmece = true;
  const sheet = el.closest("u-sheet");
  if (sheet) b.sheet = sheet.getAttribute("data-sheet") || "";
  const scrim = el.closest(".scrim");
  if (scrim) b.scrim = scrim.getAttribute("class") || "";
  if (el.closest(".he-window, [data-name='window']")) b.pencere = true;
  const satir = el.closest(".ps-row, .he-row");
  if (satir) b.satir = (sec(".he-name", satir)?.innerText || "").trim();
  const kap = el.closest(".rooms-card, .rooms-wider, .staff-row, .br-card, .vs-work");
  if (kap) {
    const ad = sec(".rooms-name, .staff-name, .vs-name, .he-name", kap);
    if (ad) b.baslik = (ad.innerText || "").trim();
    const neden = sec(".rooms-why", kap);
    if (neden) b.neden = (neden.innerText || "").trim();
  }
  return b;
}

// Ham ekrandaki görünen HUD sayıları: önizlemeden prototipe geçerken durumu bunlardan kurarız.
function gorunenOku() {
  const stat = sel => { const e = sec(sel + " .stat-value"); return e ? (e.innerText || "").trim() : ""; };
  const geceMetni = stat(".g-night");
  const geceMi = /^\d{1,2}:\d{2}$/.test(geceMetni);
  const geceBas = geceMi ? (sec(".g-night .he-state")?.innerText || "") : geceMetni.split("/")[0];
  const [misafir, kapasite] = (stat(".g-guests") || "").split("/").map(s => sayi(s));
  const acikAlt = sec(".open-sub")?.innerText || "";
  const giderM = /Costs tonight:\s*\$([\d,]+)/i.exec(acikAlt);
  return {
    para: sayi(stat(".g-cash")),
    gece: sayi(geceBas),
    isi: sayi(stat(".g-heat")),
    itibar: sayi(stat(".g-rep")),
    tatmin: sayi(stat(".g-joy")),
    guven: stat(".g-trust"),
    misafir, kapasite,
    gider: giderM ? sayi(giderM[1]) : NaN,
    vakit: geceMi ? "night" : "day",
    saat: geceMi ? geceMetni : "",
    hedefBas: (sec(".goals-head")?.innerText || "").trim(),
    hedefAd: (sec(".goals-name")?.innerText || "").trim(),
  };
}

function hedefBilgi(el) {
  return {
    sinif: el.getAttribute("class") || "",
    ad: el.getAttribute("data-name") || "",
    etiket: etiketBul(el),
    ikon: ikonBul(el),
    arac: !!el.closest(".he-tools"),
    baglam: baglamBul(el),
    kart: el.classList.contains("card") ? kartBilgi(el) : null,
    kapali: el.classList.contains("off") || el.hasAttribute("disabled") || el.classList.contains("unity-disabled"),
    alindi: el.dataset.ptAlindi === "1",
    gorunen: gorunenOku(),
  };
}

// ---------- yerel (kabuk beklemeden) işlemler ----------
function cekmeceAcikMi() { const tr = sec(".drawer.he-tray"); return !!tr && tr.style.display !== "none"; }
function cekmeceYerel(acik) {
  const tr = sec(".drawer.he-tray");
  if (tr) tr.style.display = acik ? "" : "none";
  const b = sec(".bl.he-tools .btn");
  if (b) b.classList.toggle("on", acik);
}
function hizYerel(deger) {
  const kap = sec(".he-time");
  if (!kap) return;
  const ds = Array.from(kap.querySelectorAll(".speed"));
  const i = deger == null ? 1 : Number(deger);
  ds.forEach((b, j) => b.classList.toggle("on", j === i));
}
function kardesSec(el, sinif, kapsul) {
  const kap = kapsul ? el.closest(kapsul) : el.parentElement;
  if (!kap) return;
  let bulundu = false;
  for (const c of kap.children) {
    if (c.classList && c.classList.contains(sinif)) {
      c.classList.toggle("on", c === el);
      if (c === el) bulundu = true;
    }
  }
  if (!bulundu) el.classList.add("on");
}
function adimUygula(el) {
  const satir = el.closest(".ps-row, .he-row");
  if (!satir) return;
  const deger = sec(".ps-value", satir);
  const ad = (sec(".he-name", satir)?.innerText || "").trim();
  if (!deger) return;
  const eski = (deger.innerText || "").trim();
  const arti = /\+/.test(el.innerText || "");
  const boyutlar = ["1280 × 720", "1600 × 900", "1920 × 1080", "2560 × 1440"];
  let yeni = eski;
  if (/%$/.test(eski)) {
    const v = Math.max(0, Math.min(100, (parseInt(eski, 10) || 0) + (arti ? 10 : -10)));
    yeni = v + "%";
  } else if (ad === "Resolution" || /×/.test(eski)) {
    let i = boyutlar.indexOf(eski);
    if (i < 0) i = 2;
    i = Math.max(0, Math.min(boyutlar.length - 1, i + (arti ? 1 : -1)));
    yeni = boyutlar[i];
  }
  yaz(deger, yeni);
  const dugmeler = Array.from(satir.querySelectorAll(".step"));
  if (dugmeler.length >= 2) {
    let eksiKapali = false, artiKapali = false;
    if (/%$/.test(yeni)) { const v = parseInt(yeni, 10); eksiKapali = v <= 0; artiKapali = v >= 100; }
    else if (ad === "Resolution") { const i = boyutlar.indexOf(yeni); eksiKapali = i <= 0; artiKapali = i >= boyutlar.length - 1; }
    dugmeler[0].classList.toggle("off", eksiKapali);
    dugmeler[1].classList.toggle("off", artiKapali);
  }
  if (yeni === eski) gonder({ tur: "bilgi", mesaj: `${ad}: ${yeni} (sınır)` });
}
function secimUygula(el) {
  const satir = el.closest(".ps-row, .he-row");
  if (!satir) return;
  const ad = (sec(".he-name", satir)?.innerText || "").trim();
  const secim = (el.innerText || "").trim();
  for (const c of satir.querySelectorAll(".ps-choice")) c.classList.toggle("on", c === el);
  if (ad === "Text size") gonder({ tur: "yazi", deger: secim === "Large" ? "_large" : "" });
}

function yerelTik(el) {
  if (el.classList.contains("speed")) {
    const kap = el.closest(".he-time");
    if (!kap) return false;
    const ds = Array.from(kap.querySelectorAll(".speed"));
    const i = ds.indexOf(el);
    ds.forEach((b, j) => b.classList.toggle("on", j === i));
    gonder({ tur: "hiz", deger: i });
    return true;
  }
  if (el.classList.contains("drawer-close")) {
    cekmeceYerel(false);
    gonder({ tur: "cekmece", acik: false });
    return true;
  }
  if (el.closest(".bl.he-tools") && el.classList.contains("btn")) {
    const acik = !cekmeceAcikMi();
    cekmeceYerel(acik);
    gonder({ tur: "cekmece", acik });
    return true;
  }
  if (el.classList.contains("step") && el.closest(".ps-row")) { adimUygula(el); return true; }
  if (el.classList.contains("ps-choice") && el.closest(".ps-row")) { secimUygula(el); return true; }
  if (el.classList.contains("cr-tab") && el.closest(".cr-filters")) { kardesSec(el, "cr-tab"); return true; }
  if (el.classList.contains("br-pick")) { kardesSec(el, "br-pick", ".br-list"); return true; }
  if (el.classList.contains("edge-rule")) {
    kardesSec(el, "edge-rule", ".edge");
    const say = sec(".edge-say");
    if (say) yaz(say, /Two zeros/i.test(el.innerText || "") ? "Keeps 5.3%. High rollers stay away." : "Keeps 2.7%. All guests are fine.");
    return true;
  }
  if (el.classList.contains("wear-fund-opt")) { kardesSec(el, "wear-fund-opt", ".wear-fund-opts"); return true; }
  if (el.classList.contains("staff-role-btn")) {
    kardesSec(el, "staff-role-btn", ".staff-roles");
    const ad = (sec(".staff-role-name", el)?.innerText || "").trim();
    gonder({ tur: "bilgi", mesaj: `Role: ${ad || "?"} (mock)` });
    return true;
  }
  if (el.classList.contains("train") && el.closest(".staff-row")) {
    const satir = el.closest(".staff-row");
    const ad = (sec(".staff-name", satir)?.innerText || "").trim();
    const sayiEl = sec(".staff-number", satir);
    if (sayiEl) {
      const v = Math.min(5, (parseInt(sayiEl.innerText, 10) || 0) + 1);
      yaz(sayiEl, String(v));
      const noktalar = secHepsi(".staff-dot", sec(".staff-dots", satir) || satir).slice(0, 5);
      noktalar.forEach((n, i) => n.classList.toggle("full", i < v));
    }
    gonder({ tur: "bilgi", mesaj: `${ad || "Staff"} trained` });
    return true;
  }
  if (el.classList.contains("fire") && el.closest(".staff-row")) {
    const satir = el.closest(".staff-row");
    const ad = (sec(".staff-name", satir)?.innerText || "").trim();
    satir.style.display = "none";
    gonder({ tur: "bilgi", mesaj: `${ad || "Staff"} fired (mock)` });
    return true;
  }
  return false;
}

// ---------- ham görünüm ve durum uygulama ----------
function hamGeriYukle() {
  for (const l of document.querySelectorAll("[data-text]")) l.innerText = MOCK[l.dataset.text] ?? "";
  cekmeceYerel(true);
  hizYerel(1);
}

function raporUygula(d) {
  const rp = sec(".rp");
  const r = d.sonRapor;
  if (!rp || !r) return;
  yaz(sec(".rp-title", rp), `Night ${r.gece}`);
  yaz(sec(".rp-place", rp), r.place || d.mekan || "");
  yaz(sec(".rp-total", rp), isaretli(r.kar));
  const damga = sec(".rp-stamp", rp);
  if (damga) yaz(damga, r.kar >= 0 ? "IN THE BLACK" : "IN THE RED");
  yaz(sec(".rp-from", rp), `${para(r.baslangic)}  →  ${para(r.son)}`);
  for (const satir of secHepsi(".rp-money .rp-row", rp)) {
    const ad = (sec(".rp-name", satir)?.innerText || "").trim();
    const sayiEl = sec(".rp-num", satir);
    if (!sayiEl) continue;
    if (ad === "Income") yaz(sayiEl, isaretli(r.gelir));
    else if (ad === "Costs") yaz(sayiEl, isaretli(-Math.abs(r.gider)));
    else if (ad === "Events") yaz(sayiEl, isaretli(-Math.abs(r.olay)));
    else if (ad === "By day") yaz(sayiEl, isaretli(0));
  }
  const olculer = { "Reputation": r.itibar, "Heat": r.isi, "Mood": r.tatmin };
  for (const g of secHepsi(".rp-gauge", rp)) {
    const ad = (sec(".rp-name", g)?.innerText || "").trim();
    const sayiEl = sec(".rp-num", g);
    if (!sayiEl || !olculer[ad]) continue;
    yaz(sayiEl, `${olculer[ad][0]}  →  ${olculer[ad][1]}`);
  }
}

function ayarUygula(d) {
  if (!/settings_/.test(location.pathname)) return;
  for (const satir of secHepsi(".ps-row")) {
    const ad = (sec(".he-name", satir)?.innerText || "").trim();
    if (ad !== "Text size") continue;
    for (const c of satir.querySelectorAll(".ps-choice")) {
      const buyuk = (c.innerText || "").trim() === "Large";
      c.classList.toggle("on", (d.yazi === "_large") === buyuk);
    }
  }
}

function uygula(d, ham) {
  if (!d) return;
  sonDurum = d;
  hamMod = !!ham;
  if (ham) { hamGeriYukle(); return; }

  const geceMi = d.vakit === "night";
  const statYaz = (sel, deger) => { const g = sec(sel); if (g) yaz(sec(".stat-value", g), deger); };
  statYaz(".g-night", geceMi ? (d.saat || "00:00") : `${d.gece}/60`);
  const geceDurum = sec(".g-night .he-state");
  if (geceMi && geceDurum) yaz(geceDurum, `Night ${d.gece}`);
  statYaz(".g-cash", para(d.para));
  statYaz(".g-rep", String(d.itibar));
  statYaz(".g-heat", String(d.isi));
  const isiYazi = sec(".g-heat .he-state");
  if (isiYazi) yaz(isiYazi, isiDurum(d.isi));
  const parcalar = secHepsi(".g-heat .he-heat-part");
  if (parcalar.length) {
    const esik = parcalar.length === 5 ? [15, 35, 55, 75, 100] : parcalar.map((_, i) => (i + 1) * 100 / parcalar.length);
    let alt = 0;
    parcalar.forEach((p, i) => {
      const f = sec(".he-heat-fill", p);
      if (!f) return;
      const ust = esik[i];
      const oran = Math.max(0, Math.min(1, (d.isi - alt) / (ust - alt)));
      f.style.width = yuzdeBicim.format(oran);
      alt = ust;
    });
  }
  statYaz(".g-joy", String(d.tatmin));
  statYaz(".g-trust", d.guven);
  statYaz(".g-guests", `${geceMi ? d.misafir : 0}/${d.kapasite}`);

  const acik = sec(".open");
  if (acik && acik.classList.contains("he-ready")) {
    const alt = sec(".open-sub", acik);
    if (alt) yaz(alt, `Costs tonight: ${para(d.gider)}`);
  }
  const hedefler = sec(".he-right .goals");
  if (hedefler) {
    const bas = sec(".goals-head", hedefler);
    if (bas && /next venue/i.test(bas.innerText || "")) {
      if (d.sonrakiMekan) yaz(sec(".goals-name", hedefler), d.sonrakiMekan);
      const simdi = sec(".goals-now", hedefler);
      if (simdi) yaz(simdi, `${d.seri || 0} / 5`);
    }
  }

  hizYerel(d.hiz);
  cekmeceYerel(d.cekmece !== false);
  raporUygula(d);
  if (d.seciliEsya) {
    const bas = sec(".panel.side.he-item .side-title");
    if (bas) yaz(bas, d.seciliEsya.ad);
  }
  ayarUygula(d);
}

// ---------- olaylar ----------
addEventListener("message", e => {
  const m = e.data;
  if (!m || !m.prototip) return;
  if (m.tur === "durum") uygula(m.d, m.ham);
  else if (m.tur === "hiz") hizYerel(m.deger);
});

main.addEventListener("click", e => {
  const hedef = e.target instanceof Element ? e.target.closest(TIK_SECICI) : null;
  if (!hedef) return;
  hedef.classList.add("pt-bas");
  clearTimeout(hedef._ptZaman);
  hedef._ptZaman = setTimeout(() => hedef.classList.remove("pt-bas"), 140);
  if (yerelTik(hedef)) { e.preventDefault(); return; }
  gonder({ tur: "tik", h: hedefBilgi(hedef) });
});

if (KABUKTA) {
  gonder({ tur: "hazir" });
  addEventListener("keydown", e => {
    if (e.key === "Escape") { e.preventDefault(); gonder({ tur: "tus", tus: "Escape" }); }
    else if (e.code === "Space") { e.preventDefault(); gonder({ tur: "tus", tus: "Space" }); }
    else if (["1", "2", "3"].includes(e.key) && !e.ctrlKey && !e.altKey && !e.metaKey) { e.preventDefault(); gonder({ tur: "tus", tus: e.key }); }
  });
}
