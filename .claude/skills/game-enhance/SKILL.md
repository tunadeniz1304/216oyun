---
name: game-enhance
description: >
  Oyunu nasıl daha iyi, daha eğlenceli ve daha akılda kalıcı yapabileceğimizi 12 paket ve 60 bakıştan araştırıp gerçekçi,
  oyunun dünyasına ait fikirler üretir: yeni mekanik, özellik, içerik, görsellik, his, ses, hikâye, uzun vade, çılgın fikirler.
  Oyunu oynar, benzer oyunları ve gerçek hayatı araştırır, abartıyı eler, puanlar ve seçilebilen bir HTML sayfasında gösterir.
  Tetikleyici: "game-enhance", "/game-enhance", "oyunu geliştir", "oyuna ne ekleyelim", "yeni özellik öner", "yeni mekanik bul",
  "oyun için fikir üret", "oyunu nasıl daha eğlenceli yaparız". Hata ve kusur aramak için kullanılmaz, onun yeri game-review.
---

# game-enhance

`game-review` "burada ne bozuk?" diye sorar. Bu skill "burada ne olabilirdi?" diye sorar.

| | game-review | game-enhance |
|---|---|---|
| Aranan | Kusur | Olmayan ama olsa güzel olacak şey |
| Sayı | Az ve sağlam | Önce çok, eleme sonra; sayı hedefi yok, abartı giremez |
| Kanıt | Kod yeri ve fotoğraf | Bugünkü hal, gerçek bir dayanak, oyuncunun yaşayacağı an |
| Ölçü | — | Gerçekçi, küçük, bu dünyaya ait. Masal ve abartı değil |
| Eğlence | Karışmaz, insana sorar | Asıl konu. Verilen puan tahmindir, öyle yazılır |

**Bir düzeltme fikir değildir.** "Yazı okunmuyor", "fiyat dengesiz" gibi şeyler `kusurlar` listesine tek satır yazılır ve
game-review'a bırakılır.

## Hayal kurduran, masal değil

İyi fikir oyuncuya "keşke benim mekânımda böyle bir şey olsa" dedirtir. "Bu oyun ne ara masala döndü?" dedirtmez.

- **Nehir gemisi iyi örnektir:** liman şehrinde gerçekten olabilecek bir işletme fikri; gelmesi, kalkması, manzarası var;
  oyuncuya yeni bir iş yüklemez; haftada bir tekrar eder.
- **Fener kulesine taşınan salon, denizaltı kumarhanesi, buz sarayı, yıldız yağmuru, dev bahçe kötü örnektir:** bir gecede
  dünyayı değiştiren, işletme kararına bağlanmayan, pahalı ve üçüncü gecede sıradanlaşan gösteriler. Bunlar `cilgin` paketinin
  dışında önerilmez.

Her fikre üç soru sorulur:
1. Bir işletme sahibi bunu neden yapsın? Cevap iki cümlede verilebiliyor mu?
2. Bir müşteri ya da çalışan bunu fark eder mi; yoksa yalnız kamera mı görür?
3. Otuzuncu gecede de güzel mi, yoksa yalnız ilk görüşte mi şaşırtıyor?

**Abartı sınaması.** Şunlardan biri doğruysa fikir elenir ya da gerçekçi haline küçültülür:
- Salonu, sokağı ya da şehri bir gecede başka bir yere taşımak, başka bir şeye çevirmek (gerçek bir işletme uygulamasına
  dayanmıyorsa; nehir gemisi gibi gerçek örnekler hariç).
- "Yılda birkaç gece", "bir gece", "her şey" diye başlayıp oyunun tekrar eden hayatına dokunmamak.
- "Binlerce", "yüzlerce", "dev" gibi büyüklükle etkilemeye çalışmak.
- Doğaüstü, masal, büyü, mucize ya da bu dünyada karşılığı olmayan bir gösteri.
- Sadece ilk görüşte şaşırtmak; üçüncü görüşte sıradanlaşmak.

