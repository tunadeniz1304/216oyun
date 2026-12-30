# Team Evidence — House Edge (SENG216, Milestone 3)

> **Older snapshot.** This list was written on the night of 29 to 30 December 2026. The current status, browser test and limitations are in [ReadMe.txt](../../ReadMe.txt), sections 9 and 10.

Repository: <https://github.com/tunadeniz1304/216oyun>

**Last updated:** 30 December 2026

**Snapshot analysed.** All git figures below are for commit `33736ffec1b0c4cf1a2a932f292a16c75a91e075` ("Merge pull request #1245 from tunadeniz1304/is-1233-son-gece", 29 December 2026), the commit used as the base of the WebGL delivery build (the build adds the WebGL port changes on top of it). During preparation on 29 December 2026 the local `main` ref pointed to `3c214d9e` (23:53 +03), 16 commits ahead of this snapshot, and the live GitHub API also reported `3c214d9e` as the head of main. By 30 December 2026 main had advanced further: `30b94035` is 19 commits ahead of `33736ffe` according to both `git rev-list --count` and the GitHub compare API (the 16-commit figure applies to `3c214d9e`, not to `30b94035`), and local `main` had reached `de20f738` (47 commits ahead). Figures labelled "live GitHub API" were read on 29 December 2026 around 23:56 +03 and are a different, later point in time than the snapshot.

## 1. Verified git statistics (commit `33736ffe`)

Author dates are used throughout. "Non-merge" means a commit with a single parent; "merge" means a commit with two or more parents.

| Member | Git author identities merged | Non-merge commits | Merge commits | Total commits | First commit | Last commit |
| --- | --- | ---: | ---: | ---: | --- | --- |
| Ahmet Karakoyun | `ahmetkrkyn0`, `Ahmet Karakoyun` (emails: `147752769+ahmetkrkyn0@users.noreply.github.com`, `ahmet.karakoyun06@gmail.com`) | 538 | 387 | 925 | 2026-12-15 | 2026-12-29 |
| Berke Kuş | `Berke Kuş`, `İzzettin Berke Kuş` (`izzettinberke@gmail.com`; GitHub PR account `berkekus`) | 421 | 387 | 808 | 2026-12-19 | 2026-12-29 |
| Tuna Deniz | `tunadeniz1304`, `Tuna Deniz` (emails: `tunadeniz1304@gmail.com`, `136923631+tunadeniz1304@users.noreply.github.com`) | 412 | 215 | 627 | 2026-12-14 | 2026-12-29 |
| Berke Önç | `berkeonc1999-rgb` (emails: `344080842+berkeonc1999-rgb@users.noreply.github.com`, `berkeonc1999@gmail.com`) | 257 | 245 | 502 | 2026-12-22 | 2026-12-29 |
| Barış Taylan Ayduğan | `Barış Taylan Ayduğan`, `Barış`, `Baris-Taylan-afk` (emails: `baris@192.168.1.3`, `baris@192.168.1.4`, `baris@192.168.1.6`, `baris@Bars-MacBook-Air-2.local`, `baro.taylan@gmail.com`, `338660973+Baris-Taylan-afk@users.noreply.github.com`) | 159 | 141 | 300 | 2026-12-21 | 2026-12-29 |
| Claude (AI assistant) | `Claude <noreply@anthropic.com>` | 3 | 0 | 3 | 2026-12-21 | 2026-12-21 |
| **Total** | | **1,790** | **1,375** | **3,165** | **2026-12-14** | **2026-12-29** |

**Overall git facts**

