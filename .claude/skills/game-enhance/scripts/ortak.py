"""İki betiğin ortak listeleri ve denetimi."""
import re

PAKET = {  # ad: (başlık, ilk bakış, son bakış)
    "mekanik": ("Mekanik", 1, 5), "strateji": ("Strateji", 6, 10), "kumar": ("Kumar", 11, 15),
    "insanlar": ("İnsanlar", 16, 20), "mekan": ("Mekân", 21, 25), "gorsellik": ("Görsellik", 26, 30),
    "his": ("His", 31, 35), "ses": ("Ses", 36, 40), "hikaye": ("Hikâye", 41, 45),
    "uzun-vade": ("Uzun vade", 46, 50), "disaridan": ("Dışarıdan", 51, 55), "cilgin": ("Çılgın", 56, 60),
    "yeralti": ("Yeraltı & Mafya", 61, 65), "minigame": ("Mini Oyunlar", 66, 70),
    "yeni-mekan": ("Yeni Mekânlar", 71, 75), "yasayan-olay": ("Yaşayan Olaylar", 76, 80),
}
TUR = {"duyu": "Duyu", "hayal": "Hayal", "hikaye": "Hikâye", "zorluk": "Zorluk", "birliktelik": "Birliktelik",
       "kesif": "Keşif", "ifade": "Kendini ifade", "rahatlama": "Rahatlama"}
EMEK = {"S": "Bir gün içinde", "M": "Birkaç gün", "L": "Bir iki hafta", "XL": "Daha uzun"}

# Abartı kalıpları: `cilgin` dışında görülürse fikir küçültülür ya da elenir.
ABARTI = [
    (r"yılda birkaç gece", "kalıp: 'yılda birkaç gece'"),
    (r"\b(binlerce|yüzlerce|on binlerce)\b", "ölçek abartısı"),
    (r"\bdev\b", "ölçek abartısı: dev"),
    (r"\bmasal\b|\bbüyülü\b|\bsihirli\b", "masal dili"),
]
# Taşınma kalıbı tek başına suç değil (nehir gemisi gibi gerçek bir işletme fikri olabilir); insan bakar.
MEKAN_TASIMA = re.compile(r"(salon|mekân|mekan|kumarhane|kulüp|kahvehane|şehir).{0,60}(taşın|göç)|başka bir yere taşın|saray")


def _metin(f):
    return " ".join(str(f.get(k, "")) for k in ("baslik", "ozet", "an")).replace("İ", "i").lower()


def abarti_uyarilari(f):
    """Fikrin başlık, özet ve anında abartı kalıbı varsa adlarını döndürür."""
    metin = _metin(f)
    return [ad for kalip, ad in ABARTI if re.search(kalip, metin)]


def tasima_uyarisi(f):
    """Mekânı başka yere taşıma kalıbı varsa uyarı döndürür; gerçek dayanağı insan denetler."""
    if MEKAN_TASIMA.search(_metin(f)):
        return "taşınma kalıbı: gerçek bir işletme kararına dayanıyor mu?"
    return None


def emek_uyarisi(f):
    """Mekân taşıyan fikrin emeği küçük yazılmışsa uyarı döndürür."""
    if f.get("emek") in ("S", "M") and MEKAN_TASIMA.search(_metin(f)):
        return "mekân/düzen değiştiren fikir S ya da M yazılmış; emek en az L olmalı"
    return None


def eksikler(f, tam):
    """Fikrin sorunlarını liste olarak verir. tam: sayfa kartı mı, ham fikir mi."""
    s = [f"{k} boş" for k in ("id", "paket", "baslik", "ozet", "an", *(("bugun", "neden", "ilk_deneme", "risk", "nasil_calisir") if tam else ())) if not f.get(k)]
    if f.get("paket") not in PAKET:
        return s + [f"paket tanınmıyor: {f.get('paket')}"]
    _, a, b = PAKET[f["paket"]]
    if not isinstance(f.get("bakis"), int) or not a <= f["bakis"] <= b:
        s.append(f"bakis {a}-{b} arasında olmalı")
    if f.get("emek") not in EMEK:
        s.append("emek S, M, L ya da XL olmalı")
    if not 1 <= len(f.get("eglence_turu", [])) <= 3 or any(t not in TUR for t in f.get("eglence_turu", [])):
        s.append("eglence_turu 1-3 tane ve listeden olmalı")
    for i in f.get("ilham", []):
        if not i.get("ad") or i.get("adres") and not i["adres"].startswith(("https://", "http://")):
            s.append("ilham adı boş ya da adresi http ile başlamıyor")
    if tam:
        p = f.get("puan", {})
        if any(p.get(k) not in (1, 2, 3, 4, 5) for k in ("eglence", "ozgunluk", "uyum")):
            s.append("puan: eglence, ozgunluk, uyum 1-5 olmalı")
        if f["paket"] == "gorsellik" and not f.get("taslak"):
            s.append("görsellik fikrinde taslak zorunlu")
    return s
