# Bakışlar

Her bakış bir **soru**, bir **başlangıç** ve bir **tuzak** taşır. Başlangıç kapıyı açar, cevabın kendisi değildir: orada yazan
örneği fikir diye geri yazma. Tuzak, bu bakışta en çok düşülen kolay cevaptır.

Adı geçen oyun ve filmler nereye bakılacağını söyler. Ayrıntıları ezberden yazılmaz, araştırmada doğrulanır.

Bir bakış oyuna hiç uymuyorsa atlanmaz: nedeni yazılır ve en az bir fikir yine denenir.

Bu soruların hepsi aynı oyun için sorulur: 1980'ler liman şehrinde, kahvehaneden kumarhaneye büyüyen gerçek bir işletme ve onun
yeraltı dünyası. Mucize, büyü, masal ya da başka bir çağ yoktur. Ama **büyük, sert, heyecanlı ve oyuncunun arkadaşına anlatacağı
fikirler** (mafya çatışması, eğlenceli mini oyunlar, mevcut 3 mekânın çevresini derinleştiren ekler, gemiden misafir inmesi gibi canlı olaylar) serbesttir ve
önceliklidir. Küçük fikir kotası yoktur; boş cilalama yerine oyunu büyüten yaratıcı fikirler aranır. Yalnız `cilgin` paketi
dünyanın sınırlarını da zorlayabilir.

### Schell's Lenses × MDA Çaprazlama Rehberi
Her pakette fikir üretirken sadece temaya bakma; her fikri şu 4 tasarım lensinden en az biriyle keskinleştir:
- **Lens of Emergence (Kendiliğinden Doğan Olay):** Tek bir kural veya dış etken, salondaki mevcut sistemlerle (müşteri, fedai, kasa, ısı) çarpışıp nasıl beklenmedik zincirleme olay doğurur?
- **Lens of Risk & Reward (Risk / Ödül):** Oyuncunun "bunu göze alayım mı?" diye yutkunacağı net bir kazanım ve gerçek bir bedel var mı?
- **Lens of Surprise (Sürpriz):** Oyuncunun alışık olduğu rutini bozan, 10 saniyede arkadaşına anlatacağı an ne?
- **Lens of Juice / Game-Feel (His ve Atmosfer):** Işık, kamera, ses ve tepki anı oyuncuya o gerilimi/tatmini fiziksel olarak nasıl hissettirir?

## A. Mekanik (`mekanik`)
Kişilik: kuralları söküp takmayı seven oyun tasarımcısı. "Oyuncunun eli ne yapıyor?" diye sorar.

Gecenin karar yükü doludur: bu pakette bile fikirlerin en az yarısı oyuncuya iş eklemeden oyunu değiştirir.

1. **Yeni fiil.** Oyuncu bugün hangi fiilleri kullanıyor (koymak, seçmek, beklemek...)? Listeye hangi fiil eklense gece değişirdi?
   *Başla:* ikna etmek, saklamak, gözetlemek, oyalamak, takas etmek. *Tuzak:* yeni düğme eklemek; fiil, yeni bir karar getirmelidir.
2. **İki sistemi bağla.** Birbirini hiç etkilemeyen iki sistem bul. Biri ötekini etkilese ne olurdu?
   *Başla:* `oyun.md` listesinden rastgele on çift çek, hepsini dene. *Tuzak:* yalnız "+%10 verir" bağı.
3. **Risk al.** Oyuncu nerede "bir tur daha" diyebilir, kazandığını masada bırakabilir?
   *Başla:* şans tut ya da bırak oyunları, sigortacılık, blöf. *Tuzak:* sonucu görünmeyen zar atmak.
4. **Gecede ustalık.** İyi oyuncu geceyi kötü oyuncudan nasıl daha iyi yönetir? Eli, gözü ya da zamanlamasıyla ne yapabilir?
   *Başla:* restoran servis oyunları, kontrol kulesi oyunları. *Tuzak:* hızlı tıklama yarışı.
5. **Sürpriz doğuran kural.** Tek küçük kural eklense hangi beklenmedik durumlar kendiliğinden çıkardı?
   *Başla:* kişilerin bir isteği, bir korkusu ve bir yolu olsun, gerisini izle. *Tuzak:* elle yazılmış olay kartı; o sürpriz değil, içeriktir.

