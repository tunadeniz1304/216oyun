# House Edge: Oturum Devir Notu (Handoff)

Tarih: 14.12.2026, gece. Bu dosya bir sonraki orkestratör oturumunun kaldığı yerden devam etmesi için yazıldı.

## 1. Proje ve çalışma düzeni

- **Oyun:** House Edge. 2.5D izometrik kumarhane tycoon, 1980'ler sonu kurgusal liman şehri, chibi karakterler. Unity 6000.7.0f1, URP 2D, Input System, uGUI + TextMeshPro.
- **Repo:** `C:\Users\tuna9\projects\216oyun`, GitHub `tunadeniz1304/216oyun`, ana dal `main`.
- **Belgeler (öncelik sırası):**
  - `docs/DECISIONS.md` (MASTER'a üstün, D-01…D-27)
  - `docs/MASTER.md`
  - `docs/ARCHITECTURE.md`
  - `docs/BALANCE.md`
  - `docs/ART_REQUESTS.md` (STYLE BLOCK v3)
  - `docs/qa/*` (SMOKE_BUGS r1–r4, HEURISTIC_REVIEW_wave1, ART_DIRECTION_REVIEW, gelecek)
- **Kullanıcı kuralları (kesin):**
  - Kullanıcıyla her zaman Türkçe konuşulur.
  - Orkestratör kendisi iş yapmaz; her işi alt ajan yapar ve gerektiği kadar paralel alt ajan açılır.
  - Kullanıcı sormadıkça uzun yazılmaz. Her 10 dakikada bir kısa durum raporu verilir (automation `aut_2742f202f001NmfNAlYy8FvUS9`, "House Edge 10dk ilerleme raporu").
  - Git akışı: dal → PR → alt ajan incelemesi → squash merge.
  - Commit, PR ve merge metinlerinde ASLA "Co-Authored-By", "Generated with" ya da herhangi bir AI/Claude/model atfı yazılmaz.
- **Alt ajan modeli:**
  - Varsayılan: `opencode-go/muse-ember-1.1-free#max`. Ücretsiz `opencode/` kotası doldu; Go kullanılıyor.
  - Görsel/estetik analiz ve onun düzeltmeleri: `opencode-go/deepseek-v4.1-flash#high` (kullanıcının özel isteği).
- **Ortam kısıtları:**
  - Aynı anda tek Unity Editor ve tek Blender açık olabilir (RAM).
  - Unity'ye ihtiyaç duymayan işler worktree'lerde paralel yürür: `C:\Users\tuna9\projects\216oyun-wt-*`. Derleme ve test için netstandard2.1 + net8 NUnit harness kullanılır; paket DLL'leri ana klasördeki `Library\ScriptAssemblies`'ten sadece okunur.
  - **Ajanlar GERÇEK fare/klavye simülasyonu yapamaz, pencere odaklayamaz.** Kullanıcı bilgisayarı kullanıyor. Unity içi girdi yalnızca `Button.onClick.Invoke` ya da InputSystem sanal cihazıyla verilir.
  - Oluşturulan `.exe` ajan tarafından çalıştırılmaz. Kullanıcı açıkça isterse orkestratör başlatabilir.
  - **Unity kilitlenme dersi:** `git pull`, `checkout` veya `rebase`'den önce Unity'de boş sahneye geçilmeli. Aksi halde "The open scene(s) have been modified externally" modal diyaloğu Editor'ü kilitler ve onu yalnızca kullanıcı kapatabilir.
  - Git LFS kullanılmıyor (ağ S3'e yükleme yapamıyor). Sketchfab S3 indirmeleri de çalışmıyor.
  - Geçici dosyalar: `C:\Users\tuna9\AppData\Local\Temp\opencode\`.
- **Görsel üretim akışı:**
  - Kullanıcı ekibi Nano Banana 3 ile üretiyor.
  - Paketler `references\out\packages\` altında hazırlanıyor (README + prompts.txt + referanslar, zip ≤25 MB).
  - Teslim zip'leri `Downloads`'a geliyor ve `tools/art/process_delivery.py` ile işleniyor: eşleştirme, QC, şeffaflaştırma, placeholder'ın üzerine yazma; `.meta` dosyalarına dokunulmuyor.

## 2. Mevcut durum (14.12 gece)

- **Birleştirilmiş 55 PR.** 1. dalga mantığı tamam, oynanış testleri r1–r4 tamam. P1, P2, P3, P4 görselleri ve P5 (iki teslim) main'de. Ayrıca:
  - Heuristik inceleme düzeltmeleri: UX-A, UX-B (sokak sahnesi), UX-C (mekân kalabalığı), UX-D/E/F (öğretici, harita, karakter)
  - Eşya kataloğu (36 eşya, tema sprite'ları)
  - HC (HUD, toast, rapor), HB (mini oyun bağlamı), W2a (karar olayları)
- **Merge kuyruğunda** (ajan oturumu `ses_d89f16072ffezLL7ruUraN2MWb`; sırayla işliyor, notlar verildi):
  - **#56** W2c: rakip sıralaması, taşınma onayı, tema rozeti
  - **#57** W3: kayıt slotları (şema v2), gazete, telefon, ara sahne. Not: ortak modal kuyruğu kurulacak.
  - **#58** W2b: kıyafet mağazası, personel paneli
  - **#59** HA: yerleştirme modu (hayalet, R, kalite), Plan hazırlık listesi ve tahmin. Not: tek tıklama mekanizması kurulacak.
  - **#60** UIS: merkezi UiTheme (şu an KOYU), yeni ana menü, Credits, 9-slice
- **Çalışan ajanlar:**
  - **Test turu 5 (Unity, ana klasör, dal `qa/wave1-retest5`)**, oturum `ses_d8a16bf72ffeXW9I2N5kNeSzi4`: aktarım, testler, duman testi, ekran görüntüleri, Windows build. Not: merge kuyruğundan önceki kodu test ediyor; kuyruk bittikten sonra bir test turu (r6) daha gerekecek.
  - **Görsel/estetik + REFERANS UYUMU analizi** (DeepSeek), oturum `ses_d89e448a6ffePb2CPmsRswisTY`. Çıktısı `docs/qa/ART_DIRECTION_REVIEW.md` + PR olacak; RP-1…RP-5 ve RP-ART iş paketlerini tanımlayacak.
- **Son build:** `Builds\Windows\HouseEdge_v0.1.39_win64.zip` (eski sürüm, UX düzeltmelerinden önce).

## 3. KRİTİK KARAR: oyun referanslara benzemeli

Kullanıcı oyunun `references\*.jpeg`'e benzemediğini tespit etti ve referans stiline geçişi ONAYLADI. Yapısal farklar:

1. **Kamera ve ölçek:** Referanslarda bütün mekân uzaktan tek ekranda, çok sayıda küçük eşya var. Bizde tek dev oda ve minik bir masa var (tile 128 px).
2. **Oda yapısı:** Referanslarda `rom_*` duvar ve zemin karolarından kurulmuş ÇOK ODALI kesit var. Bizde tek parça `bgd_*` resmi var. Hata: oda kesiti tek resimle çözülmüştü.
3. **Kalabalık:** Referanslarda her masada müşteri ve personel var.
4. **Arayüz:** Referanslarda AÇIK KREM yuvarlak kartlar, üstte ortalanmış kaynak kapsülleri, sol üstte rozet, sağ üstte City Rank, sol altta ikon araç çubuğu, sağ altta hız düğmeleri var. Build modunda sekmeli, görselli kart ızgarası katalog ve alt aksiyon çubuğu var. **Karar: açık krem referans stili.** #60'ın UiTheme altyapısı kalacak, değerleri açığa çevrilecek.
5. **Şehir haritası:** Referansta izometrik şehir dioraması, leaderboard ve milestone kartları var.
6. **Atmosfer:** Sıcak lambalar, neon, URP 2D ışıklar.

**Yeni kural:** Her QA turuna "referansla yan yana karşılaştırma" adımı eklenecek.

## 4. Sıradaki adımlar

1. Merge kuyruğunun (#56–#60) bitmesini bekle.
2. ART_DIRECTION_REVIEW PR'ını incele ve merge et. RP-1…RP-5 paketlerini **DeepSeek V4.1 Flash High** ile paralel alt ajanlara dağıt; RP-ART için yeni görsel paketi hazırla.
3. RP PR'ları merge kuyruğundan geçince Unity'de test turu r6'yı yap: Generate All, Rebuild All Scenes, testler, duman testi, referans karşılaştırması, ekran görüntüleri. Ardından Windows build ver ve kullanıcıya göster.
4. Bekleyen görsel paketleri dağıtılmayı bekliyor: `P6_street.zip` (25, öncelikli), `P5_followup.zip` (20), `P3_followup.zip` (12), `P4_followup.zip` (6). Teslimler gelince `process_delivery.py` ile işlenecek.
5. Açık konular:
   - Sokak ekonomisi (D-27) birleşik simde dengeli: $500 medyan 2. gece, ilk mekân gecesi yaklaşık +$28.
   - D-15 rakip modeli varsayılan "ortak pazar" (kullanıcı itiraz etmedi).
   - Müzik backlog'da (`docs/BACKLOG.md`).

## 5. Ajan çalışma yöntemi

- Ayrıntı ve keskin kurallar proje kökündeki `AGENTS.md`'dedir; her ajan onu okur.
- Her iş için taze alt ajan açılır; uzun ömürlü ajan onlarca iş boyunca tekrar kullanılmaz. Oturum ID'siyle devam yalnız aynı dosyada çok kısa ek iş içindir. Context şişerse görev kesilir ve iş dosya + çıktı referansıyla yeni ajana devredilir.
- İşler küçük paketlere bölünür: en fazla 3–5 dosya ya da tek ekran/tek sorun demeti, tek kabul kriteri. Prompt; amaç + ilgili dosyalar + kabul kriteri + çalışma komutları + kısa rapor formatını içerir, geçmiş sohbet taşınmaz.
- QA turu tek ajana verilmez: (1) senkron + Rebuild + testler, (2) duman testi + kare çekimi, (3) lint + görsel kapı, (4) build + zip, (5) rapor + PR. Her adım durumu dosyadan okur (`docs/qa/*`, `Temp\opencode\qaN\*`).
- QA/değerlendirme/denetim/kare çekimi/HCI ajanı yalnız bulguları dosyaya kaydeder (kare/log yolları + `docs/qa/*_rN.md` ya da `Temp\opencode\qaN\*`); kod/asset/prefab düzeltmez, commit/push etmez. Düzeltme ayrı ve taze fix ajanındadır; fix ajanı önce bulgu dosyasını (gerekirse kare/log kanıtını) okur, yalnız kapsamındaki bulguları düzeltir ve PR'da bulgu ID'lerine (Vxx/HCI-xx/WP-x) atıf yapar. Aynı ajan hem QA hem fix yapmaz; fix sonrası doğrulama ayrı bir QA/doğrulama ajanındadır (fix ajanı kendi PR testleri dışında "görsel doğrulandı" diyemez).
- Merge kuyruğu tek uzun ajana verilmez; PR başına/küçük partide taze ajan açılır.
- Bilgi ajan hafızasıyla değil dosyayla akar (`docs/qa/SMOKE_BUGS_*`, bu dosya, `VISUAL_PUNCHLIST_*`, ekran klasörleri). Rapor kısadır (PR URL, değişen dosyalar, test sonucu, açık kalanlar); önceki raporlardan madde kopyalanmaz, her bulgu güncel kare/log ile doğrulanır.