**Emek abartılmaz.** Mekânı taşıyan, yeni bina ya da yeni 3D set isteyen fikir en az L, çoğu XL'dir. Yeni bir oda, kişi tipi ya da
kural seti L'dir. Var olan bir şeyin yalnız rengini, sesini, ışığını, sırasını değiştiren fikir S'dir; yeni animasyon, model ya da
arayüz M'dir. Emek puanı düşürmez ama yanlış yazılırsa fikir "Yakında yapılır" diye öne çıkar; o yüzden emek dürüst yazılır
(`references/fikirler.md`).

## Kullanım

80 bakış, 16 paket: `references/bakislar.md`. Önce o dosya okunur.

| Komut | Paketler |
|---|---|
| `/game-enhance <paket>` | Tek paket: `yeralti`, `minigame`, `yeni-mekan`, `yasayan-olay`, `mekanik`, `strateji`, `kumar`, `insanlar`, `mekan`, `gorsellik`, `his`, `ses`, `hikaye`, `uzun-vade`, `disaridan`, `cilgin` |
| `/game-enhance yaratici` | Sadece büyük/yaratıcı 4 paket: `yeralti`, `minigame`, `yeni-mekan`, `yasayan-olay` |
| `/game-enhance <konu>` | O konuya değen bütün bakışlar, her paketten: `mafya`, `minigame`, `polis`, `bar` |
| `/game-enhance full` | Hepsi, tek sayfada |

Kapsam verilmediyse hangisini istediğini sor.

## Kararlar fikirleri sınırlamaz

`docs/KARARLAR.md` bu skill'de süzgeç **değildir**. "Rafta", "bilerek yok" ya da "sonra" denmiş diye fikir elenmez, puanı
düşmez, üstüne uyarı yazılmaz. `EKSIKLER.md` ve eski yol haritaları da öyle. Bu dosyalar okunursa yalnız oyunu tanımak için okunur.
Oyunda bugün ne olduğu dökümandan değil **koddan ve oynayarak** öğrenilir.

Fikirleri yalnız şunlar sınırlar: kullanıcının o an söyledikleri ve `references/ornekler.md` içindeki kendi cevapları. Bir de
oyunun dünyası: geçtiği dönem, liman şehri ve bir işletmenin gerçekten yapabilecekleri. Bu dünya sınırı bir karar değil, zanaat
süzgecidir (yukarıdaki abartı sınaması).

## Adımlar

### 1. Oyunu tanı ve ortak özeti yaz
Oyunu `game-review` oynatıcısıyla oyna (`.claude/skills/game-review/references/oynatma.md`). Başta, ortada ve sonda en az birer
gece geçir. Oynatıcı fotoğrafı `Builds/inceleme/<output>/` içine koyar: `output` adını `gelistirme-<ad>-<paket>` yap, kullanılacak
fotoğrafları `Builds/gelistirme/<ad>/<paket>/` içine kopyala. Sonra `Builds/gelistirme/<ad>/oyun.md` dosyasına yaz:

- **Oyuncu:** kim, ne hissetmeli, bir gecede ne yapıyor. Üç cümle.
- **Var olanlar:** bütün sistemler, masalar, odalar, kişiler, olaylar, gece hamleleri, ekranlar. Her biri tek satır ve kod yeri.
  Koddan çıkar; atlanan satır, sonradan "yeni fikir" diye geri gelir.
- **Sönük anlar:** oyuncunun beklediği, aynı şeyi yaptığı ya da büyük bir şey olup da hissetmediği yerler. Fotoğrafıyla.
- **Güçlü anlar:** oyunun şimdiden iyi yaptığı şeyler. En iyi fikirler çoğu zaman bunları büyütür.

Bu dosyaya **fikir yazma**. Bütün paketler bunu okur; içindeki tek bir öneri hepsini aynı yöne çeker.

