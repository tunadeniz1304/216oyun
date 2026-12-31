# Eleme ve puan

Eleme, üretim **bittikten sonra** ve bütün liste üstünde yapılır. Sıra önemlidir: önce abartı ve dünya sınaması, sonra ötekiler.
Bir fikir iyi puan alsa da 0. maddedeki sınamalardan geçmeden listeye giremez.

## 0. Abartı ve dünya sınaması
Her fikri oyuna ve gerçek dünyaya sor:
- **Bir işletme sahibi bunu neden yapsın?** Cevap iki cümlede verilemiyorsa elenir.
- **Bu, bu dünyada mümkün mü?** Liman şehrinde, oyunun döneminde bir kumarhane, otel ya da lokanta bunu yapabilir mi? Başka çağ,
  gezegen, büyü, masal yok.
- **Bir müşteri ya da çalışan fark eder mi?** Yalnız kamera görüyorsa ve oyuncunun hissine dokunmuyorsa zayıftır.

Şunlardan biri varsa fikir **elenir ya da küçültülür**:
- Salonu, sokağı ya da şehri bir gecede başka bir yere taşımak, başka bir şeye çevirmek; gerçek bir işletme uygulamasına
  dayanmıyorsa (fener kulesi, denizaltı, balon, buz sarayı...). Nehir gemisi gibi gerçek örnekler hariç.
- "Yılda birkaç gece" ya da "bir gece" diye başlayıp oyunun tekrar eden hayatına dokunmayan mucizevi gösteri.
- "Binlerce", "yüzlerce", "dev" ile etkilemeye çalışan ölçek; doğaüstü, masal, büyü.
- Sadece ilk görüşte şaşırtan; üçüncü görüşte sıradanlaşan şey.
- `cilgin` dışındaki pakette gerçek dışı ya da sadece pahalı bir gösteri.

**Küçültme:** Fikir abartılıysa hemen eleme; önce gerçekçi haline indir. "Salon bir gecede cam seraya taşınır" yerine o cam seranın
salona getirebileceği tek küçük şeyi yaz: bir ışık, bir koku, bir ses. Küçültülmüş hali iki cümlede anlatılamıyorsa ele.

**Bağ sınaması:** Fikir hangi var olan sisteme ya da ana dokunuyor? Büyük kazanç, kapanış, kapıdan giriş, kavga, baskın, rakip,
personel, kasa... En az birine bağlanmayan fikir ancak S emekle ve küçük bir dokunuşsa kalır; büyük ve bağsız fikir elenir.

**Emek dürüstlüğü:** Mekânı taşıyan, yeni bina ya da yeni 3D set isteyen fikir en az L, çoğu XL'dir. Yeni oda, kişi tipi ya da
kural seti L'dir. Var olan bir şeyin yalnız rengi, sesi, ışığı, sırası, hızı değişiyorsa S'dir; yeni animasyon, model ya da arayüz
M'dir. Emek puanı düşürmez ama yanlış yazılırsa fikir hak etmediği bölüme düşer; emek düzeltilir.

## 1. Oyunda var mı?
Her fikri `oyun.md` listesinde ve kodda ara. Üç sonuç:
- **Var:** elenir, nedenine nerede olduğu yazılır.
- **Yarısı var:** kalır, `bugun` alanına bugünkü hali yazılır, fikir yalnız yeni kısmı anlatır.
- **Yok:** kalır.

"Kararlarda rafta" eleme nedeni **değildir**.
"Süs", "cila" ve "benzer bir kart var" da **değildir**. Görsellik, his ve ses fikirlerinin işi zaten histir; hikâye fikri var olan
karttan doğuyorsa bu onun gücüdür. "Var" demek için aynı **anın** oyunda yaşanıyor olması gerekir. İlk turda (27 Aralık 2026) bu
yüzden görsellikten 2, histen 3 fikir kalmış, 39 fikir elle geri alınmıştı. Bir paketin dörtte birinden azı kaldıysa o paketi yeniden tart.

## 2. Tekrar mı?
`topla.py` benzer çiftleri ve abartı kalıplarını yazar, ama yalnız kelimeye bakar; aynı fikrin başka sözle yazılmışını sen bul. Aynı
fikir iki paketten geldiyse en güçlü anlatımı tut, ötekinin ilhamını ekle. Birbirini görmeyen paketlerin aynı yere varması iyi işarettir,
`neden` alanına yaz.

**Kalıp tekrarı:** Aynı cümlenin farklı kılıfları da tekrardır. "Yılda birkaç gece...", "bir gece salon ... taşınır", "her şey ...
döner" gibi kalıplardan en fazla bir tanesi kalır; en iyi anlatım tutulur, ötekiler `elenenler`e yazılır. Nehir gemisi gibi gerçek
bir işletme uygulamasına dayanan özel gece zaten var; aynı kalıbın masal versiyonları elenir.

## 3. Birleştir
Kalanlardan birbirini güçlendirenleri `guclendirir` ile bağla. Ardından en az **beş yeni fikir** dene: iki uzak paketten birer fikri
tek fikre dönüştür. İşleyeni listeye ekle. En iyi fikirler çoğu zaman burada çıkar.

## 4. Puanla
Üçü de 1-5. **Tahmindir**, sayfada da öyle yazar.

