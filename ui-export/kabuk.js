// Önizleme kabuğu: ekran, boy, yazı boyu, gündüz/gece ve ısı seçimi. Seçim adreste durur, bağlantı paylaşılabilir.
const $ = id => document.getElementById(id);
const durum = { ekran: "day_heat10", yazi: "" };
[durum.ekran, durum.yazi = ""] = (location.hash.slice(1) || "day_heat10,").split(",");
const dolu = /^(day|night)_heat(\d+)$/;

for (const e of EKRANLAR) {
  const b = document.createElement("button");
  b.textContent = e.title;
  b.dataset.ekran = e.name;
  b.onclick = () => git(e.name, "liste");
  $("liste").append(b);
}

function git(ekran, kaynak = "liste") { durum.kaynak = kaynak; durum.ekran = ekran; ciz(); }

function ciz() {
  const dosya = durum.ekran + durum.yazi, m = durum.ekran.match(dolu);
  history.replaceState(null, "", "#" + durum.ekran + "," + durum.yazi);
  if ($("sayfa").dataset.dosya !== dosya) {
    $("sayfa").dataset.dosya = dosya;
    $("sayfa").src = `screens/${dosya}.html`;
    $("resim").src = `oyun/${dosya}.webp`;
    $("ayri").href = `screens/${dosya}.html`;
  }
  for (const b of $("liste").children) b.toggleAttribute("aria-current", b.dataset.ekran === durum.ekran);
  for (const b of $("yazi").querySelectorAll("button")) b.ariaPressed = b.dataset.v === durum.yazi;
  for (const b of $("vakit").querySelectorAll("button")) b.ariaPressed = !!m && b.dataset.v === m[1];
  for (const b of $("isi").querySelectorAll("button")) { b.ariaPressed = !!m && b.dataset.v === m[2]; b.disabled = !m; }
  sigdir();
  dispatchEvent(new CustomEvent("kabuk:ciz", { detail: { ekran: durum.ekran, yazi: durum.yazi, kaynak: durum.kaynak || "baslangic", dosya } }));
}

function sigdir() {
  const [w, h] = $("boy").value.split("×").map(Number), k = Math.min(1, $("alan").clientWidth / w, $("alan").clientHeight / h);
  Object.assign($("cerceve").style, { width: w + "px", height: h + "px", transform: `scale(${k}) translate(-50%, -50%)` });
}

$("boy").onchange = sigdir;
$("oyun").oninput = e => $("resim").style.opacity = e.target.value / 100;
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