### 2. Paketleri birbirinden ayrı çalıştır
Her paket `Builds/gelistirme/<ad>/<paket>/` içinde çalışır. Okudukları: `oyun.md`, `bakislar.md` içindeki **kendi** paketi,
`arastirma.md`, `fikirler.md`, `ornekler.md`. Başka paketin çıktısını okumaz. Çeşitlilik buradan gelir.

Her paket sırayla:
1. **Bak.** Kendi alanının bugünkü halini oyunda görür, fotoğrafını çeker.
2. **Araştır.** `references/arastirma.md`. Fikirden önce gelir, sonradan kaynak aranmaz. Kaynak fanteziyi değil gerçek işletme
   pratiğini anlatır.
3. **Üret.** Bakış başına en az **4 ham fikir**. İlk akla gelen iki sıradan fikri yaz ve kenara koy; sonra bakıştaki soruya
   **"Oyuncunun arkadaşına anlatacağı 10 saniyelik an ne?"** diye yeniden gir. Bu aşamada eleme, puanlama ve "yapılamaz" demek yok.
   - Küçük fikir kotası yoktur. 1980'ler kumarhane/mafya/liman dünyasında gerçekten olabilecek **büyük, cesur, heyecanlı fikirler**
     (mafya çatışması, eğlenceli mini oyunlar, yeni mekânlar, gemiden misafir inmesi gibi canlı olaylar) önceliklidir.
   - `cilgin` dışında masal, büyü, doğaüstü gösteri yoktur.
4. **Yaz.** `ham.json`, biçimi `references/fikirler.md`.

Kimin çalıştıracağı (tek oturum, alt ajanlar, başka model) skill'in konusu değildir, kullanıcı söyler. Tek oturumda
yapılıyorsa paketler sırayla gezilir ve biten paketin dosyası yeniden açılmaz.
Unity tektir: bütün oynatmalar `oyna.py` ile sıraya girer.

### 3. Topla
```
python -X utf8 .claude/skills/game-enhance/scripts/topla.py Builds/gelistirme/<ad>
```
Eksik bakışları, birbirine benzeyen fikirleri, **abartı kalıplarını** ("yılda birkaç gece", "bir gece ... taşınır" gibi), emek
dağılımını ve eğlence türlerinin dağılımını yazar. **Eksik bakış varsa önce o tamamlanır.** Abartı uyarısı alan fikir elenir ya
da küçültülür; aynı kalıptan gelenlerden en fazla biri kalır. Hiç fikir düşmeyen eğlence türü varsa o tür için bir tur daha
üretilir.

### 4. Ele, birleştir, puanla
`references/eleme.md`. Sıra: **abartı ve dünya sınaması**, oyunda var mı, tekrar mı, birleşir mi, puan, tersini savun (pre-mortem).
Elenen her fikir nedeniyle `elenenler` listesine yazılır; kullanıcı oradan geri çağırabilir.

### 5. Kartları yaz ve sayfayı üret
Kalan her fikri `references/fikirler.md` içindeki tam karta çevir, `Builds/gelistirme/<ad>/fikirler.json` yaz. Sayı hedefi yok;
abartı sınamasından ve denetlemeden geçen kalır. Önce denetle, sonra sayfayı üret:
```
python -X utf8 .claude/skills/game-enhance/scripts/denetle.py Builds/gelistirme/<ad>/fikirler.json
python -X utf8 .claude/skills/game-enhance/scripts/sayfa.py Builds/gelistirme/<ad>/fikirler.json
```
Aynı klasöre tek dosyalık `index.html` çıkar. HTML elle düzeltilmez, veri düzeltilip yeniden üretilir. Sayfayı tarayıcıda
1280 ve 390 pikselde aç, gözle bak.

