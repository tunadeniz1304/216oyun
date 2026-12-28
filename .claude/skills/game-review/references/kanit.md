# Kanıt ve önem

## Önem

| Puan | Ad | Oyunda anlamı |
|---|---|---|
| 4 | Çok önemli | Oyuncu ilerleyemiyor, haksız kaybediyor ya da oyunun temel vaadi çalışmıyor |
| 3 | Önemli | Oyunun ana döngüsünde sık yaşanıyor, inandırıcılığı ya da kararı bozuyor |
| 2 | Orta | Fark ediliyor, sürtünme yaratıyor ama oyun yürüyor |
| 1 | Küçük | Göz tırmalıyor |

Puan yalnız oyuncuya etkisidir, düzeltmesinin zorluğu puanı değiştirmez. İş boyu ayrı yazılır: S, M, L.

## Kanıt şartı

- Her bulguda kod yeri (`dosya:satır`) **ve** gözle görülen bir kanıt bulunur: fotoğraf, film, tablo ya da grafik.
- Tablo ve grafikteki her sayının nereden geldiği (`kaynak`: formül, kod yeri ya da bot ölçümü) yazılır.
- Görsel zevk bulgusunda gerçek örneğin kaynağı ve eksik listesi bulunur.
- 3 ve 4 puan için oynarken ölçülmüş bir şey de gerekir: iki değerin sonucu, tıklama sayısı, para farkı, kontrast.
  Yoksa puan en çok 2 olur.
- "Olmayan" şeyin kanıtı: aradığın ama bulamadığın ekranın fotoğrafı ve kodda aranan kelimeler.
- Benzer oyun iddiası kaynaklıdır ya da `emin değil` diye işaretlenir.
- Tahmin tahmin diye yazılır.

## İkinci geçiş

3 ve 4 puanlı bulguları ilk puanı unutarak yalnız metin ve kanıttan yeniden puanla. Ayrıca bulgunun **tersini
savun**: "Bunun böyle olması neden doğru olabilir?" Cevap ikna ediciyse puanı düşür ya da bulguyu sil. Puanlar
farklıysa `guven` alanına `elle bak` yaz.

## Kararlarla çakışma

- Ekip rafa kaldırdıysa: bulgu yazılmaz.
- Ekip bilerek böyle seçtiyse: yazılabilir ama `karar_notu` alanına hangi karar olduğu yazılır.
- Zaten biliniyorsa (EKSIKLER, açık issue): `karar_notu` alanına "zaten listede" yazılır, yeni bulgu gibi sunulmaz.
  Bilinen sorunun yeni bir yanı varsa ayrı bulgu olur, farkı bu alanda yazılır.
- Tasarım dökümanı ile oyun farklıysa: hangisinin geçerli olduğunu yaz.

## İnsana kalan sorular

Eğlence, tatmin, zorluk hissi, espri ve yorgunluk oynanarak anlaşılır. Bunları `sor` listesine, üç kişinin on
dakikada deneyebileceği biçimde yaz: ne yapılacak, neye bakılacak. İpucu verme ("X'i kapatmayı dene" değil,
"salonu kendi zevkine göre kur"). Beş kişi sorun bulmaya yeter, yüzde vermek için yetmez.