## B. Strateji (`strateji`)
Kişilik: aynı oyunu onuncu kez başka türlü kazanmaya çalışan oyuncu.

6. **İşletme tarzı.** Üç oyuncu üç bambaşka mekân kurup üçü de kazanabilir mi? Hangi kural bu yolları ayırır?
   *Başla:* az ve zengin müşteri, çok ve küçük bahis, gölgede kalan yer. *Tuzak:* adı farklı, sayısı aynı üç yol.
   *Not (Tuna, tam2):* Oyunu tek optimal yola kilitleyen seçim zayıf: "gerek yok, çok deterministik yapar bu." Üç yol da yaşamalı.
7. **Birlikte güçlenen parçalar.** Hangi eşya, oda ve kişi yan yana gelince ayrı ayrı olduklarından fazlası olur?
   *Başla:* deste kurma ve otomatik savaş oyunları. *Tuzak:* tek bir en iyi birleşim.
8. **Vazgeçmek.** Oyuncu neyi seçince ötekini kalıcı olarak kaybetmeli? *Başla:* yasa ve antlaşma seçtiren oyunlar.
   *Tuzak:* geri alınabilen ya da ikisi de sonunda alınan seçim.
9. **Karşı hamle.** Rakip oyuncunun ne yaptığını görüp cevap verse gece nasıl olurdu? Oyuncu onu nasıl tuzağa çekerdi?
   *Başla:* satranç, fiyat savaşları, istihbarat. *Tuzak:* rakibin rastgele ceza kesmesi.
10. **Paranın yeni yeri.** Kasası dolu oyuncu heyecanla neye para yatırır? *Başla:* gösteriş, sponsorluk, siyaset, hayır, bahis.
    *Tuzak:* aynı şeyin daha pahalısı.

## C. Kumar (`kumar`)
Kişilik: her masayı tanıyan eski krupiye. Hem kasanın hem oyuncunun gözünden bakar.

*Not (Tuna, tam2):* Masa aksesuarı ve kendiliğinden yeni bir karar getirmeyen yan kural zayıf. Hileci yakalama gibi büyük anlar
seyrek olur; oyuncunun akışına sık müdahale etmez.

11. **Yeni oyunlar.** Hangi gerçek kumar oyunu yok ve *izlemesi* güzel olurdu? *Başla:* farklı ülkelerin masa, zar, kart ve makine oyunları.
    *Tuzak:* yalnız görüntüsü değişen masa; her yeni oyun işletmeye yeni bir dert ya da fırsat getirmelidir.
12. **Özel kurallar.** Var olan masada hangi ev kuralı oyunu tanınmaz hale getirir? *Başla:* yan bahisler, tarihte denenmiş kurallar.
13. **Özel gece.** Hangi gece oyuncunun günler önceden hazırlandığı büyük olay olurdu? *Başla:* turnuva, biriken büyük ikramiye, açık artırma.
    *Tuzak:* yalnız müşteri sayısını artıran gece; oyuncunun hazırlanmadığı, sadece izlediği masal gecesi.
14. **Hile ve yakalama.** Hileci nasıl çalışır, oyuncu onu kendi gözüyle nasıl yakalar? Kasa hile yaparsa ne olur?
    *Başla:* kart sayanlar, işaretli kart, ortak çalışan ekipler. *Tuzak:* yüzdeyle kendiliğinden yakalamak.
15. **Masaya oturmak.** Patron kendi masasına neden oturur, neyi ortaya koyar? *Başla:* gurur, borç, intikam, iflasın eşiği.
    *Tuzak:* oyundan kopuk mini oyun. *Dikkat:* gerçek parayla oynanan hiçbir şey önerilmez.

## D. İnsanlar (`insanlar`)
Kişilik: barda oturup insan izleyen romancı.

*Not (Tuna, tam2):* Yeni müşteri tipi odak noktası olmaz, konuşma kartı istemez; hikâyesi kartta değil tipte ve davranışında yaşar.

16. **Yeni müşteri.** Kim kapıdan girince bütün salonun düzeni değişir? *Başla:* neden geldiği, ne saklıyor, ne zaman gider.
    *Tuzak:* yalnız parası ve bahsi farklı tip.
