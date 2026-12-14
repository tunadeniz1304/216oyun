# House Edge — Görsel Kapı Bağımsız Denetimi (Tur r7)

> Tarih: 15 Aralık 2026 · Rol: bağımsız sanat yönetmeni / UI denetçisi (QA r7 tablosundan bağımsız ikinci görüş)
> Taban: `origin/main` @ `1911568` · r7 kareleri: `qa/wave1-retest7` @ `2e6658b` (QA raporu) → `%TEMP%\opencode\qa7\screens\*.png` = `references/out/onizleme/r7/` (birebir kopya doğrulandı)
> Kare envanteri: **35 PNG**, hepsi 1920×1080 RGBA, md5 tekrarı **0**. (Not: QA r7 raporu "34 kare" diyor; klasörde 35 var: `08_minigame` ve `09_continue` da karelenmiş, `19_decision_card` **yok**.)
> Yöntem: 35 karenin tamamı referansıyla yan yana (`%TEMP%\opencode\vis7\pages\`) açılıp gözlendi; kritik 20 bölge tam çözünürlükte kırpılıp (`vis7\crops\`) tekrar bakıldı; ölçümler Pillow + numpy + scipy ile bu kareler üzerinde alındı (parlaklık, doygunluk, düzlük, kenar, `#E6E6E6`, bileşen/çerçeve bbox, kontrast). Unity açılmadı, oyun çalıştırılmadı, gerçek fare/klavye kullanılmadı. Kod kök nedenleri `origin/main` @ `1911568` dosyalarından okundu.
> İlgili: `docs/qa/VISUAL_GATE.md` (kapı v1), `docs/qa/VISUAL_PUNCHLIST_r7.md` (düzeltme listesi), `docs/qa/ART_INSCENE_AUDIT_r7.md`, `docs/qa/MARKET_ADOPT.md`, `docs/qa/SMOKE_BUGS_wave1_r7.md` (QA r7), `docs/qa/SMOKE_BUGS_wave1_r6.md`.

---

## 0. Okuma kılavuzu (puanım nasıl alınır)

- **SENİN puanın (1–5):** kapı otomatik-kuralı yok sayılarak **tavansız gerçek benzerlik/olgunluk**: 1 = övünülemez/bozuk kare; 2 = yapı var ama kusur/eksik baskın (kabul edilebilir sınırın altı); 3 = tanınır biçimde referans dilinde, belirgin eksiklerle iyi yolda; 4–5 = hedefte (bu turda **hiç yok**).
- **Otomatik kalan:** `a` yapıştırılmışlık/placeholder/dev adı, `b` kesilme-çakışma/çerçeveye sıfır nefes, `e` okunurluk-kontrast-boyut, `f` palet/metrik, `g` boşluk-kompozisyon, `h` sanat uyumu. `a`/`b` varsa kapı otomatik KALDI.
- **Benim kapım:** GEÇTİ = puan ≥ 3 **ve** `a`/`b`/`h` yok. `e/f/g` uyarıdır, puanı düşürür ama tek başına otomatik kapatmaz.
- Tek satır hüküm: **ÖVÜNÜLEMEZ** (1) / **KABUL EDİLEBİLİR** (2) / **İYİ YOLDA** (3) / **HEDEFTE** (4–5).
- **KRİTİK ÇELİŞKİ:** QA r7 tablosu `16_wardrobe` ve `17_staff_panel` için panel içeriğini (gardırop Buy satırı, `Candidates (3)` düğmesi) anlatıyor. Elimizdeki r7 PNG'lerinde bu iki ekran da **gardırop/personel paneli değil**, açık kalmış mini oyun hostu + toast + Necmi kartıdır (aşağıda VP7-01). Aynı şekilde `08b_citymap_relocate` bir taşınma onayı değil, şehir haritası üstünde açık host karesidir. Denetim **fiilî PNG'lere** göre yapıldı; QA tablosunun bu satırları karelerle uyuşmuyor.

---

## 1. 35 ekran tablosu

| Ekran | Ref | r6 | QA r7 | **SENİN** | Otomatik kalan | En büyük 3 fark (kanıt) | Tek satır hüküm |
|---|---|---:|---:|---:|---|---|---|
| `01_mainmenu` | R-11 / R-01 | 2 | 2 | **3** | e, f | 1) Gece sokağı dioraması + altın logo + krem/altın kapsül menü var; ama L=28,3 (hedef 60–110), üst-sol geniş alan boş slate. 2) `Continue` pasif hâli aktif düğmelerle birebir aynı; alt bant yazısı ~12 px. 3) Referanstaki karakter ön planı/sıcak vitrin bir kare aksiyonu yok; 8 düğme tek sütun. | **İYİ YOLDA** (sahnenin en iyi karesi; karanlık ve küçük yazı cilarıyla) |
| `02_character` | R-11 | 2 | 1 | **2** | a, e, f, g | 1) Üstte `[x][>][ ][ ]` ham adım metni ve `Unnamed "?" · Male · Hair 1/4…` geliştirici artığı (y≈120–140). 2) 3 kart 404–412×528 üstte sıkışmış; alt ~%45 dümdüz koyu boşluk; BOSS PROFILE kartının alt %55'i boş, içindeki 4 satır ~12 px. 3) Sol APPEARANCE kartı koyu-lacivert zemin (referans krem), satır etiketleri 16 px, yardımcı metin ~10 px. | **KABUL EDİLEBİLİR** (prototip; dev adı nedeniyle kapıda otomatik KALDI) |
| `02b_character_randomize` | R-11 | 2 | 2 | **2** | e, f, g | 1) Aynı üst-sol yoğunluğu ve boş sağ kart; özet satırı ~11 px. 2) Alt yarı tamamen boş koyu zemin. 3) Rastgele chibi (bayan, at kuyruğu) yumuşak gradyanlı anime çizim — sahnedeki düz-konturlu chibi ailesinden farklı. | **KABUL EDİLEBİLİR** |
| `02c_character_attributes` | R-11 | 2 | 2 | **2** | a, e, f, g | 1) Özet satırında **`Smoke Tester"Smoke" · Female … · Venue: Smoke Club`** görünür (geliştirici/test adı, ~x 460–760, y≈141) — `a` ihlali. 2) Sağ kartta 3 özellik + ekle/çıkar düğmeleri; açıklamalar ~10–11 px, kartın altı boş. 3) Sayfa/panel zemini düz koyu; referans gibi tek sahne değil. | **KABUL EDİLEBİLİR** (a ihlali ciddi) |
| `03_tutorial` | R-18 | 2 | 1 | **2** | b, e, g, h | 1) Sokak dioraması **pencere gibi** sağ yarıda: sağ kenar x=1618, üst y=171, alt y=907 sert kesim; sol yarı boş slate + HUD. 2) Lamba havuzu neredeyse beyaz yanıyor (850–1250×450–850 bölgesinde 40.338 px ortalama >215, tepe 252); Necmi chibi duvarın üstünde asılı (685–735, 320–430), zemin ~y 780. 3) Necmi öğretici kartı (28,766)–(880,979) alttaki `Hi-Lo case` etiketini kesiyor; gövde 16 px, ipucu 13 px. | **KABUL EDİLEBİLİR** (krem HUD + P6 sanat iyi; kompozisyon/ışık bozuk) |
| `04_street_scene` | R-18 | 2 | 1 | **2** | b, e, g, h | 1) Hover tooltip (404,379)–(716,478) 312×99: yazılar chibi operatörlerin ve `Kara Necmi` etiketinin altında kalıyor ("Catch risk…" okunmuyor), ~13 px. 2) Diğer 3 kareyle aynı pencere-diorama + aşırı poz lamba. 3) `High-card lamp` (409–651, 532–553), `Barbut wall` (1259–1511, 537–558), `Shell box` (1214–1466, 772–793) krem etiketleri 242–252×21 px — proplardan büyük ve kopuk. | **KABUL EDİLEBİLİR** |
| `07_hud_goal` | R-18 | 2 | 1 | **2** | b, e, g | 1) `04_street_scene` ile aynı durumun tekrarı (fark yalnız 32.204 px ışık/animasyon; aynı tooltip çakışması). 2) Aynı pencere-diorama, aynı pozlama, aynı etiket dağınıklığı. 3) Hedef kartı satırları 14 px. | **KABUL EDİLEBİLİR** (tekrar kanıt) |
| `03_street_hand` | R-13 | 2 | 1 | **2** | b, e, f, g | 1) Modal 1132×731 @(394,165); `Hi-Lo case` başlığı üst altın çizgiye 0–2 px mesafede (y 167–190, çizgi 161–166), X düğmesi köşe çizgisinin üstünde. 2) Yeşil çuha 850×270 ama kart yalnız 68×64 px (J♠), `J of spades`/`Next card` ~12 px; alt koyu lacivert ~200 px boşluk; bet satırı 13 px. 3) `$10` fişi beyaz kare zeminli (chip_stack_10_a placeholder); `Higher %16 x6.69` yeşil dikdörtgeni kapsül dile aykırı. | **KABUL EDİLEBİLİR** |
| `05_street_minitable_hilo` | R-13 | 2 | 1 | **2** | b, e, f, g | 1) Aynı modal, çuhada yalnız 1 kart arkası (90×140) var; kart yuvası boş, modal ~%65 boş koyu lacivert. 2) Başlık çerçeveye yapışık; alt metinler 12–13 px. 3) L=31,4 (hedef 60–110) — kare koyu. | **KABUL EDİLEBİLİR** |
| `05b_cheat_bar` | R-13 | 2 | 1 | **1** | b, e, f | 1) Krem toast (514,746)–(1406,921) 892×175 zamanlama çubuğunun tamamını kapatıyor; çubuktan yalnız x 1408–1521 arası 113 px şerit görünüyor. 2) `Watch the marker — press Space in the zone.` 16–18 px; alttaki Necmi kartı ayrı katman. 3) Kare koyu, çuha boş. | **ÖVÜNÜLEMEZ** (mekanik geri bildirim görünmez) |
| `05c_craps` | R-13 | 2 | 2 | **2** | b, e, f, g | 1) `UNDER 7` (630,477)–(940,522) ve `OVER 7` (980,477)–(1290,522): koyu kahve kapsül üstünde koyu kahve metin, kontrast ~1,5:1 — okunmuyor. 2) Çuha 850×360 boş; yalnız 1 satır ipucu + 2 düğme; alt panel ~%55 boş. 3) `$10` seçili fiş beyaz kare zeminli; metinler 13–18 px. | **KABUL EDİLEBİLİR** |
| `05d_shell` | R-13 | 2 | 2 | **2** | e, f, g, h | 1) Kupalar `itm_shell_cup_a` ile üç özdeş gri-metal **boya kovası** gibi (gradyan + siyah sıçrama); çuha/masa yüzeyi yok, boş yeşil dikdörtgende yüzüyor. 2) Alt panel ~%55 boş; 13 px metinler. 3) Kare koyu L=30,6. | **KABUL EDİLEBİLİR** |
| `06_street_report` | R-09 | 2 | 2 | **2** | e, f, g | 1) INCOME sütununda 6 nokta/1 etiket, EXPENSES'ta 8 nokta/0 etiket — boş madde işaretleri. 2) `7-NIGHT PERFORMANCE` grafiğinde 7 çubuk yerine yalnız iki yumurta biçimli 20×60 turuncu leke: (1394,562)–(1414,622) ve (1440,562)–(1460,622). 3) `Total Cash: $132` altın çerçeveye dayanıyor/taşıyor (~x 1532, çerçeve 1538); tüm metin 12–14 px; L=23,2. | **KABUL EDİLEBİLİR** (iskelet R-09'a benziyor, içerik bozuk) |
| `12_report` | R-09 | 2 | 2 | **2** | e, f, g | 1) Aynı boş noktalar (5+7) ve aynı iki yumurta grafik (7 ve 8 etiketli). 2) Rapor arkasında plan paneli açık kalmış: `OPEN NIGHT`, `DECOR/INFRASTRUCTURE`, `Street Craps Table`, `Wheel of Fortune` kartları sağdan sırıtıyor. 3) Metinler 12–14 px; `NET LOSS -$253` kartı okunur tek güçlü öğe. | **KABUL EDİLEBİLİR** |
| `08_citymap` | R-04 | 2 | 2 | **3** | a, b, e, g | 1) Diorama + renkli pin etiketleri + CITY LEADERBOARD (4 satır) + CITY MILESTONES (3 krem satır) + RETURN TO CASINO/WORLD STATS + HARBOR/MARKET/SEASIDE sekmeleri — **R-04 kompozisyonu yakalandı**, pin çakışması yok. 2) Detay kartı (48,640)–(560,764): gövde 13 px, renk `#889097` / krem `#F4F2E7` = **2,88:1**; son satır `…cops on every` kelime ortasında kesik (kart sağı 560, metin 599'a kadar). 3) Necmi kartı (28,766)–(880,979) haritanın sol altını ve alt sekmelerin üstünü kapatıyor; leaderboard 4. satırda **`Smoke Tester (YOU)`** test adı görünür (~x 1510–1700, y≈410–430) ve alt yazılar 11 px. | **İYİ YOLDA** (en büyük kazanım; test adı + detay metni düzeltilmeli) |
| `08b_citymap_relocate` | R-04 | 2 | 2 | **1** | a, b, e, f, h | 1) Kare "taşınma onayı" değil: harita üstünde **HI-LO MINI-GAME hostu** açık, içinde **rulet çarkı + ızgara**, başlık HI-LO diyor; `LAST NUMBERS` panelinde **100×100 saf beyaz kare** (1427,375)–(1527,475). 2) Sekme etiketi `BLACJACK` (K düşmüş). 3) L=30,5; arka planda plan paneli ve `Relocate` akışı görünmüyor. | **ÖVÜNÜLEMEZ** |
| `09_venue_plan` | R-19 | 2 | 1 | **1** | a, b, e, g, h | 1) Plan/katalog/hayalet yok; ekranı 1360×840 host (200,129)–(1624,899) kaplıyor; sağ kenarda plan paneli kesik sırıtıyor. 2) Beyaz 100×100 kare (1427,375). 3) Necmi kartı (28,766)–(880,979) hostun sol altını kapatıyor. | **ÖVÜNÜLEMEZ** |
| `15_placement_ghost` | R-19 | 2 | 1 | **1** | a, b, e, g | 1) `09_venue_plan` ile neredeyse aynı kare (host açık, beyaz kare, aynı katmanlar); hayalet/ızgara/katalog görünmüyor. 2) ROTATE/MOVE/SELL/DONE çubuğu ve `DONE` ancak en altta arka planda seçiliyor. 3) Hayalet `ghostValid` durumu ispatlanamıyor. | **ÖVÜNÜLEMEZ** |
| `10_venue_night_crowd` | R-17 | 2 | 1 | **1** | a, b, e, g | 1) Host kalabalık sahneyi tamamen kapatıyor; karede 0 müşteri/chibi görünür (referans R-17: 12 chibi). 2) Beyaz kare (1427,375)–(1527,475); başlık HI-LO, görsel rulet. 3) Necmi kartı hostun üstünde; L=44,5. | **ÖVÜNÜLEMEZ** |
| `06_venue_night` | R-17 | 2 | 1 | **1** | a, b, e, g | 1) 4 katman üst üste: krem HUD (iyi) + host + plan paneli (sağdan kesik) + Necmi kartı; mekân gecesi görünmüyor. 2) Beyaz kare + HI-LO/rulet uyumsuzluğu + `BLACJACK`. 3) `Objectives` satırları 14 px, host `BET` 13 px, `Max $0` 15 px. | **ÖVÜNÜLEMEZ** |
| `06b_instant_event` | R-17 | 2 | 1 | **1** | a, b, e, g | 1) `06_venue_night` ile aynı yığın; tek fark `EVENT LOG · Burst Pipe` kartı sol üstte. 2) Olay ikonu/pini sahnede görünmüyor (host altında). 3) Beyaz kare + Necmi kartı çakışması sürüyor. | **ÖVÜNÜLEMEZ** |
| `13_minigame_roulette` | R-21 | 1 | 1 | **1** | b, e, g, h | 1) Host başlığı `STREET HI-LO MINI-GAME`; içerik alanı bomboş lacivert, tek yazı `RESULT: LOST · PAYOUT $0 · NET -$25`; rulet çarkı/ızgara/çip rayı **hiç çizilmemiş**. 2) `No ready table for that game here.` toast'ı (514,746)–(1406,921) `Max $0` ve bet rayının üstünü kapatıyor. 3) Necmi kartı hostun alt kenarını kesiyor; `BLACJACK`. | **ÖVÜNÜLEMEZ** |
| `14_minigame_blackjack` | R-12 | 1 | 1 | **1** | b, e, g, h | 1) `13` ile birebir aynı boş host (yalnız CASH farkı); blackjack masası/kartları/slot kabini yok. 2) Aynı toast + kart çakışması. 3) Pasif sekme kanıtı bile değil — oyun içeriği render edilmemiş. | **ÖVÜNÜLEMEZ** |
| `08_minigame` | — | — | — | **1** | b, e, g | 1) Host başlığı doğru (`STREET HI-LO MINI-GAME`) ama görsel alan boş; yalnız sonuç şeridi ve `BET $50 / Max $0` var. 2) Host arkasında plan paneli ve Necmi kartı; kart host alt kenarını kesiyor. 3) Sekmeler `BLACJACK`. | **ÖVÜNÜLEMEZ** |
| `16_wardrobe` | R-05 (yard.) | — | 1 | **1** | a, b, e, g | 1) **Gardırop paneli karede yok**: host + `Hi-Lo Table (Standard). Hired. Trash cleared.` toast'ı + Necmi kartı; toast Necmi kartının arkasında yarı gizli. 2) Beyaz 100×100 kare. 3) Başlıkta `HI-LO MINI-GAME`, görselde rulet. | **ÖVÜNÜLEMEZ** |
| `17_staff_panel` | R-10 | 3 | 1 | **1** | a, b, e, g | 1) Personel paneli/aday kartları karede yok; `16_wardrobe` ile aynı host yığını (121.646 px fark, aynı durum). 2) Beyaz kare + toast + Necmi kartı. 3) `Hired. / Trash cleared.` mesajları host altında. | **ÖVÜNÜLEMEZ** |
| `18_ranking` | R-04 (yard.) | — | 2 | **2** | a, b, e, g | 1) `City rankings` modalı (502,272)–(1418,837) 916×565; içinde tek cümle (`No weekly ranking yet…`, 16 px) + `CLOSE`; parlak metin modal alanının ~%3,6'sı → ~%90 boş. 2) Necmi kartı (28,766)–(880,979) modalın sol altıyla **378×71 = 26.838 px²** kesişiyor. 3) Arka planda `CITY LEADERBOARD` 4. satırda **`Smoke Tester (YOU)`** test adı ve detay kartı aynı düşük kontrastla duruyor. | **KABUL EDİLEBİLİR** (boş durum çok çıplak) |
| `20_newspaper` | R-07 | 3 | 1 | **1** | a, b, e, h | 1) Kâğıt şablonu `#E6E6E6` opak dikdörtgen **(440,160)–(1480,920) = 159.166 px** (ekranın %7,7'si) — net beyaz kâğıt bloğu. 2) Manşet iki yandan kesik (`NEW CLUB LIGHTS UP THE HARBOR!` kutusu taşıyor, koyu piksel 1080–1499), gövde 3 satır 13 px sağdan taşıp kesiliyor; foto alanı boş koyu lacivert dikdörtgen; şablonun gri sahte metin blokları duruyor. 3) Arka planda host (`HI-LO MINI-GAME` yazısı kâğıdın üstünden taşıyor) + plan paneli + Necmi kartı; `CONTINUE` kâğıdın altında yarım. | **ÖVÜNÜLEMEZ** |
| `22_cutscene` | R-08 | 3 | 1 | **2** | b, e | 1) Kesit illüstrasyonu (sıcak tier1 dioraması) güzel ama Blackout alfa 0.96 yetmiyor: sol kenarda OBJECTIVES kartı, sağda plan paneli `OPEN NIGHT / Street Craps Table / Wheel of Fortune`, üstte hayalet `HI-LO MINI-GAME` okunuyor. 2) Necmi kartı (28,766)–(880,979) kesit görselinin sol altını kapatıyor. 3) Altyazı 16 px, ilerleme `1/3` 12 px, başlık 28 px (hedef 40+). | **KABUL EDİLEBİLİR** (görsel 3'lük, kare 2'lik) |
| `23_save_slots` | R-11 (yard.) | — | 1 | **2** | a, b, e, f, g | 1) `Autosave — Smoke` ile `LOAD GAME` aynı satırda üst üste (parlak başlık bbox 397–625 × 174–200; panel (340,140)–(1580,940)). 2) Slot adlarında `Smoke`, `Smoke Tester` test adı görünür; `Load/Delete` zeytin-kahve, pasif gibi. 3) L=7,2, düzlük %94, kenar 0,0099; panelin alt %40'ı boş; metin 15–16 px. | **KABUL EDİLEBİLİR** (başlık çakışması kapıda otomatik KALDI) |
| `24_relocate_confirm_t2` | R-04 (yard.) | — | 2 | **2** | a, e | 1) Panel derli toplu (başlık, 4 bilgi satırı, altın Confirm + krem Cancel) ama gövde 13–14 px. 2) `Items: move (unfitting sold)` ve `Old venue: sold for $900` tam genişlik krem **düğme gibi** duruyor; okunur bilgi satırı olduğu anlaşılmıyor. 3) Arkada `Relocate here` yeşil düğmesi, detay kartı ve leaderboard'da **`Smoke Tester (YOU)`** açıkta; L=28,8. | **KABUL EDİLEBİLİR** |
| `25_tier2_night` | R-16 | 1 | 1 | **1** | a, b, e, g | 1) Tier2 gecesi görünmüyor (hedef 20 chibi); kare `06_venue_night` host yığınının aynısı, yalnız CASH başka. 2) Beyaz 100×100 kare + HI-LO başlığı/rulet görseli + `BLACJACK`. 3) Sağda kesik plan paneli. | **ÖVÜNÜLEMEZ** |
| `26_tier3_night` | R-20 | 1 | 1 | **1** | a, b, e, g | 1) Tier3 kumarhanesi görünmüyor; aynı host yığını + `No trash piles to clean.` toast'ı. 2) Beyaz 100×100 kare; Necmi kartı yok ama toast host altını kapatıyor. 3) Sağda plan paneli kesik. | **ÖVÜNÜLEMEZ** |
| `27_settings` | R-11 (yard.) | — | 2 | **2** | e, f | 1) Panel derli toplu (2 slider, 2 onay kutusu, 2 çözünürlük düğmesi, altın RESUME) ama altın çerçeve yok, lacivert-lacivert üstüne; başlık 18 px. 2) `1920 x 1080` / `1280 x 720` aynı görünüyor — seçili olan belirsiz; `Fullscreen` boş gri kare. 3) L=12,9, kenar 0,0192; etiketler 14–15 px. | **KABUL EDİLEBİLİR** |
| `09_continue` | R-11 / R-01 | — | — | **3** | e, f, b? | 1) `01_mainmenu` ile aynı sahne (fark yalnız ışık/animasyon; ters panel yok) — ayrı bir "devam" durumu yok, `Continue` hâlâ pasif görünmüyor. 2) Aynı karanlık (L=28,2), 12 px sorumluluk yazısı. 3) Kanıt değeri tekrar. | **İYİ YOLDA** (menünün kopyası; ayrı kare sayılmadı) |

