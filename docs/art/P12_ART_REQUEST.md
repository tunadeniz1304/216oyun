# P12 — Ek Sanat İstek Paketi (P11 Dışı Ekler)

> Tarih: 17 Aralık 2026 · Yalnız sanat istek paketi dokümanı; kod/asset entegrasyonu yapılmadı.
> Dağıtım paketi (staging): `references/out/packages/P12_paket/` (`OKUBENI.txt` + `P12_extras/{README.txt, prompts.txt, refs/}`)
> Zip: `references/out/packages/P12_teslim_paketi.zip` + masaüstü kopyası `C:\Users\tuna9\Desktop\P12_teslim_paketi.zip` (gitignore'lu, commit edilmez).
> Teslim adı: `P12_extras_teslim.zip` (35 istek / 35 dosya; dosya adları `prompts.txt` ile birebir).

## Kapsam

`docs/qa/VISUAL_AUDIT_2026-12-17.md` (V06, V09, V30, V37, V38, V41, V43, V47, V48, V49, V53, V60; WP-5, WP-10, WP-14, WP-15, WP-16, WP-17, WP-18, WP-20, WP-23, WP-24, WP-25) kapsamında **P11 dışında kalan** ek sanat ihtiyaçları. Görsel yön: P10 batch1 + r17/ahmet ekran dili. Toplam **35 istek / 35 dosya** (7 öncelik grubu; sayfa içi 64 ayrı öğe/kare). Her istekte ID (`ART-P12-01…35`), dosya adı, oran/boyut/şeffaflık, hedef ekran/WP, referanslar, kompozisyon/güvenli alan, stil notu, ana + yedek İngilizce Nano Banana 3 promptu, negatif unsurlar ve QC kabul kriteri vardır.

## P10 / P11'den farkı

- **P10'da üretilen 12 görsel tekrar istenmez:** 4 sokak köşesi, `casino_shell_bg`, 4 mini-game amblemi, `mg_marquee_panel_frame`, `report_stamp_loss`, `report_decor_frame` (refs/ içinde referans).
- **P11A/B/C kapsamı tekrar istenmez:** rulet çarkı/top/pointer/masa, J–Q–K kart yüzleri + kart arkası, slot kabini + semboller, barbut zarları/tepsisi, ortak kazanç/kayıp VFX'i, opsiyonel mini-game arka planları; rapor ikon seti (8), madalya/yıldız/rozet, fiş/banknot/altın yığını, harita pinleri, sokak tabelaları/prop/decal'ları; gazete boş şablonları, ara sahne 2/3–3/3, gece mekânı guest/dealer poz seti, bar/podyum dekoru.
- **P10'da kota (HTTP 429) nedeniyle üretilemeyen 4 rapor görseli bu paketin 1. önceliğidir:** `report_stamp_profit` + `necmi_emotion_pleased/neutral/angry`; P10 manifestindeki hedef ad, oran, düz `#E6E6E6` zemin ve promptlar aynen korunur. Mevcut `chr_kara_necmi_portrait_*` dosyalarıyla ad çakışması yoktur.
- P11 paketi (`references/out/packages/P11_paket/`, `P11_teslim_paketi.zip`) ve `docs/ART_REQUESTS.md` dosyalarına dokunulmamıştır; bu doküman ayrıdır.

## İstek grupları (öncelik sırası)

| # | Grup | ID aralığı | Dosya | Hedef / WP | Dosya adları |
|---|---|---|---|---|---|
| 1 | P10 eksik rapor görselleri | ART-P12-01…04 | 4 | WP-14; V30, V31 | `report_stamp_profit.jpg` (keyed `.png`), `necmi_emotion_pleased.jpg`, `necmi_emotion_neutral.jpg`, `necmi_emotion_angry.jpg` (keyed `.png`) |
| 2 | Ana menü + karakter ekranı | ART-P12-05…12 | 8 | WP-15, WP-23; V37, V38, V41 | `bgd_menu_main_balanced_a.png`, `bgd_char_backstage_a.png`, `ui_char_podium_lit_a.png`, `ui_char_panel_paper_a.png`, `ui_char_panel_card_a.png`, `ui_icon_origin_dock_rat_a.png`, `ui_icon_origin_ex_bookkeeper_a.png`, `ui_icon_origin_street_hustler_a.png` |
| 3 | Shell kupa altı | ART-P12-13…15 | 3 | WP-5; V60 | `ui_shell_pearl_a.png`, `ui_shell_cup_empty_a.png`, `ui_shell_cup_fx_sheet_a.png` (3×2 = 6 kare) |
| 4 | Personel | ART-P12-16…19 | 4 | WP-17, WP-24; V47, V48, V51 | `ui_staff_role_icons_sheet_a.png` (5×2 = 10 rol), `ui_staff_trait_icons_sheet_a.png` (3×2 = 6 trait), `ui_staff_stat_icons_sheet_a.png` (2×2 = 4 stat), `ui_staff_assign_card_bg_a.png` |
| 5 | Tema kartları (PLAN v3 Theme) | ART-P12-20…22 | 3 | WP-20; V09 | `ui_plan_theme_card_coffeehouse_a.png` (Tier 1), `ui_plan_theme_card_neonclub_a.png` (Tier 2), `ui_plan_theme_card_palace_a.png` (Tier 3) |
| 6 | Karar kartı | ART-P12-23…24 | 2 | WP-25; V53 | `ui_decision_card_paper_a.png` (9-slice 64,64,64,64), `ui_decision_effect_icons_sheet_a.png` (3×2 = 6 ikon) |
| 7 | Küçük ekstralar | ART-P12-25…35 | 11 | WP-10, WP-16, WP-18; V06, V43, V49 | 3 ayar thumbnail'ı (`ui_settings_res_low/med/high_a.png`), 3 VFX sayfası (`fx_venue_betslip/coin/light_pulse_sheet_a.png`), 2 reaksiyon sayfası (`chr_guest_p12_react_sheet_a.png`, `chr_staff_p12_dealer_react_sheet_a.png`), 3 gazete fotoğrafı (`ui_newspaper_photo_raid/rival/harbor_a.png`) |

## Kod anahtarları ve metin kuralı

- Kodda doğrulanan mevcut anahtarlar: origin'ler `origin_dock_rat` (eyeball), `origin_ex_bookkeeper` (bank), `origin_street_hustler` (poker-hand); roller `StaffRoleKind` (Dealer, Security, Waiter, Bartender, Technician, Cleaner, Doorman, Accountant, Manager, Artist); trait'ler `StaffTrait` (Honest, LightFingers, Informant, Bruiser, Eager, Lazy; Unknown kod tarafında kilit ikonuyla); stat'lar Skill, Loyalty, Morale, Fatigue; temalar Coffeehouse (Tier 1), Neon Club (Tier 2), Palace Luxury (Tier 3) — Retro Las Vegas ayrı tema olup bu 3'lü kapsamda değildir.
- Yeni adlar mevcut asset anahtarlarıyla çakışmaz (`ui_*`, `fx_*`, `bgd_*`, `chr_*_p12_*`, `report_stamp_profit`, `necmi_emotion_*`).
- **Metin kuralı:** Yalnız `report_stamp_profit` içindeki tek kelime `PROFIT` izinlidir (P10 sözleşmesi). Diğer tüm görsellerde yazı/harf/rakam/`$`/logo/watermark yoktur; tabela, kart, fiş, gazete, plaka yüzeyleri boş bırakılır, yazılar oyun kodu/TMP katmanından gelir.
- `process_delivery.py` için `P12_MANIFEST` teslimde eklenecektir (öneri: `bgd_*` → `full_scene`; `ui_*` → `ui`; `fx_*_sheet_a` / `chr_*_sheet_a` → `ui` sheet; `report_stamp_profit` / `necmi_emotion_*` → P10 sözleşmesi keying + portrait). Mevcut `.meta` dosyalarına dokunulmaz.

## Paket içeriği

- `references/out/packages/P12_paket/OKUBENI.txt` — kök kullanım notu (teslim adı, öncelik, P10/P11 ilişkisi).
- `references/out/packages/P12_paket/P12_extras/README.txt` — Türkçe UTF-8 kurallar, öncelik listesi, QC özeti.
- `references/out/packages/P12_paket/P12_extras/prompts.txt` — 35 blok; Türkçe başlık/özet + ana ve yedek İngilizce prompt + negatif + QC.
- `references/out/packages/P12_paket/P12_extras/refs/` — 59 optimize referans (r17/ahmet ekran kareleri, P10 batch1 görselleri, mevcut sprite/ikon/portre/duvar görselleri, `style_sheet_v01.jpg`; Pillow JPEG q82 / PNG optimize).
- Zip boyutu ~4.3 MB (≤25 MB sınırı); `references/out/` gitignore'lu olduğundan paket/zip commit edilmez.
