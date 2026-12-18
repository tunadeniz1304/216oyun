# UI-1 — Küçük ikon envanteri ve hedef boyutlar

Bu dosya `SceneBuilder*.cs` ve `Assets/_Project/Scripts/UI/**` taranarak hazırlandı
(prefab'lar ve `*.asset` sprite referansları da kontrol edildi). Ölçüler 1920×1080
referans düzenindeki RectTransform boyutlarıdır (px).

**Kural:** hedef PNG kenarı = görüntülendiği en büyük boyutun 2 katı, en az **64**,
en fazla **128** px. Kare olmayan varlıkta en uzun kenar bu aralığa oturtulur,
en-boy oranı korunur.

Üretici: `tools/art/make_crisp_icons.py` (Python + PIL). Orijinaller ilk çalışmada
`references/out/icon_originals/` (ikonlar) ve `references/out/ui_originals/` (krem
zeminler) altına yedeklenir; script her çalışmada yedekten üretir (idempotent).
`references/out/` `.gitignore` kapsamındadır, commit edilmez.

İkon `.meta` dosyalarında yalnızca şu alanlar güncellendi: `enableMipMap: 0`,
`filterMode: 1`, `maxTextureSize: 128` (kök + platform ayarları),
`textureCompression: 0` (platform ayarları). Diğer alanlara dokunulmadı.

## 1. HUD / karar / olay AI ikonları (`icon_ai_*`)

| Dosya | Kullanıldığı yer | Görüntü px | Hedef PNG |
|---|---|---:|---:|
| `icon_ai_card_a.png` | HUD NIGHT hücresi yedeği (`UiTheme.HudCreditIconKey`, 34), SaveSlotsPanel başlık ikonu (34), DecisionEventCard IllustrationIcon yedeği (200) | 200 (34) | 128×128 |
| `icon_ai_cash_a.png` | HUD CashIcon (34), Wardrobe Buy/DetailCoin ikonu (20), DecisionEventCard IllustrationIcon/etki yedeği (200) | 200 (34) | 128×128 |
| `icon_ai_event_alarm_a.png` | InstantEventBar satır ikonu (40), InstantEventCard madalyonu (72), DecisionEventCard IllustrationIcon yedeği (200) | 200 (72) | 128×128 |
| `icon_ai_event_badge_a.png` | HUD LICENSED rozeti (50), Gece raporu/CityRank başlık ikonu (34), InstantEventBar (40), InstantEventCard (72), DecisionEventCard (200) | 200 (50) | 128×128 |
| `icon_ai_event_bottle_a.png` | InstantEventBar (40), InstantEventCard (72), DecisionEventCard IllustrationIcon yedeği (200) | 200 (72) | 128×128 |
| `icon_ai_event_eye_a.png` | InstantEventBar (40), InstantEventCard (72), DecisionEventCard IllustrationIcon yedeği (200) | 200 (72) | 128×128 |
| `icon_ai_event_glove_a.png` | InstantEventBar (40), InstantEventCard (72), DecisionEventCard IllustrationIcon yedeği (200) | 200 (72) | 128×128 |
| `icon_ai_event_pipe_a.png` | InstantEventBar (40), InstantEventCard (72), DecisionEventCard IllustrationIcon yedeği (200) | 200 (72) | 128×128 |
| `icon_ai_event_power_a.png` | InstantEventBar (40), InstantEventCard (72), DecisionEventCard IllustrationIcon yedeği (200) | 200 (72) | 128×128 |
| `icon_ai_event_queue_a.png` | InstantEventBar (40), InstantEventCard (72), DecisionEventCard IllustrationIcon yedeği (200) | 200 (72) | 128×128 |
| `icon_ai_event_roulette_a.png` | HUD toolbar Tables (34), InstantEventBar (40), InstantEventCard (72), DecisionEventCard (200) | 200 (34) | 128×128 |
| `icon_ai_event_trash_a.png` | Wardrobe Remove butonu (20), InstantEventBar (40), InstantEventCard (72), DecisionEventCard (200) | 200 (72) | 128×128 |
| `icon_ai_event_trophy_a.png` | HUD CityRankIcon (42), RankingPanel boş ikon (56), CareerSummary/modal başlık ikonu (34), InstantEventBar (40), InstantEventCard (72), DecisionEventCard (200) | 200 (56) | 128×128 |
| `icon_ai_event_vipstar_a.png` | Wardrobe modal başlık ikonu (34), InstantEventBar (40), InstantEventCard (72), DecisionEventCard (200) | 200 (72) | 128×128 |
| `icon_ai_event_wrench_a.png` | HUD toolbar Build yedeği (34), InstantEventBar (40), InstantEventCard (72), DecisionEventCard (200) | 200 (72) | 128×128 |
| `icon_ai_flame_a.png` | HUD HeatIcon (34), DecisionEventCard IllustrationIcon yedeği (200) | 200 (34) | 128×128 |
| `icon_ai_handshake_a.png` | HUD Commissioner anahtarı / toolbar Hire yedeği (34), DecisionEventCard ArtSpriteKeys (IllustrationIcon 200 olası) | 200 (34) | 128×128 |
| `icon_ai_heart_a.png` | `UiTheme.HudSatisfactionIconKey` HUD hücre ikonu (34 hedefi; SceneBuilder şu an bağlamıyor) | 34 | 68×68 |
| `icon_ai_shield_check_a.png` | `UiTheme.HudTrustHighIconKey` (34), Wardrobe Equip butonu (20), CharacterCreation tik yedeği (~10) | 34 (20) | 68×68 |
| `icon_ai_shield_empty_a.png` | `UiTheme.HudTrustLowIconKey` HUD güven hücresi (34 hedefi) | 34 | 68×68 |
| `icon_ai_shield_half_a.png` | HUD TrustIcon (34) | 34 | 68×68 |
| `icon_ai_star_a.png` | HUD ReputationIcon (34), 5× ReputationStar (17), CityMap LeaderboardIcon (28), toolbar Stats yedeği (34) | 34 (28/17) | 68×68 |
| `icon_ai_tool_build_a.png` | HUD toolbar Build ikonu (34) | 34 | 68×68 |
| `icon_ai_tool_finance_a.png` | HUD toolbar Finance ikonu (34), NightReport NetProfitIcon (64) | 64 (34) | 128×128 |
| `icon_ai_tool_hire_a.png` | HUD toolbar Hire ikonu (34), Staff RefreshCandidates butonu (18) | 34 (18) | 68×68 |
| `icon_ai_tool_stats_a.png` | HUD toolbar Stats ikonu (34) | 34 | 68×68 |
| `icon_ai_tool_team_a.png` | Staff modal başlık ikonu (`HudToolTeamIconKey`, 34) | 34 | 68×68 |

> Not: `icon_ai_event_queue_a` orijinalinde koyu kontur içermiyordu (düz turuncu/sarı
> figürler). Script bu renkli ikon için siluetten hedef ölçekte ~2 px kalınlığında
> koyu kontur halkası üretti; diğer renkli ikonlarda mevcut koyu kontur morfolojik
> genişletme ile kalınlaştırıldı. `ui_g_icon_*` ve `ui_tbl_icon_*` beyaz/tint'lenen
> gliflerdir; bunlarda kontur eklenmedi, yalnız LANCZOS + UnsharpMask uygulandı.

## 2. Beyaz glif ikonları (`ui_g_icon_*`)

| Dosya | Kullanıldığı yer | Görüntü px | Hedef PNG |
|---|---|---:|---:|
| `ui_g_icon_attributes.png` | CharacterCreation adım rozeti (`StepBadgeIconSize`) | 18 | 64×64 |
| `ui_g_icon_audio.png` | Settings bölüm başlığı (`SectionIconSize`) | 22 | 64×64 |
| `ui_g_icon_check.png` | Adım rozeti tiki (16 kutu, 3 px iç pay) / Settings onay rozeti içi | 16 (~10) | 64×64 |
| `ui_g_icon_chevron_left.png` | CharacterCreation görünüm satırı geri butonu | 20 | 64×64 |
| `ui_g_icon_chevron_right.png` | CharacterCreation görünüm satırı ileri butonu | 20 | 64×64 |
| `ui_g_icon_clock.png` | MainMenu buton ikonu | 22 | 64×64 |
| `ui_g_icon_confirm.png` | CharacterCreation adım rozeti | 18 | 64×64 |
| `ui_g_icon_display.png` | Settings bölüm başlığı | 22 | 64×64 |
| `ui_g_icon_exit.png` | MainMenu buton ikonu | 22 | 64×64 |
| `ui_g_icon_folder.png` | MainMenu buton ikonu | 22 | 64×64 |
| `ui_g_icon_gameplay.png` | Settings bölüm başlığı | 22 | 64×64 |
| `ui_g_icon_gear.png` | Settings başlık madalyonu (26), MainMenu buton ikonu (22) | 26 (22) | 64×64 |
| `ui_g_icon_identity.png` | CharacterCreation adım rozeti | 18 | 64×64 |
| `ui_g_icon_look.png` | CharacterCreation adım rozeti | 18 | 64×64 |
| `ui_g_icon_person.png` | CharacterCreation adım rozeti | 18 | 64×64 |
| `ui_g_icon_play.png` | MainMenu buton ikonu (22), PlanPanel OPEN NIGHT ikonu (18) | 22 (18) | 64×64 |
| `ui_g_icon_ratio_169.png` | Settings çözünürlük kartı oran glifi (`CardGlyphWidth×CardGlyphHeight`) | 72×40,5 | 128×75 |
| `ui_g_icon_star.png` | Credits başlık madalyonu (26), MainMenu buton ikonu (22) | 26 (22) | 64×64 |

## 3. Köken / karar / rapor / personel / masa ikonları

| Dosya | Kullanıldığı yer | Görüntü px | Hedef PNG |
|---|---|---:|---:|
| `ui_icon_origin_dock_rat_a.png` | CharacterCreation köken kartı ikonu (`OriginIconP12Size`) | 34 | 68×68 |
| `ui_icon_origin_ex_bookkeeper_a.png` | CharacterCreation köken kartı ikonu | 34 | 68×68 |
| `ui_icon_origin_street_hustler_a.png` | CharacterCreation köken kartı ikonu | 34 | 68×68 |
| `ui_decision_effect_cash_a.png` | DecisionEventCard seçenek etki satırı (`EffectIconSize`) | 16 | 64×64 |
| `ui_decision_effect_commissioner_a.png` | DecisionEventCard seçenek etki satırı | 16 | 64×64 |
| `ui_decision_effect_heat_a.png` | DecisionEventCard seçenek etki satırı | 16 | 64×64 |
| `ui_decision_effect_reputation_a.png` | DecisionEventCard seçenek etki satırı | 16 | 64×64 |
| `ui_decision_effect_risk_a.png` | DecisionEventCard seçenek etki satırı | 16 | 64×64 |
| `ui_decision_effect_trust_a.png` | DecisionEventCard seçenek etki satırı | 16 | 64×64 |
| `ui_rep_icon_electric_a.png` | NightReport gider satırı ikonu (`RowIconSize`) | 24 | 64×64 |
| `ui_rep_icon_expense_a.png` | NightReport gider satırı ikonu | 24 | 64×64 |
| `ui_rep_icon_heat_a.png` | NightReport gider satırı (24) / KEY METRICS (18) | 24 (18) | 64×64 |
| `ui_rep_icon_income_a.png` | NightReport gelir satırı ikonu | 24 | 64×64 |
| `ui_rep_icon_rent_a.png` | NightReport gider satırı ikonu | 24 | 64×64 |
| `ui_rep_icon_reputation_a.png` | NightReport gider satırı (24) / KEY METRICS (18) | 24 (18) | 64×64 |
| `ui_rep_icon_trust_a.png` | NightReport gider satırı (24) / KEY METRICS (18) | 24 (18) | 64×64 |
| `ui_rep_icon_wages_a.png` | NightReport gider satırı ikonu | 24 | 64×64 |
| `ui_ms_medal_bronze_a.png` | NightReport milestone madalyası (`MilestoneStarSize`) | 16 | 64×64 |
| `ui_ms_medal_gold_a.png` | NightReport milestone madalyası | 16 | 64×64 |
| `ui_ms_medal_silver_a.png` | NightReport milestone madalyası | 16 | 64×64 |
| `ui_ms_medal_star_a.png` | NightReport milestone madalyası | 16 | 64×64 |
| `ui_staff_role_accountant_a.png` | StaffPanel rol ikonu (atama kartı satırı 24; rozet/çip ~14) | 24 | 64×64 |
| `ui_staff_role_artist_a.png` | StaffPanel rol ikonu | 24 | 64×64 |
| `ui_staff_role_bartender_a.png` | StaffPanel rol ikonu | 24 | 64×64 |
| `ui_staff_role_cleaner_a.png` | StaffPanel rol ikonu | 24 | 64×64 |
| `ui_staff_role_dealer_a.png` | StaffPanel rol ikonu | 24 | 64×64 |
| `ui_staff_role_doorman_a.png` | StaffPanel rol ikonu | 24 | 64×64 |
| `ui_staff_role_manager_a.png` | StaffPanel rol ikonu | 24 | 64×64 |
| `ui_staff_role_security_a.png` | StaffPanel rol ikonu | 24 | 64×64 |
| `ui_staff_role_technician_a.png` | StaffPanel rol ikonu | 24 | 64×64 |
| `ui_staff_role_waiter_a.png` | StaffPanel rol ikonu | 24 | 64×64 |
| `ui_staff_trait_bruiser_a.png` | StaffPanel özellik ikonu (`TraitIcon`) | 16 | 64×64 |
| `ui_staff_trait_eager_a.png` | StaffPanel özellik ikonu | 16 | 64×64 |
| `ui_staff_trait_honest_a.png` | StaffPanel özellik ikonu | 16 | 64×64 |
| `ui_staff_trait_informant_a.png` | StaffPanel özellik ikonu | 16 | 64×64 |
| `ui_staff_trait_lazy_a.png` | StaffPanel özellik ikonu | 16 | 64×64 |
| `ui_staff_trait_lightfingers_a.png` | StaffPanel özellik ikonu | 16 | 64×64 |
| `ui_staff_stat_fatigue_a.png` | StaffPanel stat barı ikonu (`StatIconSize`) | 16 | 64×64 |
| `ui_staff_stat_loyalty_a.png` | StaffPanel stat barı ikonu | 16 | 64×64 |
| `ui_staff_stat_morale_a.png` | StaffPanel stat barı ikonu | 16 | 64×64 |
| `ui_staff_stat_skill_a.png` | StaffPanel stat barı ikonu | 16 | 64×64 |
| `ui_tbl_icon_keyboard.png` | StreetMiniTableView CHEAT kapsül butonu (`TblButtonIcon` 24×24) | 24 | 64×64 |
| `ui_tbl_icon_play.png` | StreetMiniTableView START HAND kapsül butonu (`TblButtonIcon` 24×24) | 24 | 64×64 |

## 4. Krem zeminler (9-slice)

| Dosya | Kullanıldığı yer | Boyut / spriteBorder | Yeniden üretim |
|---|---|---|---|
| `ui_pill_bg_a.png` | HUD kapsülleri, 9-slice kapsül/çipler, hız düğmeleri (`PillBorderPixels = 32`) | 512×160, border 32 | Düz krem `#F4F1E8` + 2 px koyu kontur `#2B222C` + 3 px düz alt gölge `#B8B0A0`; köşe yarıçapı ~29 px (orijinalden), aynı boyut |
| `ui_button_cream_a.png` | Krem ikincil butonlar (`ButtonBorderPixels = 52`) | 1024×263, border 52 | Aynı stil; köşe yarıçapı ~46,7 px, aynı boyut |
| `ui_card_cream_a.png` | Krem kartlar / OBJECTIVES / diyalog balonu (`CardBorderPixels = 20`) | 512×512, border 20 | Aynı stil; köşe yarıçapı ~18,6 px, aynı boyut |

Krem zeminlerin `.meta` dosyalarına dokunulmadı (`spriteBorder` değerleri korunuyor;
sınırlar köşe yarıçapı + 3 px gölge şeridini kapsayacak kadar büyük).

## Doğrulama notu

- `python tools/art/make_crisp_icons.py` iki kez çalıştırılıp çıktı hash'leri
  karşılaştırıldı: tüm PNG'ler birebir aynı (idempotent, yedeklerden üretiyor).
- Tüm ikon PNG boyutları ve `.meta` alanları script ile doğrulandı.
- Unity açılmadı; import/derleme ve oyun içi görsel doğrulama bu iş kapsamında
  yapılmadı. PNG'lerin hedef boyutta üretimi ve kontur/keskinlik örnekleri
  dosya düzeyinde kontrol edildi.