- Total commits: **3,165** — **1,375** merge commits and **1,790** non-merge commits.
- Date range (author dates): **14 December 2026 to 29 December 2026**.
- First commit: `22cfd7da` "Unity 6.7 LTS project setup with mcp-unity and OpenCode config" (Tuna Deniz, 14 December 2026, 11:42 +03).
- Last commit in the snapshot: `33736ffe` "Merge pull request #1245 from tunadeniz1304/is-1233-son-gece" (29 December 2026, 23:28 +03).
- The five members account for 1,787 non-merge commits; the three Claude commits bring the non-merge total to 1,790.
- Merge commits by person count **who performed the merge** (normally the reviewer or a branch synchronisation), not pull requests authored. Do not read the merge column as a PR count.
- Of the 1,375 merge commits, **521** have the subject `Merge pull request #N` (521 distinct PR numbers, highest #1245). The other **854** are mostly branch-sync merges: 691 start with `Merge remote-tracking branch`, and others include `Main ile birleştirildi` (12), `Main alındı` (12) and similar messages.

## 2. Identity mapping and AI-authored commits

- Author name and email variants were merged per person using the alias list in the task brief and confirmed by email addresses in git history. The mapping reproduces the per-member table in the previous long version of `docs/DESIGN_SUMMARY.md` (commit `e40b6045`, its §8 "Teamwork") exactly at the commit that introduced it (see section 3), which supports the mapping.
- **Claude commits (3).** These commits carry the git author `Claude <noreply@anthropic.com>` and are not counted under any member:
  - `622bc782` (2026-12-21) — `HE-67: açı şablonları betiği ve 8 şablon PNG'si eklendi`
  - `f009ecf2` (2026-12-21) — `HE-14: README'ye check-only için yalnız itm_*.png notu`
  - `c7db9b82` (2026-12-21) — `HE-14: eşya kataloğundan normalize manifesti çıkaran betik ve testi`
- **Relation to the AI declaration.** `CREDITS.md` ("Use of AI") and the current `docs/DESIGN_SUMMARY.md` §8 ("AI use and credits"; in the previous long version this was §10) state that the team used Claude Code throughout the project, that it wrote much of the code and helped with documents, and that the team chose the design, approved decisions and reviewed the work. The three commits above are the only commits in git history whose author is Claude. Other AI-assisted work committed under member accounts cannot be separated from human-written work using git metadata alone, so member commit counts must not be read as hand-written code volume.

## 3. Reconciliation with the recorded figures in main docs

**Previous long version of the design summary.** The previous, longer version of `docs/DESIGN_SUMMARY.md` (committed as `e40b6045` on 29 December 2026, 20:40 +03; its §8 "Teamwork") records: 534 issues (511 closed), 682 merged pull requests, and 3,119 commits with 1,349 merges. Its member table lists merged PRs and non-merge commits as follows: Ahmet 157 / 534; Berke Kuş 120 / 415; Tuna 270 / 410; Berke Önç 74 / 254; Barış 61 / 154.

Git check at **`e40b6045^`** (the parent of the commit that added that long version):

- Total commits **3,119**, merge commits **1,349**, non-merge commits **1,770** — exact match with that version's §8.
- Non-merge commits per member: Ahmet **534**, Berke Kuş **415**, Tuna **410**, Berke Önç **254**, Barış **154** — exact match with its §8 table. Plus the 3 Claude commits these sum to 1,770. Its §8 table rows sum to 1,767 because they omit the 3 Claude commits, while the stated total (3,119) includes them.
- Therefore those git numbers are accurate for `e40b6045^`, not for the later snapshot `33736ffe`. The issue and PR counts in that version come from repository records and cannot be reconstructed from git history; they are superseded by the current §6 figures below.

**Current two-page design summary (30 December 2026).** The reorganised `docs/DESIGN_SUMMARY.md` reports in §6 ("Task breakdown and progress tracking") the 29 December 2026 snapshot: 547 issues (526 closed), 700 merged PRs, 3,165 commits (1,375 merges), `main` at `33736ffe`; and per-member merged PRs / non-merge commits: Ahmet 158 / 538, Berke Kuş 128 / 421, Tuna 274 / 412, Berke Önç 75 / 257, Barış 65 / 159, plus 3 Claude commits. The git counts match section 1 exactly. The PR and issue counts match the live GitHub API check on 29 December 2026, ~23:56 +03 (703 PRs in total, 700 merged; issues 547 total, 526 closed; merged PRs per author from the API: Tuna 274, Ahmet 158, Berke Kuş (`berkekus`) 128, Berke Önç 75, Barış 65).

Difference between the previous long version's §8 snapshot and this delivery snapshot:

| Metric | Previous long version §8 record (at `e40b6045^`) | Verified at `33736ffe` | Change |
| --- | ---: | ---: | ---: |
| Total commits | 3,119 | 3,165 | +46 |
| Merge commits | 1,349 | 1,375 | +26 |
| Non-merge commits (all) | 1,770 | 1,790 | +20 |
| Ahmet Karakoyun non-merge | 534 | 538 | +4 |
| Berke Kuş non-merge | 415 | 421 | +6 |
| Tuna Deniz non-merge | 410 | 412 | +2 |
| Berke Önç non-merge | 254 | 257 | +3 |
| Barış Taylan Ayduğan non-merge | 154 | 159 | +5 |
| Claude non-merge | 3 | 3 | 0 |
| Merged PRs — previous record | 682 | Current §6 / live API: 700 | +18 |
| Issues (closed) — previous record | 534 (511) | Current §6 / live API: 547 (526) | +13 (+15 closed) |

The updated git numbers in section 1 are used in this delivery pack. PR counts cited in `Contribution_Statements.md` are the current §6 / GitHub API values (Ahmet 158, Berke Kuş 128, Tuna 274, Berke Önç 75, Barış 65; 700 total), not the superseded values from the previous long version's §8.

## 4. Areas of responsibility

The main areas below are paraphrased from the current `docs/DESIGN_SUMMARY.md` §6 ("Task breakdown and progress tracking") and `README.md` ("Ekip" table). The two sources agree at summary level; the current §6 gives condensed areas and the README gives the longer feature list.

| Member | Main areas (current DESIGN_SUMMARY §6) | More detail from README team table |
| --- | --- | --- |
| Ahmet Karakoyun | Core and saves, economy, heat and raids, harbor, staff, balance | Core loop and save system, night ledger and report, heat and police raids, whales, baccarat, craps and electronic roulette, restaurant and betting hall, harbor area, staff screen, F1 developer panel, balance measurements |
| Berke Kuş | People, staff, events, debt, rivals, casino, item models | Guests and employees, event system and writing, debt, rivals, casino venue, bingo, tombala, high card, coin pusher and horse racing, kitchen, street and parking, item-model production pipeline |
| Tuna Deniz | First night, map, rooms, renovation, goals, nightclub, bots | Guided first night, city map, items, rooms, renovation, breakdowns, goals and ranks, nightclub, sic bo, three-card poker and under/over 7, club machines, lobby decorations, table and machine sounds, balance bot |
| Berke Önç | Debt, old venues, Last call, weather, security, models | Debt and credit rating, old venues, closing and farewell night, weather and seasons, security room and terrace, slot/video poker/fortune wheel models, big-win moments, cheater catching, car raffle, ship day |
| Barış Taylan Ayduğan | UI, settings, sounds, press, stage, theme, menu, models | English UI and settings, sounds, newspaper and interstitials, stage room, new visual theme, main menu and top bar, plinko, keno and mega slot (with Berke), service items and small-machine models |

## 5. Task-tracking evidence

- **Issue → branch → pull request flow.** `AGENTS.md` defines one issue = one branch named `is-NN-...` = one pull request, with `Closes #N` in the PR description, a named reviewer and checklist, and no direct pushes to main. Every snapshot merge carries that pattern; for example, `33736ffe` merges PR #1245 from `is-1233-son-gece`.
- **Roadmap and live map.** `README.md` links the roadmap to issue #1153 and the current status to <https://house-edge-yol.vercel.app>. On 29 December 2026 the GitHub API showed issue #1153 open ("Yol haritası 13: ...", created 29 December 2026), and an HTTP HEAD request to the live map returned status 200 without login. The contents of the map and the completeness of issue #1153 were not audited.
- **Duty tool (`Tools/nobet.py`).** The repository contains a queue/duty script that assigns the most blocking ready job, records ownership through the remote `is-NN-...` branch, uses issue #368 ("Nöbet: kim çevrimiçi", open, created 23 December 2026) for online status, and supports `durum`, `al`, `birak`, `--izle`, `--olayda-cik` and `--deneme` (dry run). Its docstring describes a 5-minute heartbeat, 12-minute offline threshold, handover after 2 hours offline, 1-hour local idle detection, and joint `birlikte` jobs that are not auto-assigned. This was confirmed by reading the file and issue #368 through the API; the script was not executed for this report.
- **Branch evidence.** Local and remote refs observed in git include numerous `is-NN-...` branches (for example `origin/is-1234-lokanta-14` through `origin/is-1243-...`), matching the naming rule.

## 6. Commands used

All repository inspection was read-only.

```text
git rev-parse --short HEAD
git rev-list --count HEAD
git rev-list --count --merges HEAD
git rev-list --count --no-merges HEAD
git log HEAD --format="%H\t%an\t%ae\t%ad\t%P" --date=short
git shortlog -sne --no-merges HEAD
git log --reverse --format="%h %ad %an %s" --date=iso-strict HEAD
git log --max-parents=0 HEAD --format="%h %ad %an %s" --date=iso-strict
git log --merges HEAD --format="%s"
git log -1 --format="%H %ad %s" --date=iso-strict e40b6045
git rev-list --count 'e40b6045^'
git rev-list --count --merges 'e40b6045^'
git rev-list --count '33736ffe..3c214d9e'
git rev-list --count '33736ffe..30b94035'
git rev-list --count '33736ffe..de20f738'
```

Per-person counts were aggregated by a temporary local Python script reading the `git log` output above and merging the listed name/email variants; the script is outside the repository and is not part of the delivery. GitHub checks used `gh api` (read-only GET): repository metadata, `repos/.../commits/main`, issue search counts, all closed pull requests (`repos/.../pulls?state=closed&per_page=100`, filtered to merged), compare `33736ffe...30b94035`, and issues #1153 and #368. The live map was checked with an HTTP HEAD request.

## 7. Limitations and unverified points

- **Snapshot vs later state.** Git figures are fixed at `33736ffe`, the base of the WebGL delivery build (which adds the WebGL port changes). The repository moved on during preparation: on 29 December, `3c214d9e` was 16 commits ahead; by 30 December, `30b94035` was 19 commits ahead (git and GitHub compare API) and local `main` had reached `de20f738` (47 commits ahead). Live API issue/PR counts (547/526 issues, 700 merged PRs, read 29 December 2026, ~23:56 +03) are a point-in-time reading and are not snapshot counts; the current DESIGN_SUMMARY §6 reports those same 29 December live-API PR counts.
- **Issue and PR counts at the snapshot.** Git history alone cannot reproduce the 534 issues (511 closed) or 682 merged PRs recorded in the previous long version's §8. Those values are reported as repository records, not independently verified historical counts, and are superseded by the current §6 / live API counts (547/526 issues, 700 merged PRs). Historical per-author PR counts at `33736ffe` were not obtained; only the previous record and the newer GitHub API counts are available.
- **Merge commits are not pull requests.** There are 521 `Merge pull request #N` merge commits on the snapshot versus 682 merged PRs in the previous long version's §8 record (700 in the current §6 / live API check). The gap is consistent with PRs targeting non-main branches or being merged without a PR-numbered merge commit on main; this was not investigated PR by PR. Merge-commit authorship identifies who merged, not who authored the PR.
- **Commit counts are not effort or code size.** Pull requests and commits vary widely in size. Counts show recorded activity and area coverage, not hours worked or lines of code.
- **AI attribution.** Only 3 commits have Claude as git author. The broader use of Claude Code declared in `CREDITS.md` and current `DESIGN_SUMMARY.md` §8 ("AI use and credits"; previous long version §10) is not measurable from git metadata, and commits under member accounts may contain AI-assisted work.
- **Instructor access.** The GitHub API reports the repository as public (`private: false`) and the live map returned HTTP 200 without login at check time, so no invitation is technically required to open them. Whether the course staff were given or registered these links was not verified.
- **Contribution statements.** `docs/teslim/Contribution_Statements.md` contains draft statements based on this evidence (last updated 30 December 2026). No member had signed them when this file was prepared; each member must read, correct if needed, and personally confirm their own statement.