| | 1 | 3 | 5 |
|---|---|---|---|
| **Eğlence** | Oyuncu fark etmez | O geceyi daha iyi yapar | O an için oyunu yeniden açar |
| **Özgünlük** | Türün her oyununda var | Bilinen fikrin yeni hali | Bu oyundan başka yerde görülmemiş |
| **Uyum** | Başka oyuna ait, bu dünyada olmaz | Yanına eklenir | Bu dünyaya ait, var olan sistemleri güçlendirir, sanki hep vardı |

- **Uyumu 1 ya da 2 olan elenir.** Başka oyuna ait, bu dünyanın dönemine ya da işletme mantığına uymayan fikir puanla kurtarılmaz.
- Toplam: `2 × eğlence + özgünlük + uyum`, en çok 20. Betik hesaplar.
- **Emek puanı düşürmez**, ayrı yazılır. Ucuz diye zayıf fikir öne geçmesin.
- Her puanı bütün aralığa yay. Fikirlerin yarısından çoğu 4 ve üstüyse puanlama baştan yapılır.
- **Yük sınaması:** Fikir her gece tekrarlanan sıkıcı angarya/mikro yönetim mi istiyor? Öyleyse eğlencesi en çok 3 olur.
  Ancak oyuncunun heyecanla girdiği **nadir, isteğe bağlı ve yüksek atmosferli mini oyunlar**, mekânda doğrudan yaşanan sert mafya/kriz anları ve mevcut 3 mekânın çevresini farklılaştıran ekler bundan muaftır. Politik/bürokratik entrika ve ayrı şube/harita açan fikirler `yaratici1` geri bildirimine göre düşük önceliklidir.
- **Abartı sınaması:** Fikir yalnız ilk görüşte şaşırtıyor, üçüncü gecede sıradansa eğlencesi en çok 2 olur ve elenir. "Binlerce, dev,
  her şey" ölçeği eğlenceyi 4 yapmaz.
- **Doz sınaması:** Işık, ses ve his fikri düşük dozda ve kısa süreli olmalı; geçişler sert kesilmez, yavaş söner (fade). Aynı efekt her
  yerde tekrarlanmaz; abartılı efekt fikri zayıflatır, etki küçültülür, olmuyorsa elenir.
- **Yalınlık sınaması:** Fikir iki cümlede anlatılamıyor ya da üçten çok yeni kural istiyorsa sadeleştir, olmuyorsa ele.
- Eğlencesi 1 ya da 2 olan elenir. Özgünlüğü düşük olan elenmez: tanıdık ama eğlenceli fikir de gereklidir.

Sayfadaki bölüm kendiliğinden belirlenir: `cilgin` ise **Çılgın**; değilse emek `S`/`M` **Yakında yapılır**, `L`/`XL` **Büyük iş**.
Çılgınlar yalnız kendi aralarında yarışır.

## 5. Tersini savun (pre-mortem)
Toplamı 15 ve üstü her fikir için puanı unut ve şunu yaz: "Bu fikir oyuna girdi ve oyuncular 'bu ne saçma, bu oyun bu değil' dedi.
Neden?" En olası sebebi `risk` alanına yaz. Sebep "oyunun tonuna, gerçeğine ve işletme mantığına uymuyor" ise fikri ele ya da küçült.

Sonra üç soruya cevap ver:
1. Oyuncu bunu üçüncü görüşünde de ister mi, yoksa bir kez mi eğlenir?
2. Oyunu kendiliğinden güzelleştiriyor mu, yoksa oyuncunun sırtına yeni bir iş mi koyuyor?
3. Oyunda zaten iyi olan bir anı bozuyor mu?

Cevap ikna ediciyse puan düşer. Fikri değiştirerek kurtarabiliyorsan değiştir. En güçlü itirazı `risk` alanına yaz.

## 6. Dengeye bak
Bitirmeden önce kalan listeye uzaktan bak:
- Sayı hedefi yoktur; abartı sınamasından geçen her fikir kalır. İlk turda 141 fikir kalmıştı, 24'ü beğenilmişti; bol seçenek iyidir.
- Kalanlarda **S/M/L/XL kotası yoktur**; büyük ve heyecanlı fikirler (L/XL) sırf büyük diye elenmez. Yeter ki 1980'ler liman/kumarhane/mafya dünyasına otursun ve oyuncuya unutulmaz bir an yaşatsın.
- Her büyük iş (L/XL) gerçek bir işletme uygulamasına dayanır; kaynakta o işletmenin neden ve nasıl yaptığı yazılıdır. "Gerçekte
  bir buz oteli var" yetmez; "bir kumarhane bunu neden yapar?" sorusuna cevap olmalı. Değilse `cilgin`e taşınır ya da elenir.
- Aynı kalıptan ("yılda birkaç gece", "bir gece ... taşınır" gibi) en fazla 1 fikir kalır.
- Her paketten fikir kaldı mı? Kalmadıysa nedeni `bakilmadi` alanına yazılır.
- En yüksek on fikir en az beş farklı paketten mi? Değilse puanları yeniden tart.
- Çılgınların hepsi elendi mi? O zaman eleme fazla güvenli olmuştur, en iyi üçünü geri al.

Kalan fikir sayısı için hedef yoktur. 240 ham fikirden 60-120 kalması olağandır; sayı tutsun diye zayıf fikir geri alınmaz.
Abartı sınamasından geçen her fikir kalır; sayı azsa ham fikirler zayıftır, o paket için bir tur daha üretilir.
