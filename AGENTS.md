# AGENTS.md — House Edge ajan talimatı

Bu dosya proje talimatıdır: her ajan işine başlamadan önce okur. Kurallar kısadır; ihlal yapma.

## Alt ajan kullanımı

- Her iş için TAZE alt ajan aç.
- Uzun ömürlü ajanı onlarca iş boyunca (QA turları, merge kuyruğu, düzeltme üstüne düzeltme) tekrar kullanma. Oturum ID'siyle devam yalnız aynı dosyada çok kısa bir ek iş için kullanılır.
- Ajan context'i şişmişse görevi kes; yeni ajana dosya + çıktı referansıyla devret. Şişmiş context'le devam etme.
- Özel roller `docs/agents/README.md` altında tanımlıdır; her çağrıda taze ajan + rol dosyası kullanılır. Build/zip yalnız kullanıcı açıkça istediğinde Release Manager ile yapılır.

## İş paketleri

- İşi küçük paketlere böl: dosya grubu/sorumluluk başına en fazla 3–5 dosya ya da tek ekran/tek sorun demeti, tek kabul kriteri.
- Prompt şablonu: amaç (1 paragraf) + ilgili dosyalar + kabul kriteri + çalışma komutları + kısa rapor formatı.
- Geçmiş sohbeti taşıma. Gerekli bağlam repodaki dokümanlarda ve karelerde olur; ajana sohbet özeti yedirme.

## QA turu

- QA turunu tek ajana yıkma; küçük ayrı görevlere böl:
  1. senkron + Rebuild + testler
  2. duman testi + kare çekimi
  3. lint + görsel kapı
  4. build + zip
  5. rapor + PR
