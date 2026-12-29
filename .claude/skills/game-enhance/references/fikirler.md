# Fikir dosyaları

Sade Türkçe, kısa cümle, terim yok. Okuyan kod bilmeyebilir. Oyunda görünecek yazılar İngilizce verilir.

## 1. `ham.json` (her paket, eleme öncesi)

Kısa tutulur: burada sayı ve çeşitlilik önemlidir.

```json
{
  "paket": "strateji",
  "fikirler": [{
    "id": "rakibe-koz-satmak",
    "bakis": 9,
    "baslik": "Rakibin hilecisini ona geri sat",
    "ozet": "Yakaladığın hileciyi polise vermek yerine rakibin salonuna yollarsın.",
    "an": "Rakibin gecesi çökerken gazetede senin adın geçmez.",
    "ilham": [{"ad": "Kaynağın adı", "adres": "https://...", "ne": "Oradan alınan düşünce"}],
    "eglence_turu": ["zorluk", "hikaye"],
    "emek": "M"
  }],
  "kusurlar": ["Gezerken görülen, game-review'a bırakılan sorun"],
  "bakilmadi": ["Yapılamayan şey ve nedeni"]
}
```

- `bakis` 1-60, paketin kendi aralığında.
- `an`: oyuncunun başına gelen **tek sahne**. "Daha eğlenceli olur" an değildir. Yazılamıyorsa fikir henüz fikir değildir. Oyuncunun
  kendi mekânında, bu dünyada geçer; masal, mucize, bir gecede mekân değiştirme ya da "yılda birkaç gece" kalıbı burada görünüyorsa
  fikir abartılıdır, küçült.
- `ilham` boş olabilir; o zaman fikir kendindir ve sayfada öyle yazar.
- `eglence_turu`: `duyu`, `hayal`, `hikaye`, `zorluk`, `birliktelik`, `kesif`, `ifade`, `rahatlama` (MDA çalışmasındaki sekiz tür). 1-3 tane.
- `emek`: `S` bir gün içinde · `M` birkaç gün · `L` bir iki hafta · `XL` daha uzun. Tahmindir, abartılmaz: var olan bir değeri
  ya da efekti değiştirmek S; yeni animasyon, model ya da arayüz M; yeni oda, kişi tipi ya da kural seti L; binayı ya da mekânı
  taşımak, yeni 3D set L/XL. Yanlış emek, fikri hak etmediği bölüme düşürür.
- **Abartı kokusu:** "yılda birkaç gece", "binlerce", "yüzlerce", "dev", "masal", "sihir" gibi ifadeler fikrin abartıya kaçtığını
  gösterir. "Bir gece salon başka bir yere taşınır" da ancak gerçek bir işletme uygulamasına dayanıyorsa (nehir gemisi gibi) olur.
  `cilgin` dışında bu kalıplar kullanılmaz.

## 2. `fikirler.json` (elemeden sonra, sayfanın verisi)

```json
{
  "oyun": "House Edge", "kapsam": "Tam oyun", "tarih": "2026-12-27", "surum": "3accf557",
  "sonuc": "Bu turdan çıkan en önemli yön, tek cümle.",
  "nasil": "Kaç gece oynandı, kaç kaynak okundu, kaç ham fikirden kaçı kaldı.",
  "fikirler": [{
    "id": "rakibe-koz-satmak", "paket": "strateji", "bakis": 9,
    "baslik": "...", "ozet": "...", "an": "...",
    "nasil_calisir": ["Oyuncu ne yapar", "Oyun ne cevap verir", "Sonucu nerede görülür"],
    "bugun": "Oyunda bugün bunun yerinde ne var.",
    "neden": "Oyuna ne katar, hangi sönük anı doldurur; büyük işte gerçek dayanağı da yazar.",
    "ilk_deneme": "Fikrin tutup tutmadığını gösterecek en küçük sürüm ve neye bakılacağı.",
    "risk": "Neden tutmayabilir.",
    "ilham": [], "eglence_turu": ["zorluk"], "emek": "M",
    "puan": {"eglence": 4, "ozgunluk": 5, "uyum": 4},
    "cilgin": false,
    "guclendirir": ["baska-fikir-id"],
    "dokunur": ["Assets/Scripts/Tycoon/Economy/Rivals.cs"],
    "fotolar": [{"dosya": "strateji/rakip.png", "aciklama": "Bugünkü rakip ekranı", "alt": "...", "isaret": [10, 20, 30, 10], "kirp": [0, 0, 100, 100]}],
    "taslak": {"dosya": "strateji/rakip-taslak.svg", "aciklama": "Olabilecek hali", "alt": "..."}
  }],
  "elenenler": [{"baslik": "...", "paket": "kumar", "neden": "Oyunda var: poster gecesi"}],
  "kusurlar": ["..."], "bakilmadi": ["..."]
}
```

