// Prototip: tarayıcıda ekranlar arasında tıklanabilir akış ve hafif oyun durumu. Yalnız web içindir, oyuna taşınmaz.
(() => {
  "use strict";
  const byId = id => document.getElementById(id);
  const sayfa = byId("sayfa");
  const alan = byId("alan");
  const baslik = document.querySelector("header");

  const PENCERELER = new Set(["staff", "hire", "rooms", "venue", "venue_look", "loans", "ranking", "stats", "help", "item", "map"]);
  const ARAC = {
    "a71395bc76": "undo", "e05a5374cb": "redo", "5c832e49e1": "photo", "a34770f4c3": "sound", "179ec9f5ed": "help",
    "door-fd749ef21a": "pause", "2d1e624a42": "walls", "b94e6a8376": "grid", "heat-9298d1a632": "heatmap",
    "6d1c64eecb": "camL", "95d86c7fb2": "camR", "b97218d3f9": "fit", "b315910409": "pause-sim", "carton-b785d5aa2f": "storage"
  };
  const CEKMECE_SEKMESI = {
    "tables-c654da7ff3": "shop_tables", "machines-87469f8b6d": "shop_machines",
    "seating-f3e3be48d7": "shop_bar_seating", "plant-d56eb6d6ba": "shop_decor",
    "camera-abcf2211e6": "shop_equipment", "paint-5e535b9957": "shop_floors_walls"
  };
  const RAY = { "City map": "map", "Map": "map", "Staff": "staff", "Rooms": "rooms", "Venue": "venue", "Loans": "loans", "Ranking": "ranking", "Stats": "stats" };

  let kayit = null;

  // ---------- durum ----------
  function demoAlanlari() {
    return {
      para: 48250, gece: 1, mekan: "Nightclub", sonrakiMekan: "Casino",
      itibar: 58, isi: 10, tatmin: 72, guven: "Medium", misafir: 25, kapasite: 116,
      gider: 2105, hiz: 1, yazi: "", vakit: "day", saat: "00:00", seri: 0,
      onizleme: true, cekmece: true, ilkGun: false, seciliEsya: null, sahipEsya: [],
      sonRapor: null, raporGecmis: false, olayMaliyet: 0, geceninBaslangicPara: null,
      pauseDonus: null, ayarlarDonus: "menu", loadDonus: "menu", pencereYigini: [],
      alimlar: {}, borc: 0, zorluk: "Harbor", sonSecim: null, foto: false, ses: true
    };
  }
  function yeniOyunAlanlari(zorluk) {
    return Object.assign(demoAlanlari(), {
      para: 1500, gece: 1, mekan: "Back room", sonrakiMekan: "Nightclub",
      itibar: 20, isi: 0, tatmin: 50, guven: "Medium", misafir: 20, kapasite: 60,
      gider: 900, vakit: "day", saat: "00:00", seri: 0, onizleme: false,
      cekmece: true, ilkGun: true, zorluk
    });
  }
  let P = Object.assign(demoAlanlari(), { yazi: durum.yazi || "" });

  const para = n => (n < 0 ? "-$" : "$") + Math.round(Math.abs(n)).toLocaleString("en-US");
  const isaretli = n => (n >= 0 ? "+" : "-") + "$" + Math.round(Math.abs(n)).toLocaleString("en-US");
  const isiDurum = h => h <= 15 ? "Calm" : h <= 60 ? "Safe" : h <= 80 ? "Warm" : "Hot";
  const heatDosya = h => h < 28 ? 10 : h < 66 ? 45 : 85;
  const gunEkrani = () => `day_heat${heatDosya(P.isi)}`;
  const geceEkrani = () => `night_heat${heatDosya(P.isi)}`;
  const kisalt = s => { s = String(s || ""); return s.length > 44 ? s.slice(0, 43) + "…" : s; };
  const sayiAl = s => { const m = /-?[\d.,]+/.exec(String(s || "")); return m ? parseInt(m[0].replace(/[.,]/g, ""), 10) : NaN; };

  function paket() {
    return {
      para: P.para, gece: P.gece, mekan: P.mekan, sonrakiMekan: P.sonrakiMekan, itibar: P.itibar, isi: P.isi,
      tatmin: P.tatmin, guven: P.guven, misafir: P.misafir, kapasite: P.kapasite, gider: P.gider, hiz: P.hiz,
      yazi: P.yazi, vakit: P.vakit, saat: P.saat, seri: P.seri, cekmece: P.cekmece, seciliEsya: P.seciliEsya, sonRapor: P.sonRapor
    };
  }

  function gonderDurum() {
    if (sayfa.contentWindow) sayfa.contentWindow.postMessage({ prototip: true, tur: "durum", ham: P.onizleme, d: paket() }, "*");
    guncellePanel();
  }
  function hizGonder() {
    if (sayfa.contentWindow) sayfa.contentWindow.postMessage({ prototip: true, tur: "hiz", deger: P.hiz }, "*");
  }

  // ---------- kabuk arayüzü: panel + bildirim ----------
  const ptAc = document.createElement("button");
  ptAc.id = "pt-ac"; ptAc.type = "button"; ptAc.textContent = "Prototype"; ptAc.setAttribute("aria-expanded", "false"); ptAc.setAttribute("aria-controls", "pt-panel");
  (baslik.querySelector(".araclar") || baslik).append(ptAc);

  const panel = document.createElement("aside");
  panel.id = "pt-panel"; panel.hidden = true; panel.setAttribute("aria-label", "Prototype paneli");
  panel.innerHTML =
    '<div class="pt-head"><strong>Prototype</strong><button type="button" id="pt-kapat" aria-label="Kapat">×</button></div>' +
    '<p id="pt-ozet"></p><p id="pt-ipucu"></p>' +
    '<div class="pt-dugmeler">' +
    '<button type="button" data-pt="gun">Gündüz</button>' +
    '<button type="button" data-pt="gece">Gece</button>' +
    '<button type="button" data-pt="bitir">Geceyi bitir</button>' +
    '<button type="button" data-pt="menu">Menü</button>' +
    '<button type="button" data-pt="sifirla">Sıfırla</button>' +
    "</div>";
  document.body.append(panel);
  const ozetEl = byId("pt-ozet");
  const ipucuEl = byId("pt-ipucu");

  const toastEl = document.createElement("div");
  toastEl.id = "pt-toast"; toastEl.setAttribute("role", "status"); toastEl.setAttribute("aria-live", "polite"); toastEl.setAttribute("aria-atomic", "true");
  alan.append(toastEl);
  let toastZaman = 0;
  function toast(mesaj) {
    if (!mesaj) return;
    toastEl.textContent = mesaj;
    toastEl.classList.add("gorunur");
    clearTimeout(toastZaman);
    toastZaman = setTimeout(() => toastEl.classList.remove("gorunur"), 2700);
  }

  ptAc.onclick = () => {
    panel.hidden = !panel.hidden;
    ptAc.setAttribute("aria-expanded", String(!panel.hidden));
    if (!panel.hidden) { guncellePanel(); byId("pt-kapat").focus(); }
  };
  byId("pt-kapat").onclick = () => panelKapat();
  function panelKapat(geriOdak = false) { panel.hidden = true; ptAc.setAttribute("aria-expanded", "false"); if (geriOdak) ptAc.focus(); }
  panel.addEventListener("keydown", e => { if (e.key === "Escape") { e.preventDefault(); e.stopPropagation(); panelKapat(true); } });
  panel.addEventListener("click", e => {
    const b = e.target.closest("[data-pt]");
    if (!b) return;
    hizliEylem(b.dataset.pt);
    panelKapat(true);
  });
  document.addEventListener("click", e => {
    if (!panel.hidden && !panel.contains(e.target) && !ptAc.contains(e.target)) panelKapat();
  });

  function ipucuMetni(ek) {
    if (ek === "menu") return "New game, Saves, Settings. Quit bildirim gösterir.";
    if (ek === "new_game") return "Bir zorluk satırına bas: yeni oyun ilk güne başlar.";
    if (ek === "settings_sound" || ek === "settings_screen" || ek === "settings_play") return "Sekmeler geçiş yapar; Play > Text size yazı boyutunu değiştirir.";
    if (ek === "first_day") return "Items çekmecesinden masa al; sonra OPEN DOORS açılır.";
    if (ek.startsWith("day_heat") || ek.startsWith("shop_") || ek === "casino") return "OPEN DOORS geceyi başlatır; kartlar eşya paneli açar; sol ray pencereleri açar.";
    if (ek.startsWith("night_heat")) return "Olay şeridine/pine bas → olay kartı; ya da Prototype > Geceyi bitir → rapor.";
    if (ek === "event") return "Bir seçeneğe bas; olay sonucu açılır.";
    if (ek === "event_result") return "Continue geceyi bitirir ve raporu açar.";
    if (ek === "report") return "Next day geceyi ilerletir; Details not gösterir.";
    if (ek === "pause") return "Continue, Save, Load, Settings, Leave and restart night. Esc de devam eder.";
    if (ek === "load") return "Load slot 1 oyunu açar; Back geri döner.";
    if (ek === "staff" || ek === "hire") return "Team/Hire sekmeleri; Train, Fire, New candidates çalışır. x veya Esc kapatır.";
    if (ek === "item") return "Sat / Box / kopyala eylemleri; x paneli kapatır, Change personeli açar.";
    if (ek === "rooms") return "Oda yükseltmeleri para düşer; Staff personeli açar; Open Items dükkâna gider.";
    if (ek === "venue" || ek === "venue_look") return "Upgrades / Look sekmeleri; Look seçimleri yerinde değişir.";
    if (ek === "loans") return "Bir kredi teklifine bas: nakit artar.";
    if (ek === "ranking") return "Rakipler bildirim; Put out adverts para harcar, ısıyı artırır.";
    if (ek === "stats") return "Filtre sekmeleri yerinde değişir; x kapatır.";
    if (ek === "help") return "x veya Esc yardımı kapatır.";
    if (ek === "map") return "Buy back room ilk güne geçirir; Esc geri döner.";
    if (ek === "ending" || ek === "badges") return "Sekmeler geçiş yapar; Keep playing gündüze döner.";
    return "";
  }
  function guncellePanel() {
    const ek = durum.ekran;
    if (ozetEl) ozetEl.textContent =
      `Gece ${P.gece} · ${P.mekan} · Isı ${P.isi} (${isiDurum(P.isi)}) · ${para(P.para)} · ` +
      `${P.vakit === "night" ? "Gece" : "Gündüz"}${P.yazi ? " · Large" : ""}${P.ilkGun ? " · Yeni oyun" : ""}`;
    if (ipucuEl) ipucuEl.textContent = `${ek} — ${ipucuMetni(ek)}`;
  }

  function hizliEylem(eylem) {
    if (eylem === "gun") {
      P.vakit = "day"; P.saat = "00:00"; P.hiz = 1; P.raporGecmis = false; P.pencereYigini = [];
      gitP(P.ilkGun ? "first_day" : gunEkrani());
      return;
    }
    if (eylem === "gece") {
      if (P.ilkGun) { toast("Buy a game table first"); return; }
      if (P.vakit !== "night") { P.geceBaslangicPara = P.para; P.olayMaliyet = 0; P.sonSecim = null; }
      P.vakit = "night"; P.saat = "00:00"; P.hiz = 1; P.raporGecmis = false; P.pencereYigini = [];
      gitP(geceEkrani());
      return;
    }
    if (eylem === "bitir") {
      if (P.vakit !== "night") { toast("Önce geceyi başlat: OPEN DOORS ya da Prototype > Gece."); return; }
      geceyiBitir();
      return;
    }
    if (eylem === "menu") { P.vakit = "day"; P.pencereYigini = []; gitP("menu"); return; }
    if (eylem === "sifirla") { sifirla(); }
  }

  function sifirla() {
    P = Object.assign(demoAlanlari(), { yazi: "", onizleme: true });
    durum.yazi = "";
    P.yazi = "";
    git("day_heat10", "liste");
    toast("Prototype sıfırlandı");
    guncellePanel();
  }

  // ---------- gezinme ----------
  function gitP(ekran) {
    P.onizleme = false;
    durum.yazi = P.yazi || "";
    const ayni = sayfa.dataset.dosya === ekran + durum.yazi;
    git(ekran, "prototip");
    if (ayni) gonderDurum();
    else guncellePanel();
  }

  function pencereAc(hedef) {
    const ek = durum.ekran;
    if (hedef === ek) { gitP(hedef); return; }
    if (PENCERELER.has(ek)) P.pencereYigini.push(ek);
    else P.pencereYigini = [];
    gitP(hedef);
  }
  function pencereKapat() {
    const geri = P.pencereYigini.pop();
    if (geri) gitP(geri);
    else gitP(P.ilkGun ? "first_day" : P.vakit === "night" ? geceEkrani() : gunEkrani());
  }
  function pauseAc() {
    P.pauseDonus = durum.ekran;
    gitP("pause");
  }
  function pauseKapat() {
    const hedef = P.pauseDonus;
    P.pauseDonus = null;
    if (hedef && hedef !== "pause" && hedef !== "load") gitP(hedef);
    else gitP(P.vakit === "night" ? geceEkrani() : gunEkrani());
  }

  // ---------- önizlemeden prototipe geçiş ----------
  function esync(h, ek) {
    const g = h.gorunen || {};
    const yazi = durum.yazi || "";
    const zorluk = P.zorluk || "Harbor";
    if (ek === "first_day") {
      P = Object.assign(yeniOyunAlanlari(zorluk), { yazi, onizleme: false });
      P.ilkGun = true;
    } else if (ek === "casino") {
      P = Object.assign(demoAlanlari(), { yazi, onizleme: false });
      P.mekan = "Casino"; P.sonrakiMekan = "Casino";
    } else if (ek === "map") {
      P = Object.assign(demoAlanlari(), { yazi, onizleme: false });
      P.mekan = "Back room"; P.sonrakiMekan = "Nightclub"; P.kapasite = 0; P.gider = 110;
      P.para = 3000; P.gece = 1; P.itibar = 20; P.isi = 0; P.tatmin = 50; P.guven = "Medium";
    } else {
      P = Object.assign(demoAlanlari(), { yazi, onizleme: false });
      P.mekan = "Nightclub";
      P.sonrakiMekan = /NEXT VENUE/i.test(g.hedefBas || "") && g.hedefAd ? g.hedefAd : "Casino";
    }
    if (Number.isFinite(g.para)) P.para = g.para;
    if (Number.isFinite(g.gece)) P.gece = g.gece;
    if (Number.isFinite(g.isi)) P.isi = g.isi;
    if (Number.isFinite(g.itibar)) P.itibar = g.itibar;
    if (Number.isFinite(g.tatmin)) P.tatmin = g.tatmin;
    if (g.guven) P.guven = g.guven;
    if (Number.isFinite(g.kapasite) && g.kapasite > 0) P.kapasite = g.kapasite;
    if (Number.isFinite(g.misafir)) P.misafir = g.misafir;
    if (g.vakit) P.vakit = g.vakit;
    if (g.saat && g.vakit === "night") P.saat = g.saat;
    if (Number.isFinite(g.gider) && g.gider > 0) P.gider = g.gider;
    P.yazi = yazi;
    P.onizleme = false;
    P.pencereYigini = [];
    P.pauseDonus = null;
    P.ayarlarDonus = "menu";
    P.loadDonus = "menu";
    P.cekmece = true;
    P.hiz = 1;
    P.seri = 0;
    P.ilkGun = ek === "first_day";
  }

  // ---------- eylemler ----------
  function kartTik(k, h) {
    const ad = k.ad || "Item";
    if (k.kilit || h.kapali) { toast(`${ad}: ${k.fiyatMetin || "Locked"}`); return; }
    if (k.fiyat == null) { toast(`${ad}: ${k.fiyatMetin || "Not for sale"}`); return; }
    if (P.para < k.fiyat) { toast(`Not enough cash: ${ad} costs ${para(k.fiyat)}`); return; }
    P.para -= k.fiyat;
    P.sahipEsya.push({ ad, fiyat: k.fiyat, ikon: k.ikon });
    P.seciliEsya = { ad, fiyat: k.fiyat, ikon: k.ikon };
    if (P.ilkGun) { P.ilkGun = false; P.kapasite = Math.max(P.kapasite || 0, 60); }
    toast(`Bought ${ad} for ${para(k.fiyat)}`);
    pencereAc("item");
  }

  function yeniOyunBaslat(et) {
    const ad = et.split("|")[0].trim();
    const zorluk = /Quiet/i.test(ad) ? "Quiet street" : /Hot/i.test(ad) ? "Hot summer" : "Harbor";
    const yazi = P.yazi || durum.yazi || "";
    P = Object.assign(yeniOyunAlanlari(zorluk), { yazi, onizleme: false });
    gitP("first_day");
    toast(`New game: ${zorluk} — day 1`);
  }

  function menuTik(et, ek) {
    const t = et.replace(/\s+/g, " ").trim();
    if (ek === "pause") {
      if (/^Continue/i.test(t)) return pauseKapat();
      if (/^Save/i.test(t)) {
        kayit = JSON.parse(JSON.stringify(paket()));
        return toast("Saved to Slot 1");
      }
      if (/^Load/i.test(t)) { P.loadDonus = "pause"; return gitP("load"); }
      if (/^Settings/i.test(t)) { P.ayarlarDonus = "pause"; return gitP("settings_sound"); }
      if (/Leave and restart night/i.test(t)) {
        P.vakit = "day"; P.saat = "00:00"; P.hiz = 1; P.sonRapor = null; P.olayMaliyet = 0; P.raporGecmis = false; P.pencereYigini = [];
        toast("Night restarted from the evening.");
        return gitP(gunEkrani());
      }
      if (/Main menu/i.test(t)) { P.vakit = "day"; P.pencereYigini = []; return gitP("menu"); }
      return;
    }
    if (/New game/i.test(t)) { P.pencereYigini = []; return gitP("new_game"); }
    if (/Saves/i.test(t)) { P.loadDonus = "menu"; return gitP("load"); }
    if (/Settings/i.test(t)) { P.ayarlarDonus = "menu"; return gitP("settings_sound"); }
    if (/Quit/i.test(t)) { toast("Prototype: sekmeyi kapatmak için tarayıcıyı kapat."); return; }
    if (/Continue/i.test(t)) { return pauseKapat(); }
  }

  function ayarSekmesi(et) {
    const t = et.trim().toLocaleLowerCase("en-US");
    const hedef = t === "sound" ? "settings_sound" : t === "screen" ? "settings_screen" : t === "play" ? "settings_play" : null;
    if (hedef) gitP(hedef);
  }
  function ayarKapat() { gitP(P.ayarlarDonus === "pause" ? "pause" : "menu"); }

  function kapatTik(ek) {
    if (ek === "load") return gitP(P.loadDonus === "pause" ? "pause" : "menu");
    if (ek === "pause") return pauseKapat();
    if (ek === "item") { P.seciliEsya = null; return pencereKapat(); }
    if (PENCERELER.has(ek)) return pencereKapat();
    return gitP(gunEkrani());
  }

  function yuvaYukle(h) {
    if (h.kapali) { toast("Slot is empty"); return; }
    const et = h.etiket || "";
    if (!/slot 1/i.test(et)) { toast("Slot is empty"); return; }
    if (kayit) {
      P = Object.assign(demoAlanlari(), JSON.parse(JSON.stringify(kayit)), { onizleme: false, yazi: durum.yazi || "", pencereYigini: [], pauseDonus: null, ayarlarDonus: "menu", loadDonus: "menu" });
      // Kayıttaki güncellenebilir alanlar
      if (!P.alimlar) P.alimlar = {};
      if (!Array.isArray(P.sahipEsya)) P.sahipEsya = [];
    } else {
      P.vakit = "day";
    }
    P.vakit = "day"; P.saat = "00:00"; P.hiz = 1; P.raporGecmis = false; P.pencereYigini = []; P.onizleme = false;
    gitP(gunEkrani());
    toast(kayit ? "Loaded Slot 1" : "Loaded Slot 1 — day 1");
  }

  function cekmeceSekmesi(ik, et) {
    const hedef = CEKMECE_SEKMESI[ik];
    if (!hedef) { toast(`${et || "Stage"} shop: no preview screen (mock)`); return; }
    P.cekmece = true;
    gitP(hedef);
  }

  function esyaAksiyonu(h, ek) {
    const sin = (h.sinif || "").split(/\s+/);
    const esya = P.seciliEsya || { ad: "Roulette table", fiyat: 3000, ikon: "roulette-1ace6b58f8" };
    if (sin.includes("sell")) {
      const geri = Math.round((esya.fiyat || 0) / 2);
      P.para += geri;
      P.sahipEsya = P.sahipEsya.filter(x => !(x.ad === esya.ad && x.fiyat === esya.fiyat));
      P.seciliEsya = null;
      P.pencereYigini = [];
      toast(`Sold ${esya.ad} for ${para(geri)}`);
      gitP(P.ilkGun ? "first_day" : gunEkrani());
      return;
    }
    if (sin.includes("turn-left")) return toast(`${esya.ad}: turned left (mock)`);
    if (sin.includes("turn-right")) return toast(`${esya.ad}: turned right (mock)`);
    if (sin.includes("move")) return toast("Move mode (mock)");
    if (sin.includes("copy")) return toast(`${esya.ad}: copied (mock)`);
    if (sin.includes("box")) return toast(`${esya.ad}: stored in box (mock)`);
  }

  function sonrakiGun() {
    if (P.raporGecmis) {
      P.raporGecmis = false; P.vakit = "day";
      gitP(gunEkrani());
      toast(`Back to day ${P.gece}`);
      return;
    }
    if (!P.sonRapor) {
      P.sonRapor = {
        gece: P.gece, place: P.mekan, gelir: 4570, gider: 2905, olay: 336, kar: 1329,
        baslangic: P.para, son: P.para + 1329,
        itibar: [P.itibar, Math.min(100, P.itibar + 2)], isi: [P.isi, Math.min(100, P.isi + 3)], tatmin: [P.tatmin, Math.min(100, P.tatmin + 20)]
      };
    }
    const r = P.sonRapor;
    P.para = r.son;
    P.itibar = r.itibar[1]; P.isi = r.isi[1]; P.tatmin = r.tatmin[1];
    P.gece += 1; P.seri = (P.seri || 0) + 1;
    P.vakit = "day"; P.saat = "00:00"; P.hiz = 1; P.raporGecmis = false; P.ilkGun = false;
    if (!P.kapasite) P.kapasite = 60;
    gitP(gunEkrani());
    toast(`Day ${P.gece} — cash ${para(P.para)}`);
  }

  function sonGece() {
    if (P.ilkGun) { toast("More opens after night 1"); return; }
    if (P.gece <= 1 && !P.sonRapor) { toast("No nights played yet"); return; }
    if (!P.sonRapor) {
      const kar = 1329;
      P.sonRapor = {
        gece: P.gece - 1, place: P.mekan, gelir: 4570, gider: 2905, olay: 336, kar,
        baslangic: P.para - kar, son: P.para,
        itibar: [Math.max(0, P.itibar - 2), P.itibar], isi: [Math.max(0, P.isi - 3), P.isi], tatmin: [Math.max(0, P.tatmin - 20), P.tatmin]
      };
    }
    P.raporGecmis = true; P.vakit = "day";
    gitP("report");
  }

  function geceyiBitir() {
    if (P.vakit !== "night") {
      P.vakit = "night";
      if (P.geceBaslangicPara == null) P.geceBaslangicPara = P.para;
      P.olayMaliyet = P.olayMaliyet || 0;
      P.saat = P.saat || "00:00";
    }
    const gelir = 4570;
    const gider = P.gider || 2105;
    const olay = P.olayMaliyet || 0;
    const kar = gelir - gider - olay;
    const bas = P.geceBaslangicPara != null ? P.geceBaslangicPara : P.para;
    const son = bas + kar;
    P.sonRapor = {
      gece: P.gece, place: P.mekan, gelir, gider, olay, kar, baslangic: bas, son,
      itibar: [P.itibar, Math.min(100, P.itibar + 2)],
      isi: [P.isi, Math.min(100, P.isi + 3)],
      tatmin: [P.tatmin, Math.min(100, P.tatmin + 20)]
    };
    P.vakit = "night"; P.raporGecmis = false;
    gitP("report");
  }

  function olaySecimi(et) {
    if (P.vakit !== "night") {
      P.vakit = "night"; P.saat = P.saat || "00:00";
      if (P.geceBaslangicPara == null) P.geceBaslangicPara = P.para;
      P.olayMaliyet = P.olayMaliyet || 0;
    }
    if (/pay/i.test(et) || /-\$/.test(et)) {
      const tutar = Math.abs(sayiAl(/\$[\d.,]+/.exec(et)?.[0] || "")) || 800;
      P.olayMaliyet = (P.olayMaliyet || 0) + tutar;
      P.isi = Math.max(0, P.isi - 10);
      P.sonSecim = { tip: "pay", tutar, metin: et };
      toast(`Paid ${para(tutar)} — heat down (mock)`);
    } else {
      P.isi = Math.min(100, P.isi + 5);
      P.sonSecim = { tip: "refuse", metin: et };
      toast("Refused — heat up (mock)");
    }
    gitP("event_result");
  }

  function olayaGit() {
    if (P.vakit !== "night") {
      P.vakit = "night"; P.saat = P.saat || "00:00";
      if (P.geceBaslangicPara == null) P.geceBaslangicPara = P.para;
      P.olayMaliyet = P.olayMaliyet || 0;
    }
    P.raporGecmis = false;
    gitP("event");
  }

  function kapiTik(h, ek) {
    const sin = (h.sinif || "").split(/\s+/);
    if (sin.includes("he-shut")) {
      const neden = (h.etiket || "").split("|").slice(1).join("|").trim() || "Not ready";
      toast(neden);
      return;
    }
    if (P.ilkGun || ek === "first_day") { toast("Buy a game table first"); return; }
    P.vakit = "night"; P.saat = "00:00"; P.hiz = 1;
    P.geceBaslangicPara = P.para; P.olayMaliyet = 0; P.sonSecim = null; P.raporGecmis = false; P.pencereYigini = [];
    gitP(geceEkrani());
    toast(`Night ${P.gece}: doors open — event strip or Prototype > Geceyi bitir`);
  }

  function rayTik(h) {
    const hedef = RAY[h.ad] || RAY[(h.etiket || "").trim()];
    if (!hedef) { toast(`${h.etiket || h.ad || "Menu"} (mock)`); return; }
    if (P.ilkGun && hedef === "map") { pencereAc("map"); toast("City map — Esc ile geri dön"); return; }
    pencereAc(hedef);
    if (hedef === "map") toast("City map — Esc ile geri dön");
  }

  function haritaTik(h, et) {
    const fiyat = sayiAl(/\$[\d.,]+/.exec(et)?.[0]) || 1500;
    if (P.para < fiyat) { toast(`Not enough cash: ${para(fiyat)} needed`); return; }
    P.para -= fiyat;
    P.mekan = "Back room"; P.sonrakiMekan = "Nightclub"; P.ilkGun = true; P.kapasite = 0;
    P.gider = 900; P.seri = 0; P.vakit = "day"; P.gece = 1; P.pencereYigini = [];
    toast("Moved in: Back room");
    gitP("first_day");
  }

  function odaSatinAl(h) {
    const bag = h.baglam || {};
    const baslik = bag.baslik || "Room";
    const anahtar = "rooms|" + baslik + "|" + (h.etiket || "").split("|")[0];
    if (P.alimlar[anahtar] || h.alindi) { toast(`${baslik}: already bought (prototype)`); return; }
    if (h.kapali) { toast(`${baslik}: ${bag.neden || "Not available"}`); return; }
    const fiyat = sayiAl(/\$[\d.,]+/.exec(h.etiket || "")?.[0]);
    if (!fiyat) { toast("Room price not found"); return; }
    if (P.para < fiyat) { toast(`Not enough cash: ${para(fiyat)} needed`); return; }
    P.para -= fiyat;
    P.alimlar[anahtar] = true;
    gonderDurum();
    toast(`Bought ${baslik} for ${para(fiyat)}`);
  }

  function krediAl(h) {
    const et = h.etiket || "";
    const anahtar = "loan|" + et;
    if (P.alimlar[anahtar]) { toast("Already borrowed this offer (prototype)"); return; }
    const tutar = sayiAl(/Borrow\s*\$[\d.,]+/i.exec(et)?.[0] || et);
    if (!tutar) { toast("Loan offer (mock)"); return; }
    P.para += tutar; P.borc = (P.borc || 0) + tutar; P.alimlar[anahtar] = true;
    gonderDurum();
    toast(`Borrowed ${para(tutar)} — cash ${para(P.para)}`);
  }

  function reklamVer(h, et) {
    const anahtar = "ranking|adverts";
    if (P.alimlar[anahtar]) { toast("Adverts already out for tonight"); return; }
    const fiyat = sayiAl(/\$[\d.,]+/.exec(et)?.[0]) || 550;
    if (P.para < fiyat) { toast(`Not enough cash: ${para(fiyat)} needed`); return; }
    P.para -= fiyat; P.isi = Math.min(100, P.isi + 6); P.alimlar[anahtar] = true;
    gonderDurum();
    toast(`Adverts out: heat +6 (mock), cash -${para(fiyat)}`);
  }

  function galaYap(h, et) {
    const anahtar = "gala";
    if (P.alimlar[anahtar]) { toast("Gala already hosted (prototype)"); return; }
    const fiyat = sayiAl(/\$[\d.,]+/.exec(et)?.[0]) || 30000;
    if (P.para < fiyat) { toast(`Not enough cash: gala costs ${para(fiyat)}`); return; }
    P.para -= fiyat; P.itibar = Math.min(100, P.itibar + 3); P.isi = Math.max(0, P.isi - 5); P.alimlar[anahtar] = true;
    gonderDurum();
    toast(`Gala hosted for ${para(fiyat)}: reputation +3, heat -5 (mock)`);
  }

  function aracIsle(a) {
    switch (a) {
      case "undo": return toast("Nothing to undo");
      case "redo": return toast("Nothing to redo");
      case "photo": P.foto = !P.foto; return toast(`Photo mode: ${P.foto ? "on" : "off"} (mock)`);
      case "sound": P.ses = !P.ses; return toast(`Sound: ${P.ses ? "on" : "off"}`);
      case "help": return pencereAc("help");
      case "pause": return pauseAc();
      case "walls": return toast("Walls: lowered (mock)");
      case "grid": return toast("Snap to grid (mock)");
      case "heatmap": return toast("Heat map (mock)");
      case "camL": return toast("Camera turned left");
      case "camR": return toast("Camera turned right");
      case "fit": return toast("Camera fit to hall");
      case "pause-sim": P.hiz = 0; return toast("Simulation paused (speed 0)");
      case "storage": return toast(P.sahipEsya.length ? `Storage: ${P.sahipEsya.length} items` : "Storage is empty");
    }
  }

  // ---------- tıklama yönlendirmesi ----------
  function tikIsle(h) {
    const ek = durum.ekran;
    if (P.onizleme) esync(h, ek);
    const sin = (h.sinif || "").split(/\s+/);
    const varMi = c => sin.includes(c);
    const et = (h.etiket || "").replace(/\s+/g, " ").trim();
    const bag = h.baglam || {};
    const ik = h.ikon || "";

    if (h.kart) return kartTik(h.kart, h);
    if (varMi("sv-level")) return yeniOyunBaslat(et);
    if (varMi("menu")) return menuTik(et, ek);

    if (ek.startsWith("settings_")) {
      if (varMi("tab")) return ayarSekmesi(et);
      if (varMi("x") || et === "Done") return ayarKapat();
    }
    if (varMi("sv-cancel")) return gitP("menu");
    if (varMi("sv-pick-btn")) return yuvaYukle(h);
    if (ek === "load" && et === "Back") return gitP(P.loadDonus === "pause" ? "pause" : "menu");
    if (varMi("x")) return kapatTik(ek);

    if (varMi("vs-tab")) return gitP(/look/i.test(et) ? "venue_look" : "venue");
    if (varMi("staff-btn")) {
      if (varMi("tab")) return gitP(/hire/i.test(et) ? "hire" : "staff");
      if (varMi("refresh")) {
        if (P.para < 100) { toast("Not enough cash ($100)"); return; }
        P.para -= 100; gonderDurum(); toast("New candidates ($100)"); return;
      }
      if (varMi("fill")) return toast("Not enough staff to fill every table");
      if (varMi("train-all")) return toast("All staff trained (+1)");
      if (varMi("small")) return pencereAc("staff");
      if (varMi("wide")) return toast(`Table: ${et} (mock)`);
      return;
    }
    if (varMi("tab")) {
      if (bag.cekmece) return cekmeceSekmesi(ik, et);
      return;
    }
    if (varMi("he-act")) return esyaAksiyonu(h, ek);
    if (varMi("ev-choice")) return olaySecimi(et);
    if (varMi("ev-next")) return geceyiBitir();

    if (ek === "report") {
      if (varMi("rp-next") || /next day/i.test(et)) return sonrakiGun();
      if (varMi("rp-more-btn") || /details/i.test(et)) return toast("Night report details (mock)");
    }
    if (ek === "ending" || ek === "badges") {
      if (varMi("cr-tab")) {
        if (/^Summary/i.test(et)) return gitP("ending");
        if (/^Badges/i.test(et)) return gitP("badges");
        if (/^Nights/i.test(et)) { P.pencereYigini = [ek]; return gitP("stats"); }
        return;
      }
      if (varMi("cr-keep")) {
        if (/Keep playing/i.test(et)) { P.vakit = "day"; P.saat = "00:00"; return gitP(gunEkrani()); }
        return toast("Last call (mock)");
      }
      if (varMi("cr-menu")) return gitP("menu");
    }

    if (varMi("vs-toggle")) return toast("House way: choose (mock)");
    if (varMi("rooms-buy")) return odaSatinAl(h);
    if (varMi("rooms-role")) {
      if (h.ad === "open-items" || /open items/i.test(et)) { P.pencereYigini = []; P.cekmece = true; return gitP("shop_equipment"); }
      return pencereAc("staff");
    }
    if (varMi("rooms-swap")) return toast("Room order changed (mock)");
    if (varMi("loan-offer")) return krediAl(h);
    if (varMi("rank-hall")) return toast(`Rival: ${et} (mock)`);
    if (varMi("rank-next")) return reklamVer(h, et);
    if (varMi("goals-buy")) return galaYap(h, et);
    if (varMi("poster-trigger")) return toast("Night poster (mock)");
    if (varMi("map-go")) return haritaTik(h, et);
    if (varMi("he-top-btn") || h.ad === "storage") return toast(P.sahipEsya.length ? `Storage: ${P.sahipEsya.length} items` : "Storage is empty");

    if (varMi("fn-later")) return toast("More opens after night 1");
    if (varMi("he-last-btn") || h.ad === "Last night") return sonGece();
    if (varMi("open")) return kapiTik(h, ek);
    if (varMi("he-tile") || varMi("he-menu")) return rayTik(h);

    if (h.arac) {
      const a = ARAC[ik];
      if (a) return aracIsle(a);
      return toast(et || "Tool (mock)");
    }
    if (varMi("ev-strip-row") || varMi("ev-pin") || varMi("ev-anchor") || varMi("ev-strip")) return olayaGit();
    if (varMi("br-pick") || varMi("edge-rule") || varMi("wear-fund-opt") || varMi("staff-role-btn")) return;

    // Eski kabuk eşlemesi: başlıkla ekran bul
    const hedef = EKRANLAR.find(k => k.title === et || k.title === "Settings: " + et || k.title === "Shop: " + et);
    if (hedef) return gitP(hedef.name);
    toast(et ? `Prototype: "${kisalt(et)}" için eylem yok` : "Prototype: bu düğmenin eylemi yok");
  }

  // ---------- klavye ----------
  function tusIsle(tus) {
    if (tus === "Escape") {
      const ek = durum.ekran;
      if (ek === "pause") return pauseKapat();
      if (ek.startsWith("settings_")) return ayarKapat();
      if (ek === "new_game") return gitP("menu");
      if (ek === "load") return gitP(P.loadDonus === "pause" ? "pause" : "menu");
      if (ek === "item") { P.seciliEsya = null; return pencereKapat(); }
      if (PENCERELER.has(ek)) return pencereKapat();
      if (ek === "report") return toast("Use Next day to continue.");
      if (ek === "event" || ek === "event_result") {
        if (P.vakit === "night") return gitP(geceEkrani());
        return;
      }
      if (ek === "menu" || ek === "ending" || ek === "badges") return;
      if (ek.startsWith("day_heat") || ek.startsWith("night_heat") || ek.startsWith("shop_") || ek === "first_day" || ek === "casino") {
        P.pauseDonus = ek;
        gitP("pause");
      }
      return;
    }
    const ek = durum.ekran;
    const oyunda = ek.startsWith("day_heat") || ek.startsWith("night_heat") || ek.startsWith("shop_") || ek === "first_day" || ek === "casino";
    if (tus === "Space") {
      if (!oyunda) return;
      if (P.hiz > 0) { P.oncekiHiz = P.hiz; P.hiz = 0; toast("Speed: paused"); }
      else { P.hiz = P.oncekiHiz || 1; toast(`Speed: ${P.hiz}x`); }
      hizGonder(); guncellePanel();
      return;
    }
    if (tus === "1" || tus === "2" || tus === "3") {
      if (!oyunda && !PENCERELER.has(ek)) return;
      P.hiz = Number(tus);
      hizGonder(); guncellePanel();
      toast(`Speed: ${tus}x`);
    }
  }

  // ---------- kablolama ----------
  addEventListener("message", e => {
    if (e.source !== sayfa.contentWindow) return;
    const m = e.data;
    if (!m || !m.prototip) return;
    if (m.tur === "hazir") { gonderDurum(); return; }
    if (m.tur === "tik") tikIsle(m.h || {});
    else if (m.tur === "hiz") { P.hiz = Number(m.deger) || 0; guncellePanel(); }
    else if (m.tur === "cekmece") { P.cekmece = !!m.acik; guncellePanel(); }
    else if (m.tur === "yazi") {
      P.yazi = m.deger === "_large" ? "_large" : "";
      P.onizleme = false;
      gitP(durum.ekran);
      toast(P.yazi ? "Text size: Large" : "Text size: Normal");
    }
    else if (m.tur === "bilgi") toast(m.mesaj);
    else if (m.tur === "tus") tusIsle(m.tus);
  });

  addEventListener("kabuk:ciz", e => {
    const d = e.detail || {};
    const ek = d.ekran || durum.ekran;
    P.yazi = d.yazi || "";
    if (d.kaynak === "liste") {
      P.onizleme = true;
      setTimeout(gonderDurum, 0);
    } else if (d.kaynak === "arac" && !P.onizleme) {
      const m = /^(day|night)_heat(\d+)$/.exec(ek);
      if (m) {
        P.vakit = m[1] === "night" ? "night" : "day";
        P.isi = Number(m[2]);
        if (P.vakit === "day") P.saat = "00:00";
      }
    }
    guncellePanel();
  });

  addEventListener("keydown", e => {
    const t = e.target;
    if (t && t.closest && t.closest("#pt-panel")) return; // panel Esc'i kendi kapatır
    if (t && /^(INPUT|SELECT|TEXTAREA)$/.test(t.tagName)) return;
    if (e.key === "Escape") { e.preventDefault(); tusIsle("Escape"); return; }
    // Hız kısayolları yalnız sayfada serbestken çalışır; bir düğmede Boşluk düğmeyi basar.
    if (t && t !== document.body && t !== document.documentElement) return;
    if (e.code === "Space") { e.preventDefault(); tusIsle("Space"); }
    else if (["1", "2", "3"].includes(e.key) && !e.ctrlKey && !e.altKey && !e.metaKey) { e.preventDefault(); tusIsle(e.key); }
  });

  sayfa.addEventListener("load", () => setTimeout(gonderDurum, 0));
  setTimeout(gonderDurum, 300);
  guncellePanel();
})();
