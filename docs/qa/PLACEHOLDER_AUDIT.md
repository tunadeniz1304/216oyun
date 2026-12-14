# House Edge — Placeholder Denetimi (sprite bağlama PR'ı)

Tarih: 14.12.2026 · Kapsam: oyunda görünen her görsel slotu; yöntem: her PNG için
git ilk/son commit'i ("Görseller: P1..P5" teslimi mi?), köşe alfa/RGB ölçümü (opak
`#E6E6E6` + STR plakası = üretilmiş placeholder), dosya boyutu ve görsel örnekleme.
`docs/qa/ART_DIRECTION_REVIEW.md` (AD-11) bulgularıyla aynı sonuç: sokak
placeholder'ları **koda bağlı ama dosyaları placeholder**; sorun "zip gelmedi"
değil, **P6_street paketi henüz üretilip teslim edilmedi**.

## Ekrandaki adamın kaynağı

Görüntü: kahverengi saçlı, mavi gömlekli, lacivert pantolonlu düz chibi; gri kare
zemin; yanında tuğla duvar ve kesik etiket "…ut wall" (Barbut wall).

- Adam: `Assets/_Project/Art/Generated/chr_operator_craps_01.png` (768×1024, 16 KB,
  sol altta "STR-012" plakası, opak #E6E6E6 köşeler). `SceneBuilder`
  `MakeStreetSpot(... CrapsSpot ..., "chr_operator_craps_01")` ile `NpcImage`'a bağlar.
- Duvar prop'u: `itm_street_craps_wall_a.png` ("STR-002", aynı gri zemin).
- Etiket: `StreetSpotView` isim metni "Barbut wall"; kesik görünmesi nokta
  kutusunun sağa taşmasıdır, görsel değil metin/yerleşim (RP-1 kapsamı).
- Dosyalar `6fde35c` "Sokak sahnesi" commit'iyle, teslim değil placeholder olarak
  girdi. Gerçek karşılıkları **P6_street** paketinde (STR-002/STR-012) tanımlı,
  `references/out/packages/P6_street/` hazır bekliyor; teslim zip'i gelmedi.

## Envanter (400 PNG)

| Slot grubu | Dosya(lar) | Durum |
|---|---|---|
| Sokak arka planı | `bgd_street_corner.png` | GERÇEK (P2) |
| Sokak propları ×4 (Hi-Lo kasası, Barbut duvarı, Üç kâğıt kutusu, Yüksek kart lambası) | `itm_street_*_a.png` | PLACEHOLDER — P6_street (STR-001…004) |
| Sokak NPC: operatörler | `chr_operator_craps_01.png`, `chr_operator_shell_01.png` | PLACEHOLDER — P6_street (STR-012); **bu PR'da gerçek yedeğe bağlandı** |
| Sokak NPC: Kara Necmi tam boy | `chr_kara_necmi_fullbody_teasing_a.png` | PLACEHOLDER — P6_street (STR-005); **bu PR'da gerçek portreye bağlandı** |
| Sokak NPC: Hi-Lo (krupiye) / Yüksek kart (kumarcı) | `chr_staff_dealer_01.png`, `chr_customer_gambler_01.png` | GERÇEK (P5/P4) |
| Sokak mini masa: zar yüzleri ×6, fişler ×4, kupa | `dice_face_*.png`, `chip_stack_*_a.png`, `itm_shell_cup_a.png` | PLACEHOLDER — P6_street (STR-003b/007/008); `chip_stack_100_a` koda bağlı değil |
| Sokak mini masa: kart ön yüzleri ×52 | `Art/Cards/card_*.png` (Kenney, 64×64) | GERÇEK (hazır asset) ama düşük çözünürlük |
| Kart arkası (sokak + mekân mini oyunları) | `card_back_ai_a.png` (P4, gerçek) vs kullanılan `card_back.png` (Kenney 64px) | **bu PR'da AI arkası öncelikli bağlandı** |
| Zamanlama çubuğu şablonu | `ui_timing_bar_template_a.png` ("STR-006") | PLACEHOLDER dosyası — koda **bağlı değil**, çubuk kodla çiziliyor (P6 STR-006) |
| Rulet mini çarkı | `roulette_mini_wheel_a.png` ("STR-009") | PLACEHOLDER — P6_street; dosyası koda bağlı değil, çark kodla çiziliyor |
| Mekân arka planları (basamak ×5) | `bgd_tier*_room_*.png` | GERÇEK (P1/P2/P3) |
| Tema duvarları ×4 | `bgd_theme_wall_*.png` (P1, gerçek) | **bu PR'da bağlandı**: aktif tema setinde mekân arka planı olur |
| Kariyer özeti arka planı | `bg_career_summary.png` (P3, gerçek) | **bu PR'da CareerSummaryPanel'e bağlandı** |
| Ana menü arka planı + logo | `bg_menu_main.png`, `logo_house_edge.png` | GERÇEK (P3/P2) |
| Şehir haritası | `map_city_overview.png` | GERÇEK (P4); pinler P6 (STR-011, dosya yok) |
| Oda parçaları (duvar/zemin/kapı) | `rom_*.png` ×28 (`Generated/Items/`) | GERÇEK (P4/P5) — görünüm tüketimi RP-1'de |
| Eşya sprite'ları | `itm_*.png` ×123 (`Generated/Items/`) | 118 GERÇEK (P-teslim) + **5 Blender render kalıntısı** (aşağıda) |
| Müşteriler (6 arşetip) | `chr_customer_*_01.png` | GERÇEK (P4); oturan varyantlar P6 (STR-010, dosya yok) |
| Personel (14 sprite) | `chr_staff_*_01/02.png` | GERÇEK (P5); *_02 ×5 `.meta`'sı QA tur 5'te eklendi ama Default texture ayarındaydı → **Sprite ayarı bu PR'da düzeltildi** |
| Oyuncu katmanları (baz/saç/yüz/kıyafet) | `chr_player_*.png` ×17 | GERÇEK (P1) |
| Gardırop aksesuarları | `wrd_*.png` ×12 | GERÇEK (P1/P2/P4/P5); saatler P4_followup'ta yeniden üretim isteğinde |
| Portreler (Necmi, Haydar, Rıza, Hasan, rakipler) | `chr_*_portrait_*.png` ×15 | GERÇEK (P1/P2/P4) |
| HUD + olay ikonları | `icon_ai_*.png` ×22 | GERÇEK (P2/P3); 9 HUD ikonu `.meta`'sı QA tur 5'te eklendi ama Default texture ayarındaydı → **Sprite ayarı bu PR'da düzeltildi** |
| Kenney ikon/UI paketleri | `Art/Icons` ×32, `Art/UI` ×27 | GERÇEK (hazır asset, CC0) |
| UI çerçeve/buton (AI) | `ui_panel_frame_ai_a.png`, `ui_panel_frame_ai_dark.png`, `ui_button_ai_a.png` | GERÇEK (P4 + tema türevi); dark `.meta`'sı yoktu → **bu PR'da eklendi**, üçüne de 9-slice ayarı işlendi |
| Gazete/telefon şablonları | `ui_newspaper_template.png`, `ui_phone_template.png` | GERÇEK çizim (P3/P5) ama gazete zemini opak #E6E6E6 — şeffaf sürüm RP-ART'ta (ART-UI-09) |
| Ara sahneler | `cut_*.png` ×6 | GERÇEK (P4) |
| Stil sayfası | `style_sheet_v01.png` ("STY-001", 24 KB) | PLACEHOLDER — oyunda kullanılmıyor, üretim referansı bile placeholder |
| Kodla çizilen yer tutucular | `VenueCrowdController` 16×32 beyaz dikdörtgen (sprite çözülemezse), balon dairesi, yerleştirme hayaleti | Yedek yollar; sprite'lar çözülürse görünmez. Kalabalık çözümlemesine 01-varyant yedeği **bu PR'da eklendi** |

### Placeholder dosyaları (kalan)

- **P6_street bekliyor (20 dosya diskte placeholder + 5 dosya henüz yok = 25):**
  `itm_street_hilo_case_a`, `itm_street_craps_wall_a`, `itm_street_shell_box_a`,
  `itm_shell_cup_a`, `itm_street_highcard_lamp_a`,
  `ui_timing_bar_template_a`, `dice_face_1..6`, `chip_stack_10/25/50/100_a`,
  `roulette_mini_wheel_a`, `chr_kara_necmi_fullbody_teasing_a`,
  `chr_operator_shell_01`, `chr_operator_craps_01` + olmayanlar:
  `chr_customer_gambler_sit_01`, `chr_customer_whale_sit_01`,
  `chr_customer_tourist_sit_01`, `map_pin_venue_a`, `map_pin_locked_a`.
- **Blender render kalıntıları (5)** — `90e9299` Entegrasyon 2'de kılavuz render'lar
  placeholder yerine kopyalanmış; sonradan P-teslimi üstüne yazılmayanlar:
  `itm_bar_counter_palace_a` (P5_followup), `itm_sofa_set_coffeehouse_a`,
  `itm_sofa_set_neonclub_a`, `itm_sofa_set_palace_a`, `itm_sofa_set_vegas_a`
  (P3_followup). D-25'e göre Blender render'ı oyuna ait değildir.
- **Yeniden üretim bekleyen gerçekler:** P5_followup (20: bar tezgâhları düz 3×1
  değil U/L, boyalı duvarlar, yüzükler, zeminler…), P3_followup (12: koltuk
  temaları, BGD-006 geometrisi, duvar kadrajı…), P4_followup (6: saat kadranı
  büyütme/merkezleme, avize, kamera, lavabo). Bu dosyalar gerçek ama brief'e
  uymuyor; paketler `references/out/packages/` içinde hazır.

## Bu PR'da bağlananlar

1. **Sokak operatörleri + Necmi:** placeholder boyutundaki (<64 KB) birincil sprite
   yerine mevcut gerçek karakter (Craps → `chr_staff_dealer_02`, Shell →
   `chr_customer_cheat_01`, Necmi → `chr_kara_necmi_portrait_teasing`). P6 teslimi
   gelince aynı adlı dosya büyür ve birincil sprite kendiliğinden geri döner.
2. **Kart arkası:** sokak mini masası, mekân host kartı ve masa görseli artık
   `card_back_ai_a` (840×1200 gerçek) kullanıyor; Kenney 64px yedek.
3. **Tema duvarları:** aktif tema seti (boya + gerekli dekor tamam) mekân arka
   planını `bgd_theme_wall_*` yapar (`VenueBackgroundKeys.GetThemeSpriteKey` +
   `VenueBackgroundView`); set yoksa basamak arka planı aynen sürer.
4. **Kariyer özeti arka planı:** `bg_career_summary` panele bağlandı.
5. **`.meta` Sprite ayarları (18 dosya):** `card_back_ai_a`, 5× `chr_staff_*_02`,
   9× HUD `icon_ai_*_a`, `ui_button_ai_a`, `ui_panel_frame_ai_a/_dark` — QA tur 5
   meta'ları ekledi ama Default texture (textureType 0) ayarındaydı; Sprite +
   9-slice (panel 36 / buton 52) ayarlarına çekildi, dark panel `.meta`'sı
   olmayanlar için yeni eklendi. Aksi hâlde `t:Sprite` araması bu dosyaları
   bulamaz, HUD ikonları/personel varyantları sahneye bağlanamazdı.
6. **Kalabalık yedeği:** varyant sprite'ı eksikse aynı rolün `_01`'i kullanılır.

> Sahne/prefab bağları `SceneBuilder`'dan üretilir: Editor'de
> **House Edge/Build/Rebuild All Scenes** koşulmadan yeni bağlar sahnelere
> yansımaz.

## Tahmin: ekranların yüzde kaçı gerçek?

Dosya bazında 400 PNG'nin 374'ü gerçek teslim/hazır asset (%93,5); oyun içinde
koda bağlı görünen slotlarda oran daha yüksek (placeholder dosyalarının bir
kısmı artık yedeğe düşüyor). Alan bazında en zayıf ekran sokak: arka plan
gerçek ama 4 prop + mini masa zar/fiş/kupa placeholder — ekran alanının kabaca
%70'i gerçek. Mekân, menü, harita, karakter yaratma ekranları %95+ gerçek;
kalan kusurlar (eşya doluluğu, oda yapısı) RP-1'in konusu, görsel eksikliği değil.

## İstenmemiş eksikler için kısa prompt önerisi

Paketlerde olmayan tek envanter maddesi **gerçek stil sayfası** (`style_sheet_v01`
hâlâ STR/STY plakalı placeholder; üretim referansı olarak kullanılıyor):
STYLE BLOCK v3 + "Subject: one clean style sheet on the grey background,
four unlabeled panels: (1) full-body chibi placeholder boss in dark vest and
shirt, (2) head-and-shoulders portrait of the same character, (3) miniature
isometric cutaway back-room interior with cream walls, warm yellow hanging
bulbs and a wooden floor, empty of people and furniture, (4) four flat
unlabeled color swatch blocks in cold street blue-grey, warm bulb yellow,
purple neon and casino gold-red. Same proportions, outline weight and flat
shading in every panel. No text, numbers, letters, logos or watermark."

Diğerleri pakette tanımlı: gazete şeffaf sürümü RP-ART `ART-UI-09`
(Subject: "the exact same newspaper page artwork, transparent RGBA background,
no grey backing"), kart ön yüzleri RP-ART `ART-CRD-01` (Kenney 64px yerine
512px Nano set veya bilinçli kabul). Bunlar bu PR'ın kapsamı dışında; RP-ART
paketine işlenmeli.