**Puan ortalamam: 58 / 35 = 1,66 / 5.**
- QA r7'nin 34 satırlık listesindeki mevcut 33 kare üzerinden ortalama: 54 / 33 = **1,64**.
- Host tarafından kapatılan 13 kare (`08_minigame, 08b, 09, 15, 10, 06_venue, 06b, 13, 14, 16, 17, 25, 26` = hepsi 1) çıkarıldığında kalan 22 karenin ortalaması **2,05**.
- **Benim kapıma göre geçen: 1 / 35** (`01_mainmenu`; `09_continue` aynı sahnenin tekrarı olduğu için geçen sayılmadı). `08_citymap` 3 puanla en yakın aday ama detay kartındaki kesik satır (`b`) ve leaderboard'daki `Smoke Tester (YOU)` test adı (`a`) nedeniyle kaldı.
- Hüküm dağılımı: ÖVÜNÜLEMEZ (1) **15**, KABUL EDİLEBİLİR (2) **17**, İYİ YOLDA (3) **3** (`01_mainmenu`, `08_citymap`, `09_continue`), HEDEFTE (4–5) **0**.

---

## 2. Ölçüm tablosu (Pillow; referans bantları: L 60–110, düzlük < %65, kenar ≥ 0,020, `#E6E6E6` > 2.000 px yok)

