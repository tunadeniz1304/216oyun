# Rapor sayfasının kontrolü

Sayfa web olduğu için FezaPlugin'in bütün sayısal HCI ölçütlerinden (E1-E29) geçer. Eklenti kuruluysa:

```bash
S=$(ls -d ~/.claude/plugins/cache/feza/feza-hci/*/skills/heuristic-eval/scripts/verify-ui.mjs | sort -V | tail -1)
node "$S" Builds/inceleme/<ad>/index.html --out Builds/inceleme/<ad>/kontrol
```

`FAIL` çıkan ölçüt şablonda (`scripts/rapor.py`) düzeltilir, sayfada değil. Koyu tema bilerek yoktur, sayfa hep beyazdır.

Gözle bakılacaklar (1280 ve 390 px):
- Her fotoğraf açılıyor, işaret doğru yerde, büyütünce sorun okunuyor.
- Başlık tek başına okununca sorun anlaşılıyor.
- Süzgeçler doğru sayıda bulgu gösteriyor, boş sonuçta ne yapılacağı yazıyor.
- Cevaplar sayfa yenilenince duruyor, kopyalanıyor.

Bilinen yanılma: bulgu başlığında iki nokta (`:`) varsa doğrulayıcı o başlığı göremez ve E28'e "seviye atlaması" yazar.
Başlıklarda iki nokta kullanma.

Bilinen yanılma: E7, soldaki uzun dizinden sağdaki ilk bulguya geçişi "yukarı sıçrama" sayar. İki sütunlu sayfada sıra
doğrudur (önce dizin, sonra bulgular). E7'de yalnız `a` → `button.buyut` yazıyorsa düzeltme gerekmez.