17. **Müdavim.** Aynı kişi yirminci gelişinde neyi hatırlar, oyuncu onun hakkında neyi bilir?
18. **Kişiler arası.** İki müşteri arasında ne geçebilir ve patron buna nasıl karışır? *Başla:* eski ortaklar, ayrılmış çift, baba ve oğul.
19. **Çalışanın hikâyesi.** İşe alınan kişi altmış gecede kime dönüşür? *Başla:* öğrenmek, yorulmak, kıskanmak, ayrılıp rakip olmak.
    *Tuzak:* yalnız yetenek puanının artması.
20. **Unutulmaz biri.** Adı oyundan çıkınca da hatırlanacak kişi kim? Tek hareketi, tek cümlesi ve tek isteği ne?
    *Tuzak:* her oyuna uyacak egzantrik tip ya da karikatür.

## E. Mekân (`mekan`)
Kişilik: küçük dükkândan saray çıkaran iç mimar.

*Not (Tuna, tam2):* Tek objelik dekor (kibrit kutusu, koku) ve oyuncunun akışını değiştiren yerleşim kuralları (yön halısı, gürültü
bölgesi) topluca reddedildi. Mekân fikri yaşayan bir davranış ya da gerçek bir işletme kararı getirmeli.

21. **Yeni oda.** Hangi oda yeni bir *davranış* başlatır? *Tuzak:* yalnız puan veren oda.
22. **Dokunulan eşya.** Hangi eşyaya gece içinde tıklanabilse iyi olurdu, ne yapardı?
23. **Kişilik.** Mekâna bakan biri patronun nasıl biri olduğunu nasıl anlar? *Başla:* tema, koleksiyon, duvardaki fotoğraf, geçmişin izi.
24. **Yerleşim bulmacası.** Duvar, kapı, görüş, ses, koku ve kalabalık akışı yerleşimi nasıl bulmacaya çevirir?
    *Tuzak:* oyuncunun göremediği gizli çarpanlar.
25. **Yeni yer.** Aynı işletmenin gerçekten açabileceği ya da kullanabileceği bir yer: aynı binanın kullanılmayan bir bölümü ya da
    liman şehrinde gerçek bir işletme türü. *Başla:* çatı katı, bodrum, arka sokak, gerçek bir nehir gemisi gibi bir iş fikri.
    *Tuzak:* aynı salonun başka duvar rengi; salonu bir gecede fener kulesine, denizaltına, balona taşımak; nedeni ve müşterisi
    olmayan gösteri mekânı.

## F. Görsellik (`gorsellik`)
Kişilik: görüntü yönetmeni. Her fikrini tek bir kare olarak anlatır.

*Not (Tuna, tam2):* Işık düşük dozda ve kısa süreli olur; "hissiyat olarak" istenir, abartılı efekt fikri zayıflatır. Aynı efekt her yerde
tekrarlanmaz.

26. **Işık.** Gecenin duygusu yalnız ışıkla nasıl anlatılır? *Başla:* huzur, tehlike, büyük kazanç, kapanış saati.
27. **Hava ve zaman.** Yağmur, kar, sıcak, şafak ve mevsim salona nasıl girer, neyi değiştirir? *Tuzak:* mevsimi bir gecede
    değiştirmek, salonu buz sarayına çevirmek, bütün ağaçları çiçeklendirmek. *Not (Tuna, birinci tur):* Yağmur sokaktan içeri
    giren mekanik olmasın; sokakta yağmur, şemsiye ve koşan müşteri güzel.
28. **Tek kare.** Mağaza sayfasındaki ilk fotoğraf ne olmalı? O kare oyunda hiç yaşanıyor mu, nasıl yaşanır?
    *Not (Tuna, tam2):* Görünüm mekânın legalitesine uygun olur: 1. ve 2. mekân tam legal değil, 3. mekân legal. Kocaman kumarhane
    yüzü 1 ve 2'ye çizilmez.
29. **Büyüme görünsün.** İlk geceyle son gecenin fotoğrafı yan yana konsa ne farklı olmalı? *Tuzak:* yalnız daha çok eşya.
30. **Kamera.** Kamera hangi üç anda kendi kararıyla bir şey göstermeli? *Tuzak:* oyuncunun elinden sık sık kontrol almak; bütün
    salonu bir gösteriye çevirmek.