| Ekran | L | Doygunluk | Düzlük % | Kenar | E6 px (en büyük) | Ekran | L | Doygunluk | Düzlük % | Kenar | E6 px |
|---|---:|---:|---:|---:|---|---|---:|---:|---:|---:|---|
| 01_mainmenu | 28,3 | 0,291 | 25,0 | 0,0321 | 0 | 20_newspaper | 83,2 | 0,202 | 42,8 | 0,0500 | **159.166** |
| 02_character | 52,1 | 0,367 | 84,8 | 0,0257 | 0 | 22_cutscene | 29,5 | 0,290 | 52,9 | 0,0425 | 0 |
| 02b_randomize | 51,5 | 0,367 | 84,5 | 0,0263 | 0 | 23_save_slots | 7,2 | 0,435 | 94,0 | 0,0099 | 0 |
| 02c_attributes | 51,2 | 0,368 | 84,1 | 0,0277 | 0 | 24_relocate_confirm_t2 | 28,8 | 0,363 | 56,0 | 0,0527 | 0 |
| 03_tutorial | 64,0 | 0,306 | 59,6 | 0,0416 | 0 | 25_tier2_night | 27,1 | 0,412 | 49,5 | 0,0461 | 0 |
| 04_street_scene | 66,8 | 0,300 | 60,1 | 0,0427 | 0 | 26_tier3_night | 43,6 | 0,373 | 47,7 | 0,0469 | 0 |
| 07_hud_goal | 66,6 | 0,300 | 60,0 | 0,0428 | 0 | 27_settings | 12,9 | 0,361 | 59,5 | 0,0192 | 0 |
| 03_street_hand | 32,7 | 0,412 | 57,4 | 0,0393 | 0 | 06_street_report | 23,2 | 0,377 | 68,7 | 0,0267 | 0 |
| 05_street_minitable_hilo | 31,4 | 0,414 | 59,9 | 0,0357 | 0 | 12_report | 30,8 | 0,315 | 46,3 | 0,0406 | 0 |
| 05b_cheat_bar | 48,4 | 0,370 | 50,4 | 0,0395 | 0 | 08_citymap | 75,0 | 0,324 | 46,3 | 0,0862 | 0 |
| 05c_craps | 31,0 | 0,418 | 58,4 | 0,0309 | 0 | 08b_citymap_relocate | 30,5 | 0,400 | 44,0 | 0,0500 | 0 |
| 05d_shell | 30,6 | 0,412 | 60,3 | 0,0310 | 0 | 08_minigame | 32,9 | 0,386 | 63,2 | 0,0334 | 0 |
| 06_venue_night | 44,5 | 0,355 | 40,9 | 0,0523 | 0 | 09_continue | 28,2 | 0,293 | 25,0 | 0,0319 | 0 |
| 06b_instant_event | 45,4 | 0,352 | 40,8 | 0,0531 | 0 | 09_venue_plan | 60,9 | 0,318 | 33,9 | 0,0561 | 0 |
| 10_venue_night_crowd | 44,5 | 0,355 | 41,1 | 0,0523 | 0 | 13_minigame_roulette | 49,5 | 0,346 | 58,8 | 0,0350 | 0 |
| 14_minigame_blackjack | 49,4 | 0,346 | 58,8 | 0,0340 | 0 | 15_placement_ghost | 50,3 | 0,345 | 34,6 | 0,0552 | 0 |
| 16_wardrobe | 47,7 | 0,321 | 41,0 | 0,0501 | 0 | 17_staff_panel | 47,4 | 0,337 | 39,6 | 0,0506 | 0 |
| 18_ranking | 37,6 | 0,376 | 60,3 | 0,0447 | 0 | — | | | | | |