- `fotolar`: `game-review` ile aynı biçim, yer yüzdedir. `dosya` yolu `fikirler.json` dosyasına göredir.
- `taslak`: `.svg`, `.png`, `.jpg` ya da `.webp`. SVG içinde betik ve dış adres olmaz. `gorsellik` paketinde **zorunlu**, `mekan` ve
  `his` paketlerinde beklenir. En iyi taslak bugünkü fotoğrafın üstüne çizilendir. Taslak, oyundan alınmış gerçek görüntü gibi
  sunulmaz; sayfa üstüne "Taslak" yazar. Taslak da gerçekçi olur: oyunun dünyasına ait, işletmenin yapabileceği bir şey; masal
  sahnesi, havada duran ya da nedensiz eklenen yapı çizilmez.
- `taslak.zemin`: isteğe bağlı fotoğraf. Verilirse SVG onun **üstüne** biner; SVG saydam ve `viewBox="0 0 1600 900"` olur. SVG içinde
  `<animate>` ile hareket gösterilebilir. En anlaşılır taslak budur.
- `filmler`: bugünkü hareketi gösterir, biçimi `game-review` ile aynıdır.
- Bugün hiç olmayan bir şeyde fotoğraf zorunlu değildir, `bugun` alanı yeter.
- `dokunur` koda bakılarak yazılır. Bakılmadıysa boş bırakılır.
- `cilgin`: fikir oyunun temelini değiştiriyorsa ya da yapımı ekibin gücünü aşıyorsa `true`. Paketi ne olursa olsun kullanılır.
- `risk` boş bırakılmaz. Riski bulunamayan fikir yeterince düşünülmemiştir. Abartı riski de yazılır: ilk görüşte şaşırtıp üçüncü
  görüşte sıradanlaşır mı, oyunun tonuna uymaz mı?

## Taslağı Grok ile yapmak

En iyi sonucu oyunun kendi fotoğrafını Grok'a düzeltmek verir (`grok` skill'i, `image_edit`). Her tarifte şunlar yazılır:
- Aynı kamera açısı, aynı bina ve eşya yerleri, aynı oyuncak gibi 3D tarz ve renkler. Yalnız istenen şey değişir.
- **Her şey bir yere bassın.** Sokak, kaldırım ve komşu binalar silinmez, yerlerine uzak şehir manzarası konmaz. Tuna'nın itirazı
  (27 Aralık 2026): çatı katı taslağında salon "uçurumda, havada asılı gibi" durmuştu, yağmurlu sokak ise "baya iyi" idi.
- Mekân başka yere taşınıyorsa (çatı, gemi, bodrum) onu taşıyan şey de çizilir: çatının altındaki katlar, geminin gövdesi ve su.
- Çıkan her görsele bakılır. Havada duran, iç içe geçen, oyunun tarzından kopan görsel yeniden yaptırılır.
- Masal sahnesi, bir gecede başka yere taşınan salon, doğaüstü gösteri çizilmez; öyle bir taslak isteniyorsa önce fikir küçültülür.
