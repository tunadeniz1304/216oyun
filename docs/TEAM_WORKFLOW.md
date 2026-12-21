# Ekip çalışma rehberi (1 sayfa)

Kurallar `AGENTS.md` içindeki "Ekip çalışma kuralları (issue tabanlı)" bölümündedir; bu sayfa başlangıç özetidir. Her iş bir GitHub issue'sudur ve Claude Code ile yapılır.

## Kurulum (bir kez)

1. Repoyu klonla, repo klasöründe: `git config core.hooksPath .githooks` (main'e push'u engeller).
2. GitHub CLI: `winget install GitHub.cli`, sonra `gh auth login`.
3. Claude Code'u kur ve repo klasöründe aç. Varsayılan model Sonnet'tir (`.claude/settings.json`); değiştirme.

## Akış

1. **Issue seç:** Sana atanmış ve bağımlılığı kapanmış bir issue al. `needs-unity` / `scene-lock` etiketlerine bak (AGENTS.md).
2. **Üzerine al:** `gh issue edit <no> --add-assignee @me` (zaten atanmışsa atla), issue'ya "başladım" yaz.
3. **Dal aç (main'den):** `git fetch origin && git switch -c issue-<no>-<kisa-ad> origin/main`.
4. **Claude'a hazır promptu ver** (aşağıda). Yeni oturum aç; önceki oturumu sürdürme.
5. **Test et:** Issue'daki kabul kriterindeki komutları kendin çalıştır; sonucu not et.
6. **Push et:** `git push -u origin issue-<no>-<kisa-ad>` (main'e push yasak, hook reddeder).
7. **PR aç, merge ETME:** `gh pr create --fill` ve şablonu doldur (`Closes #<no>`). Issue'ya 4 satırlık rapor yaz: dal/PR, değişen dosyalar, test sonucu, açık kalanlar. Merge'ü yalnız `berkekus`, `tunadeniz1304` ya da `ahmetkrkyn0` yapar.

### Hazır prompt

> GitHub issue #<no>'yu yap. Önce issue gövdesini ve AGENTS.md'yi oku, yalnız kapsamdaki dosyalara dokun, bitince 4 satırlık rapor ver.

Claude issue gövdesini `gh issue view <no>` ile okuyabilir. Kapsam dışı bir ihtiyaç çıkarsa durup bildirmesini iste; genişletmesine izin verme.

## Model

- Varsayılan **Sonnet**: `model:sonnet` etiketli kodlama işleri.
- **`model:opus`** etiketli analiz/plan/tasarım kararı işleri: promptun başına "planner ajanıyla yap" ekle (`.claude/agents/planner.md`; yalnız `docs/` altına yazar, kod yazmaz).
- Etiket `model:sonnet` iken Opus'a geçme (limit israfı).

## Commit kimliği ve atıf

Commit yazarı kendi GitHub kimliğiniz olmalı (`git config user.name` / `user.email`; noreply e-postası: `<id>+<kullanıcı>@users.noreply.github.com`). Atıf satırları `.claude/settings.json` ile kapalıdır; yine de commit'te Claude/AI satırı görürseniz silin. PR açıklamasına `Closes #<issue>` yazın.

## Birleştirme sırası

Kural dosyalarının bulunduğu `docs/team-rules` dalı **ilk birleştirilecek dal**dır. Ondan önce yeni issue çalışması başlatma (kurallar main'de olmalı). Kapı bekleyen işlere dalda erken başlanabilir; birleştirme modülün insan kapısından sonra yapılır.

## Main koruması (Tuna'nın yapacağı repo ayarları)

GitHub repo, Settings, Branches (ya da Rules, Rulesets), `main` için:

- "Require a pull request before merging" açık.
- "Restrict pushes" / bypass listesi yalnız sahipler (`berkekus`, `tunadeniz1304`).
- Force push ve dal silme kapalı.

Özel repoda bu ayar ücretli plan gerektirebilir; o durumda `.githooks/pre-push` hook'u ve AGENTS.md kuralı geçerli kalır. Sahiplerin birleştirme push'u için hook kaçışı: `HE_ALLOW_MAIN_PUSH=1 git push` (yalnız `berkekus` ve `tunadeniz1304`).