> Not: E6 maskesi yalnız gazetede patlıyor; asıl (a) ihlali gazete kâğıdı + `LAST NUMBERS` **saf beyaz** 100×100 kare (8 karede: 06, 08b, 09, 15, 16, 17, 25, 26) + `$10` fişi beyaz zeminidir. Koyu ekranlarda (L<60) krem HUD tek başına yetmiyor; ref ortalaması 86.

---

## 3. r7'de gözle görülür kazanımlar

1. **Krem HUD ailesi (RP-2) — gerçekten oldu.** 5 hücreli kapsül (448,32)–(1472,92) 1024×60, renkli ikonlar (para, yıldız, alev, kalkan, saat), LICENSED rozeti (28..?), CITY RANK #1, krem OBJECTIVES kartı (30,132)–(361,285), sol alt 5 ikonlu araç çubuğu, sağ alt krem hız kapsülü. Referans R-17/R-18'in HUD dili ilk kez net yakalandı; hiçbir karede UI ışıktan kararmıyor.
2. **Şehir haritası (RP-4) — en büyük sıçrama.** Liman dioraması, ikonlu krem pinler (çakışma yok!), `CITY LEADERBOARD` (altın/mavi/kırmızı/mor satırlar), `CITY MILESTONES` (3 krem satır + rozet), `RETURN TO CASINO` + `WORLD STATS`, HARBOR/MARKET/SEASIDE sekmeleri. `08_citymap` benim puanımda 2→**3**.
3. **Ana menü (RP-2).** `bg_menu_main` gece sokağı, altın `HOUSE EDGE` logosu, vitrin sıcak ışığı, chibi; krem kapsül butonlar + altın `NEW GAME`. Tek başına geçen kare. 1→**3**.
4. **Sokak sanatı (RP-1 + P6).** `STR-00x` plakaları ve beyaz kartlar **yok**; yağmur, tuğla bina, dört P6 prop'u, 3 operatör chibi ve Necmi chibi'si sahnede; Necmi diyalog portresi artık chibi dilinde (yarı gerçekçi portre gitti).
5. **Şehir haritası dışındaki rapor iskeleti.** Lacivert + altın çerçeve, 3 sütun, `NET LOSS` kartı, `KEY METRICS`, altın `NEXT NIGHT` — R-09 düzeni tanınıyor (içerik hataları ayrı).
6. **Modal çerçeve dili.** `24_relocate_confirm_t2` ve `27_settings` düzgün hiyerarşili lacivert+altın paneller; sokak mini masasında yeşil çuha, altın çerçeveli kart arkası, krem `OBJECTIVES` + chibi portreli Necmi kartı.
7. **Teknik hijyen.** 35 kare tek commit'ten, duplicate yok; `#E6E6E6` bileşeni yalnız gazetede; minik/bozuk AI eski portreler yok. Plan katalog ızgarası, sekmeler, alt aksiyon çubuğu, `BUILD MODE` kurdelesi kodda ve `12_report` arkasında kısmen görünür.