### 6. Söyle
Sayfayı gönder. Mesaja en güçlü üç fikri, en çılgın bir fikri ve birbirini en çok güçlendiren ikiliyi birer cümleyle yaz.
Araştırılamayan ya da emin olunmayan şeyi ayrıca söyle.

## Cevaplar gelince
Kullanıcı sayfadaki cevapları yapıştırır: `İSTİYORUM`, `BELKİ`, `HAYIR`.

1. Hepsini nedeniyle `references/ornekler.md` dosyasına işle. Altına bir cümleyle bu turdan çıkan zevki yaz. En son cevap esastır:
   önceki turda `İSTİYORUM` denen bir fikir bu turda `HAYIR` olabilir ya da tersi.
2. Notlar cevabı değiştirebilir: `İSTİYORUM` deyip notunda mekaniği düzelten fikri (ör. "çiple oynanıyor, masada para yok") olduğu
   gibi işe dönüştürme; notu uygula ya da yeniden tasarla. `HAYIR` deyip notunda yeni bir yön veren şeyi (ör. "rakip krupiyesini
   ayırtma iyi olabilir") ayrı bir türev istek olarak işle. "Sadece X olsun" denmişse fikrin öteki parçalarını at.
3. `İSTİYORUM` denenler için iş planı **öner**, issue açmadan önce sor.
4. Seçilen fikir `docs/KARARLAR.md` ile çelişiyorsa o satırın güncellenmesini de aynı plana koy. Yoksa `AGENTS.md`
   "rafta olanı ekleme" dediği için işi alan ajan durur.

## Neyi arıyoruz
Önce **oyuncunun arkadaşına anlatacağı, heyecanlı ve yaratıcı büyük fikirler**:
- **Yaşayan büyük olaylar:** nehir gemisinden misafir inmesi gibi dış dünyayı mekâna taşıyan canlı anlar.
- **Yeraltı ve mafya mekanikleri:** huyuna gitmezsen mekânı kurşunlama, düşman aileler, koruma savaşı, kirli işler gibi gerçek ve sert sonuçlar.
- **Eğlenceli mini oyunlar:** oyuncunun isteyerek girdiği, kısa, gerilimli ve işletmeyi etkileyen mini oyunlar (angarya değil).
- **Yeni mekânlar:** oyuna eklenecek yeni şubeler, gizli katlar, yan işletmeler.

Yasak olan **büyük iş değil, saçma masaldır** (buz sarayı, denizaltı, büyü). Gerçekçi 1980'ler liman/kumarhane/mafya dünyasına oturan büyük fikirler serbesttir ve önceliklidir. Boş/küçük cilalama fikirleriyle listeyi doldurma. (Tuna, 31 Aralık 2026)

## Sınırlar
- Oyunun kodunu değiştirmez. Yapmak ayrı bir iştir.
- "Yapay zekâ ekleyelim", "çok oyunculu olsun", "daha çok içerik" gibi her oyuna söylenebilecek fikir yazılmaz. Sınama:
  oyunun adını sil, fikir başka oyuna da aynen uyuyorsa zayıftır.
- Masal, fantezi, büyülü gerçeklik, doğaüstü gösteri, bir gecede mekân ya da şehir değiştirme yazılmaz (`cilgin` paketi hariç;
  orada bile en küçük denemesi bir günde yapılabilir).
- "Yılda birkaç gece..." diye başlayan dönüşüm geceleri önerilmez; tekrar eden hayata dokunmayan gösteri fikir değildir.
- Uydurma kaynak, uydurma oyuncu yorumu ve ölçülmemiş sayı yazılmaz. Bulunamadıysa "kaynak yok, kendi fikrim" yazılır.
- Kullanıcının sohbette söylediği fikir "buldum" diye sunulmaz. Geliştirilirse `ilham` alanına "senin fikrin" yazılır.
- Başka oyunun adı, karakteri, görseli ya da metni alınmaz; mekanik düşünce olarak uyarlanır.