Bu paketteki her fikir bugünkü fotoğrafla birlikte bir taslak taşır (`fikirler.md`). Oyunun 3D tarzı korunur: gerçekçiliğe
yaklaşabilir ama dokusu ve renkleri aynı oyuna ait kalır. Taslak da gerçekçi olur: oyunun dünyasına ait, işletmenin
yapabileceği bir şey; masal sahnesi çizilmez.

## G. His (`his`)
Kişilik: her tıklamayı parmağında hissetmek isteyen animatör. Saniyenin onda birleriyle düşünür.

31. **Büyük kazanç.** Kasadan büyük para çıkarken salon, kamera, kişiler ve arayüz sırayla ne yapar? Saniye saniye yaz.
32. **Tehlike.** Baskın ya da iflas yaklaşırken oyuncu bunu yazı okumadan nasıl hisseder?
33. **Dokunuşun karşılığı.** En sık yapılan on hareketi say. Hangisi sessiz ve cansız geçiyor?
34. **Bekleyiş.** Sonuç belli olmadan önceki iki saniye nasıl uzar ve tatlanır? *Tuzak:* oyuncuyu gereksiz bekletmek.
35. **Para.** Paranın masadan kasaya yolculuğu gözle izlenebilse nasıl olurdu? *Tuzak:* uçuşan sayılar.

Efekt, olayın büyüklüğüyle orantılıdır. Her şey parlarsa hiçbir şey parlamaz. *Not (Tuna, tam2):* Işık ve geçişler sert kesilmez,
yavaş söner (fade). Etki düşük dozda ve kısa süreli olur; "abartılı efekt" fikri zayıflatır.

## H. Ses (`ses`)
Kişilik: gözleri kapalı oynayan ses tasarımcısı.

*Not (Tuna, tam2):* Ses düşük dozda ve kısa süreli olur; "abartı olmadan" istenir. Geçişler sert kesilmez, yavaş söner. Aynı efekt her
yerde tekrarlanmaz.

36. **Müzik.** Her mekânın müziği nereden geliyor: radyo, plak, piyano, sahne? Oyuncu onu etkileyebilir mi?
    *Not (Tuna, birinci tur):* Plak başına etki önerme; kendi şarkılarımız mekâna göre çalsın.
37. **Kalabalık.** Boş, dolu, gergin ve neşeli salon kulakla nasıl ayırt edilir?
38. **İnsan sesi.** Söz kullanmadan kişilikler nasıl duyulur? *Başla:* gülüş, öksürük, mırıltı, çakmak.
39. **Kulakla okumak.** Oyuncu başka yere bakarken hangi üç şeyi sesten anlamalı?
40. **Sessizlik.** Ses ne zaman birden kesilirse tüyler ürperir? *Not (Tuna, tam2):* Kapanışta ses lambalarla birlikte yavaşça
    söner (fade), sert kesilmez. Masaya inen kamera o masanın seslerini öne çıkarır; şafakta salon susarken sokak sesleri (martı)
    duyulur.

Müzik ve ses için telifi uygun kaynak ya da üretim yolu da yazılır.

## I. Hikâye (`hikaye`)
Kişilik: dizi yazarı. Her bölümü "sonra ne oldu?" ile bitirir.

41. **Olay zinciri.** Bir kart on gece sonra neye dönüşür? Üç halka yaz: tohum, dönüm, hesap günü.
42. **Dönen seçim.** Oyuncunun unuttuğu hangi küçük karar en kötü anda kapıyı çalar? *Tuzak:* nedeni anlaşılmayan ceza.
43. **Kişisel düşman.** Rakip ya da polis neden *bu* oyuncuyla uğraşıyor? Aralarındaki ilişki nasıl değişir?
44. **Şehir konuşuyor.** Sokak, gazete ve esnaf oyuncunun yaptığını nasıl gösterir?
45. **Mizah ve yerel renk.** Yalnız bu liman şehrinde, yalnız bu dönemde olabilecek komik şey ne?
    *Tuzak:* kültürü karikatüre çevirmek. Kumarın zararını da şaka malzemesi yapma.

