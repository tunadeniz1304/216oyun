# bulgular.json

Yazılar sade Türkçe, kısa cümle, terim yok. Okuyan kişi kodu bilmeyebilir: kod yeri yalnız `kanit` içinde geçer.
Oyundaki düğme ve yazı adları ekranda göründüğü gibi (İngilizce) yazılır.

```json
{
  "oyun": "House Edge",
  "kapsam": "İnşa ve özelleştirme",
  "tarih": "2026-12-23",
  "surum": "e8e2640",
  "sonuc": "İncelemenin tek cümlelik sonucu.",
  "nasil": "Hangi mekânlarda ne kadar oynandı, kaç kontrole bakıldı.",
  "bulgular": [
    {
      "id": "kisa-ad",
      "baslik": "Sorunu söyleyen tam cümle",
      "grup": "yapabildikleri | anlattiklari | kararlar | sayilar | zaman | dunya | saglamlik | gorsel | canlilik",
      "denetim": 12,
      "karar": "kaldir | sadelestir | derinlestir | ekle | duzelt",
      "onem": 3,
      "is": "S | M | L",
      "ne_oluyor": "Oyuncu ne görüyor. Ölçülen sayı burada.",
      "neden_sorun": "Oyuna ne zararı var.",
      "oneri": "Ne yapılmalı, somut.",
      "benzer_oyun": "Benzer oyunlarda nasıl (isteğe bağlı).",
      "tersi": "Böyle kalması için en iyi gerekçe ve neden yetmediği.",
      "karar_notu": "Ekip kararıyla ilişkisi (isteğe bağlı).",
      "guven": "emin | elle bak",
      "kurallar": [{"kod": "O2", "ad": "Seçimin sonucu var mı"}],
      "adimlar": ["Bunu kendin görmek için: oyunda yapılacak adımlar"],
      "kanit": [{"yer": "Assets/Scripts/X.cs:12", "not": "Orada ne yazıyor"}],
      "fotolar": [{
        "dosya": "saksi.png",
        "aciklama": "Fotoğrafta neye bakılacağı",
        "alt": "Görmeyen biri için fotoğrafta ne olduğu",
        "isaret": [48.2, 35.8, 9.1, 12.9],
        "kirp": [30, 20, 60, 60]
      }],
      "filmler": [{"kareler": "rulet", "adet": 6, "aralik": 0.5, "kirp": [30, 20, 60, 60], "aciklama": "Üç saniye boyunca fişler yerinde", "alt": "..."}],
      "tablolar": [{"baslik": "Seçenekler", "sutunlar": ["Seçenek", "Bedel", "Tutmazsa"], "satirlar": [["Pay", "$200", "-"]], "vurgu": [0], "kaynak": "Events/X.cs:40"}],
      "grafikler": [{"baslik": "Dekor arttıkça gelen müşteri", "x": "Appeal", "y": "Müşteri", "seriler": [{"ad": "Kulüp", "noktalar": [[0, 10], [5, 18]]}], "isaret": {"x": 5, "ad": "Tavan"}, "kaynak": "NightNumbers.cs:30"}]
    }
  ],
  "iyi": [{"baslik": "Doğru yapılan şey", "neden": "Neden iyi, dokunulmasın"}],
  "sor": [{"dene": "Ne yapılacak", "bak": "Neye bakılacak"}],
  "envanter": [{
    "yer": "Eşya paneli", "kontrol": "Direction", "olcek": "tek parça",
    "degistirdigi": "Eşyanın yönü ve ulaşılabilen yerler", "sonuc": "kalsın", "bulgu": ""
  }],
  "bakilmadi": ["İncelenmeyen ya da doğrulanamayan şey ve nedeni"]
}
```

- `isaret` ve `kirp` yüzdedir: sol, üst, en, boy. `isaret` değeri `cekim-*.json` içindeki `mark`'tır.
- `kirp` küçük ayrıntıyı büyütür. Verilirse işaret kendiliğinden kırpılmış resme göre yerleşir.
- Birden çok fotoğraf yan yana çıkar; önce/sonra için ikisini de aynı `kirp` ile ver.
- Bulgular önem sırasına göre kendiliğinden dizilir.
- `envanter` dökümün **tamamıdır**, sorunsuz satırlar da yazılır. `bulgu` ilgili `id`.
- `fotolar`, `filmler`, `tablolar`, `grafikler` isteğe bağlıdır ama en az biri dolu olur.
- `kareler` film adıdır: `rulet_00.png` ... Sayfada kareler yan yana durur, tıklanınca oynar.
- `vurgu` dikkat çekilecek satırların sıra numarasıdır. Grafikte en çok üç seri olur, tek y ekseni.
- Görsel döküm puanları `envanter` satırıdır: `degistirdigi` yerine "Puan 2/5: ..." yazılır.
