// Sayfayı pencereye sığdırır ve örnek yazıları yerine koyar.
const main = document.querySelector("main");
const sigdir = () => main.style.setProperty("--olcek", Math.min(innerWidth / parseFloat(main.style.width), innerHeight / parseFloat(main.style.height)));
addEventListener("resize", sigdir);
sigdir();
for (const l of document.querySelectorAll("[data-text]")) l.innerText = (window.MOCK || {})[l.dataset.text] ?? "";
// oyundaki düğmeler ekran değiştirir: kabuk dinler (index.html)
main.addEventListener("click", e => {
  const b = e.target.closest(".x, .he-menu, .tab, .menu, .btn");
  if (b) parent.postMessage({ dugme: b.classList.contains("x") ? "x" : b.dataset.name || b.textContent.trim() }, "*");
});
