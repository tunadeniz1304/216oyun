// Önizleme kabuğu: ekran, boy, yazı boyu, gündüz/gece ve ısı seçimi. Seçim adreste durur, bağlantı paylaşılabilir.
const $ = id => document.getElementById(id);
const durum = { ekran: "day_heat10", yazi: "" };
[durum.ekran, durum.yazi = ""] = (location.hash.slice(1) || "day_heat10,").split(",");
const dolu = /^(day|night)_heat(\d+)$/;
const yuzde = new Intl.NumberFormat("tr-TR", { style: "percent", maximumFractionDigits: 0 });

// Ekran listesi 37 satırlık tek bir kuyruk olmasın: kategoriye göre süzülür (Miller: 7±2), arama değil.
const KATEGORI = [
  ["oyun", "Oyun", ["first_day", "day_heat10", "day_heat45", "day_heat85", "night_heat10", "night_heat45", "night_heat85", "casino", "pause", "event", "event_result", "report"]],
  ["dukkan", "Dükkân", ["shop_tables", "shop_machines", "shop_bar_seating", "shop_decor", "shop_equipment", "shop_floors_walls"]],
  ["pencereler", "Pencereler", ["item", "staff", "hire", "rooms", "venue", "venue_look", "loans", "ranking", "stats", "help"]],
  ["giris", "Giriş", ["menu", "new_game", "load"]],
  ["harita", "Harita ve son", ["map", "ending", "badges"]],
  ["ayarlar", "Ayarlar", ["settings_sound", "settings_screen", "settings_play"]]
];
const ekranKategori = {};
for (const [id, , list] of KATEGORI) for (const n of list) ekranKategori[n] = id;
const bilinmeyen = EKRANLAR.filter(e => !ekranKategori[e.name]).map(e => e.name);
if (bilinmeyen.length) KATEGORI.push(["diger", "Diğer", bilinmeyen]);

const seciliKategori = () => $("kategori").value;
for (const [id, ad, list] of KATEGORI) {
  const o = document.createElement("option");
  o.value = id; o.textContent = `${ad} (${list.length})`;
  $("kategori").append(o);
}

const dugmeler = $("ekran-dugmeleri");
for (const e of EKRANLAR) {
  const b = document.createElement("button");
  b.type = "button";
  b.id = "ekran-" + e.name;
  b.textContent = e.title;
  b.dataset.ekran = e.name;
  b.onclick = () => git(e.name, "liste");
  dugmeler.append(b);
}

function listeSuz() {
  const kat = seciliKategori();
  for (const b of dugmeler.children) b.hidden = ekranKategori[b.dataset.ekran] !== kat;
}

$("kategori").value = ekranKategori[durum.ekran] || KATEGORI[0][0];
$("kategori").onchange = listeSuz;
listeSuz();

function git(ekran, kaynak = "liste") { durum.kaynak = kaynak; durum.ekran = ekran; ciz(); }

function ozetYaz() {
  const ad = EKRANLAR.find(e => e.name === durum.ekran)?.title ?? durum.ekran;
  $("ust-ozet").textContent = `Ekran: ${ad} · ${$("boy").value}${durum.yazi ? " · Large yazı" : ""}`;
  document.title = `${ad} — House Edge arayüzü`;
}

function ciz() {
  const dosya = durum.ekran + durum.yazi, m = durum.ekran.match(dolu);
  history.replaceState(null, "", "#" + durum.ekran + "," + durum.yazi);
  if ($("sayfa").dataset.dosya !== dosya) {
    $("sayfa").dataset.dosya = dosya;
    $("sayfa").src = `screens/${dosya}.html`;
    $("resim").src = `oyun/${dosya}.webp`;
    $("ayri").href = `screens/${dosya}.html`;
  }
  // Prototip başka kategoriden bir ekrana geçtiyse süzgeç onu gösterecek şekilde açılır.
  const kat = ekranKategori[durum.ekran];
  if (kat && (durum.kaynak === "prototip" || !dugmeler.querySelector("button[aria-current]")) && seciliKategori() !== kat) { $("kategori").value = kat; listeSuz(); }
  for (const b of dugmeler.children) {
    const secili = b.dataset.ekran === durum.ekran;
    b.toggleAttribute("aria-current", secili);
    if (secili) b.setAttribute("aria-current", "page");
  }
  for (const b of $("yazi").querySelectorAll("button")) b.setAttribute("aria-pressed", String(b.dataset.v === durum.yazi));
  for (const b of $("vakit").querySelectorAll("button")) b.setAttribute("aria-pressed", String(!!m && b.dataset.v === m[1]));
  for (const b of $("isi").querySelectorAll("button")) { b.setAttribute("aria-pressed", String(!!m && b.dataset.v === m[2])); b.disabled = !m; }
  ozetYaz();
  sigdir();
  dispatchEvent(new CustomEvent("kabuk:ciz", { detail: { ekran: durum.ekran, yazi: durum.yazi, kaynak: durum.kaynak || "baslangic", dosya } }));
}

function sigdir() {
  const [w, h] = $("boy").value.split("×").map(Number), k = Math.min(1, $("alan").clientWidth / w, $("alan").clientHeight / h);
  Object.assign($("cerceve").style, { width: w + "px", height: h + "px", transform: `scale(${Math.max(0.05, k)}) translate(-50%, -50%)` });
}

$("boy").onchange = () => { ozetYaz(); sigdir(); };
$("oyun").oninput = e => { $("resim").style.opacity = e.target.value / 100; $("oyun-deger").value = yuzde.format(e.target.value / 100); };
$("yazi").onclick = e => { if (e.target.dataset.v !== undefined) { durum.yazi = e.target.dataset.v; durum.kaynak = "arac"; ciz(); } };
$("vakit").onclick = e => { if (e.target.dataset.v) git(`${e.target.dataset.v}_heat${durum.ekran.match(dolu)?.[2] ?? 10}`, "arac"); };
$("isi").onclick = e => { if (e.target.dataset.v) git(`${durum.ekran.match(dolu)?.[1] ?? "day"}_heat${e.target.dataset.v}`, "arac"); };
addEventListener("resize", sigdir);
addEventListener("message", e => {
  if (e.data?.prototip) return; // prototip tıklamaları prototip.js'e gider
  const ad = String(e.data?.dugme ?? "");
  if (ad === "x") return git("day_heat10");
  const hedef = EKRANLAR.find(k => k.title === ad || k.title === "Settings: " + ad || k.title === "Shop: " + ad);
  if (hedef) git(hedef.name);
});
ciz();