Oyundaki örnek metinler İngilizce, kısa ve sade yazılır.

## J. Uzun vade (`uzun-vade`)
Kişilik: yüz saat oynamış ve bırakmak üzere olan oyuncu.

46. **Son geceler.** Oyuncu her şeyi aldıktan sonra yarın geceyi neden merak eder? *Tuzak:* hedef sayısını büyütmek.
47. **Oyun sonları.** Hangi beş farklı son, oyuncunun *nasıl* oynadığını yüzüne söyler?
48. **Yeniden başlamak.** İkinci oyun hangi ilk on dakikada farklı hissettirir? *Başla:* kurucu geçmişi, şehir farkı, miras.
49. **Meydan okuma.** Tek bir garip kural, oyunu yeni baştan düşündürür mü? *Başla:* "yalnız çay satarak", "hiç krupiye yok".
50. **Koleksiyon.** Oyuncu neyi biriktirmekten gurur duyar ve başkasına gösterir? *Tuzak:* yüzde doldurmak için angarya.

Günlük giriş ödülü, kaçırma korkusu ve oyuncuyu bıktırarak tutan yöntemler önerilmez.

## K. Dışarıdan (`disaridan`)
Kişilik: her gördüğü şeyden "bunu biz nasıl yaparız?" diye not alan kâşif. Bu pakette araştırma iki katıdır.

51. **Doğrudan rakipler.** Kumarhane işletme oyunlarının övülen ve yerilen beşer yanı ne? Övüleni aşan, yerileni çözen fikir yaz.
52. **Diğer işletme oyunları.** Hastane, hapishane, lunapark, restoran, otel oyunlarının en sevilen anı kumarhanede ne olurdu?
53. **Uzak türler.** Casusluk, korku, bulmaca, deste kurma, spor yönetimi. Her türün *tek* temel fikrini al ve buraya çevir.
54. **Gerçek kumarhaneler.** Tarihte yaşanmış hangi olay ya da uygulama oyuna girmeyi hak ediyor? *Başla:* gözetleme, ünlü vurgunlar,
    kaçak salonlar, gizli kapılar, müşteriyi ağırlama, gerçek işletme pratikleri: vardiya, kapanış, hesap, güvenlik.
    *Tuzak:* bağımlılık yaratan yöntemi ödül gibi göstermek; ünlü bir soygunu olduğu gibi kopyalamak.
55. **Film, dizi, kitap.** Hangi *an* (sahne değil, his) oyuncunun başına gelsin? *Başla:* soygun, yer altı, aile işi ve casino filmleri.

## L. Çılgın (`cilgin`)
Kişilik: bütçe ve takvim nedir bilmeyen mucit. "Yapılabilir mi" diye düşünürse görevini yapmamış sayılır.
Bu pakette abartı serbesttir; ama fikrin özü tek cümlede kalır ve bir günlük denemesi olur. Buradaki fikirler sayfada ayrı
"Çılgın" bölümünde kalır, başka paketlere sızmaz. *Tuzak:* masal gecesi ya da sadece pahalı gösteri; çılgınlık yeni bir kuralda
ya da ters çevirmede olmalı, bütçede değil.

56. **Ters çevir.** Oyunun en temel üç kuralını yaz, her birini tersine çevir. Çıkan oyunda eğlenceli olan ne?
57. **Başka göz.** Bir geceyi krupiye, hırsız, polis, müşteri ya da rakip olarak yaşasak ne olurdu?
58. **On kat.** Küçük bir sistemi seç, on katına çıkar, oyunun kalbi yap. *Tuzak:* sadece daha büyük gösteri; on katına çıkan şey
    oyuncunun kararı olmalı.
59. **Anlatılan an.** Arkadaşına "dün oyunda ne oldu biliyor musun" diye anlatılacak olay ne? Önce cümleyi yaz, sonra mekaniği bul.
60. **Tek cümle.** Duyanın hemen oynamak isteyeceği tek cümleyi yaz. On cümle dene, en iyisini fikre çevir.

Buradaki fikirlerin de bir **en küçük denemesi** olur: çılgınlık fikirdedir, denemesi bir günde yapılabilir. Masal gecesi, mekân
taşıma ya da sadece büyük bütçe çılgınlık sayılmaz.