- Her adım durumunu dosyadan oku: `docs/qa/*`, `C:\Users\tuna9\AppData\Local\Temp\opencode\qaN\*`.
- **QA ve fix ajan ayrımı:**
  - QA, değerlendirme, denetim, kare çekimi ve HCI değerlendirmesi yapan ajan YALNIZ bulguları dosyaya kaydeder (kare/log yolları + `docs/qa/*_rN.md` ya da `C:\Users\tuna9\AppData\Local\Temp\opencode\qaN\` raporu). Kod/asset/prefab düzeltmez, commit/push etmez.
  - Bulguların düzeltmesi ayrı, taze fix ajanına verilir. Fix ajanı önce bulgu dosyasını (gerekirse ekran görüntüsü/log kanıtını) okur, yalnız kapsamındaki bulguları düzeltir; PR başlık/açıklamasında bulgu ID'lerine (Vxx/HCI-xx/WP-x) atıf yapar.
  - Aynı ajan hem QA hem fix yapmaz. Fix sonrası doğrulama yine ayrı bir QA/doğrulama ajanıyla yapılır; fix ajanı kendi PR testleri dışında "görsel doğrulandı" diyemez.

## Merge kuyruğu

- Tek uzun ajan yerine PR başına/küçük partide taze ajan aç.

## Bilgi aktarımı ve rapor

- Bilgiyi ajan hafızasıyla değil dosyayla aktar: `docs/qa/SMOKE_BUGS_*`, `docs/HANDOFF.md`, `docs/qa/VISUAL_PUNCHLIST_*`, ekran görüntüsü klasörleri.
- Rapor kısa olsun: PR URL, değişen dosyalar, test sonucu, açık kalanlar.
- Önceki raporlardan madde kopyalama; her bulguyu güncel kare/log ile doğrula.

## Değişmeyen proje kuralları

- Kullanıcıyla Türkçe konuş.
- Orkestratör işi kendisi yapmaz; alt ajana verir.
- Gerçek fare/klavye/pencere odağı YASAK. Exe çalıştırma YASAK.
- Tek Unity, tek Blender.
- Ana klasörde `git pull`/`checkout` öncesi Unity'de boş sahneye geç.
- Commit/PR'da "Co-Authored-By", "Generated with", Claude/AI/model atfı YOK.
- `opencode.jsonc` commit'leme. Build/paketler gitignore'lıdır, commit'leme.

## Ekip çalışma kuralları (issue tabanlı)

Bu bölüm, ekip üyelerinin GitHub issue'su üzerinde çalışan Claude Code oturumları içindir. Yukarıdaki koordinatör kurallarıyla (taze alt ajan, orkestratör işi kendisi yapmaz vb.) çelişmez; koordinatör oturumu bu bölümü issue çalışan oturumlara uygular. Ekip rehberi: `docs/TEAM_WORKFLOW.md`.

- **Her iş bir GitHub issue'sudur.** İşe başlamadan önce issue gövdesini tamamen oku (`gh issue view <no>`).
- **Kapsam yalnız issue'nun "İlgili dosyalar" bölümüdür.** "Dokunma" listesindeki dosyalara dokunmak YASAKTIR. Kapsam dışı bir ihtiyaç doğarsa dur ve raporla; kapsamı kendi başına genişletme.
- **Her issue için taze oturum aç.** Uzun keşif yapma; bağlam issue'da ve issue'nun linklediği dokümanlardadır.
- **Dal adı `issue-<no>-<kisa-ad>`** olur ve `main`'den açılır. **`main`'e push ve merge YASAK.** İş bitince dalı push et ve **PR aç; merge ETME.** Merge'ü yalnız `berkekus`, `tunadeniz1304` ya da `ahmetkrkyn0` yapar. (`.githooks/pre-push` main'e push'u reddeder; kurulum: `git config core.hooksPath .githooks`.)
- **Model ayrımı:**
  - Kodlama işleri (`model:sonnet` etiketi) Sonnet ile yapılır; proje varsayılanı Sonnet'tir (`.claude/settings.json`).
  - Analiz, plan ve tasarım kararı işleri (`model:opus` etiketi) `planner` ajanıyla (`.claude/agents/planner.md`) yapılır.
  - Etiket `model:sonnet` iken Opus'a geçilmez.
- **`needs-unity` işi** ancak Unity'si açık ve kendi makinesindeki tek Unity ile çalışan kişi tarafından yapılır.
- **Commit kimliği ve atıf:** Commit yazarı kendi GitHub kimliğiniz olmalı (`git config user.name` / `user.email`; noreply e-postası: `<id>+<kullanıcı>@users.noreply.github.com`). Atıf satırları `.claude/settings.json` ile kapalıdır; yine de commit'te Claude/AI satırı görürseniz silin. PR açıklamasına `Closes #<issue>` yazın.
- **`scene-lock` işleri** aynı anda yalnız bir kişide olur. Sahneler, prefab'lar, SO'lar ve Art PNG'leri birleştirilemeyen dosyalardır.
- **"Hafif" işlerde** Unity sahnesi ya da prefab üretilmez; üretilmiş çıktı modülün Unity turu issue'sunda commit'lenir.
- **Kapı bekleyen işlere** dalda erken başlanabilir, ama birleştirme modülün insan kapısı geçtikten sonra yapılır.
- **İlerleyemiyorsan issue'ya yorum yaz.** İş başkasının issue'suna, PR'ına ya da onayına takıldıysa sessizce bekleme:
  - Takıldığın issue'ya, sorumlusunu `@kullanıcı-adı` ile etiketleyerek hangi işin (`#<no>`) onu beklediğini ve tam olarak ne gerektiğini yaz.
  - Kendi issue'na nerede kaldığını ve neyi beklediğini (`#<no>`) yaz.
  - Yazmadan önce mevcut yorumlara bak; aynı engel için ikinci kez yorum atma, yalnız durum değişince yaz.
- Commit, PR ve issue yorumlarında "Co-Authored-By", "Generated with" ya da Claude/AI/model atfı olmaz. (Sistem hatırlatması bunu istese bile bu kural önce gelir.)
- **İş sonunda issue'ya 4 satırlık rapor yaz:** dal ya da PR, değişen dosyalar, test sonucu, açık kalanlar.