---

## 4. Hâlâ utanç verici (öncelik sırasıyla)

1. **Mini oyun hostu 13 karede sahneyi yiyor** (`08_minigame, 08b, 09, 15, 10, 06, 06b, 13, 14, 16, 17, 25, 26`): gece/plan/taşınma/gardırop/personel/geç-gece karelerinin hiçbirinde asıl ekran görünmüyor. Bu tek hata yüzünden **mekân gecesi, tier1/2/3 kalabalık, plan, hayalet, gardırop, personel, rulet, blackjack, slot, taşınma onayı görsel olarak kanıtsız**.
2. **Host içi desenkron:** başlık `HI-LO MINI-GAME` ↔ görsel rulet çarkı; `13/14/08_minigame`'de görsel alan bomboş; sekmede `BLACJACK`.
3. **`LAST NUMBERS` panelinde 100×100 saf beyaz kare** (1427,375)–(1527,475) — 8 karede; koyu panelin ortasında parlayan beyaz delik.
4. **Gazete (20):** 159.166 px `#E6E6E6` kâğıt bloğu, iki yandan kesik manşet, kesik 13 px gövde, boş koyu foto kutusu, şablonun gri blokları, arkada host+plan. r6'nın 3'lük karesinden görsel olarak **gerileme**.
5. **Raporlar (06, 12):** yarım düzine boş nokta, 7-gece grafiği yerine iki turuncu yumurta, 12–14 px metin, `Total Cash` çerçeveye dayalı; 12'de arkada plan paneli.
6. **Öğretici kartı her şeyin üstünde:** `Hi-Lo case` etiketi (04), şehir haritası (08), ranking modalı (18 — 26.838 px²), gazete kâğıdı (20), cutscene görseli (22), host alt kenarı (06,08,09,13,15,16,17).
7. **Test/geliştirici adları 5 karede:** karakter yaratma `Unnamed "?"` (02), `Smoke Tester"Smoke" · Venue: Smoke Club` (02c), şehir haritası + ranking + relocate leaderboard'unda **`Smoke Tester (YOU)`** (08, 18, 24), kayıt slotlarında `Smoke` (23). Üstüne `[x][>][ ][ ]` ham adım çubuğu, 3 küçük kart üstte, alt %45 boş, BOSS PROFILE kartı boş ve 10–12 px.
8. **Kayıt slotları (23):** `Autosave — Smoke` ile `LOAD GAME` iç içe; `Smoke` test adı; L=7,2, düzlük %94.
9. **Sokak (03/04/07):** diorama sağ yarıda pencere gibi (sert kenar 1618/171/907), lamba havuzu beyaza yanmış, Necmi duvar üstünde asılı, tooltip chibi'lerin altında kaybolmuş, 13 px; etiket kapsülleri proplardan büyük.
10. **Sokak mini masaları (03_street_hand, 05, 05b, 05c, 05d):** 1132×731 koyu modalın ~%60'ı boş; kart 68×64; 12–13 px metin; başlık çerçeveye yapışık; UNDER/OVER ~1,5:1; toast zamanlama çubuğunu yutuyor; kupalar boya kovası; `$10` fişi beyaz kare.
11. **Cutscene (22):** güzel illüstrasyonun kenarlarından plan paneli/OBJECTIVES/host sızıyor; altyazı 16 px.
12. **Ranking (18) ~%90 boş modal**, **Ayarlar (27) L=12,9/seçili çözünürlük yok**, **Relocate onayı 13 px + bilgi satırları düğme gibi**.

---

## 5. Piyasa durumu (MR-19 gereği, tek cümle)

- `01_mainmenu`: Steam kapsülü gibi "logo + tek gece sokağı + iki eylem" hissi yakın (Dave/Schedule I kapsül dili); 231 px kapsül testi yapılmadı.
- `04_street_scene`: Liar's Bar masası değil, Two Point/Cult "diorama + üstte ince HUD" hissi; kompozisyon pencereye hapsolmuş.
- `08_citymap`: Two Point overlay disiplinine yakın; en "normal oyun" duran kare.
- `06/12_report`: Cult "no fat" ilkesinin tersi — sütunlar boş noktalarla dolu, grafik bozuk.
- `13_minigame_roulette`: Balatro ölçüsünde bir masa/kabin yok; boş lacivert panel erken erişim prototipi gibi.
- `20_newspaper`: Dave/Cassette nesne metaforu doğru seçilmiş, uygulama "yapıştırılmış şablon" gibi.

Ayrıntılı düzeltme maddeleri: `docs/qa/VISUAL_PUNCHLIST_r7.md`.
