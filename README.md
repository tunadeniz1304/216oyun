# House Edge

From street hustler to casino boss: build an underground empire over 60 nights, one risky decision at a time.

*House Edge* is a 2.5D isometric casino management / tycoon game with playable casino mini-games, set in a fictional late-1980s harbor city. You start with street games and earned cash, clean up and renovate a shabby front venue, fill it with tables, machines and staff, and grow it — room by room and venue by venue — from an alley back room to a palace. Every night you balance five resources: cash, reputation, heat (police attention), satisfaction and customer trust.

- **Platform:** PC / Windows, mouse-driven management; reflex and timing moments in mini-games and street cheats use the keyboard only.
- **Session:** about 90 minutes over 60 nights (2–3 minutes per night), then optional endless play.
- **Presentation:** flat-colour 2.5D isometric cutaway rooms, chibi characters, orthographic camera. All in-game text is in English.

> **Responsibility note:** *House Edge* is entirely fictional. There is no real-money gambling, no purchases, microtransactions or loot boxes, and the game does not encourage real gambling. The player mostly runs "the house" and learns why the house edge exists.

## Core loops

- **Micro (one hand):** place a bet, reveal a card / spin / bust — cash out or risk another step. A wrong guess or a tie can lose the pot; that is where the house edge comes from.
- **Night (2–3 minutes):** Plan (tables, house-edge rules, rigging, staff, renovations) → Open (real-time venue simulation, pause / 1x / 2x / 3x) → decision event cards → night report. On street nights, step 2 is replaced by playing street games yourself.
- **Meta (60 nights):** earn cash → upgrade or relocate the venue → unlock new content → hit milestones and climb the city ranking. Growth raises heat and expenses, so every step up is a risk decision.

Failure does not come from empty cash alone: debt, missed instalments and foreclosure, or heat reaching 100 and a raid, can end the run.

## Features by wave

Status key: **On main** = merged to `main`; **In progress** = work exists on a branch / PR, not yet merged; **Planned** = designed, implementation not merged yet. Wave content follows `docs/MASTER.md` as updated by `docs/DECISIONS.md` (on conflict, DECISIONS wins).

### Wave 1 — Core *(in progress; contracts, event data and Blender pipeline merged, WP1–WP10 not merged)*

- Real-time night loop (Plan → Open → DecisionEvent → Report), autosave at night end (single slot).
- Tier 1 venue: rooms on a grid, cleanup and renovations, item placement and metrics.
- Playable games: Hi-Lo (street and table), roulette, slot, blackjack. House edge set by rule variants at tables and an RTP slider on machines.
- Economy: five resources, night report with five expense lines, heat, raids, foreclosure order.
- Debt: bank loan, loan shark, item sale; credit score and limits.
- Staff: dealer, security, waiter, bartender and technician (bartender and technician are open from the start). 13 instant events.
- Character creation: gender, 4 hairstyles, 3 faces, 3 skin tones, 2 starting outfits.
- Milestones, titles and career summary; basic sound effects (cards, dice, slot, jackpot).

### Wave 2 — Expansion *(planned)*

- City map and relocation to tier 2 and 3 venues (one for-sale venue per neighbourhood, no tier skipping, old venue sold or kept running with a manager).
- Remaining street games (street craps, shell game, high-card) and keyboard-only cheat mini-games with capture risk.
- Remaining playable games: street craps table, wheel, crash as a 1980s "Rocket" arcade machine, mines, video poker.
- Remaining staff roles (cleaner, doorman, accountant, manager, artist), morale and fatigue.
- 34 decision events; wardrobe shop and prestige; four decor themes.
- Three rival venues and a city ranking updated every 7 nights. The rival growth model (D-15, shared customer market) is still awaiting approval, so no final rule is implemented yet.

### Wave 3 — Polish *(planned)*

- Speech bubbles, newspaper headlines, phone screens and short letterboxed cutscenes; comic pages last, if time remains.
- 6 special high-stakes games and the remaining events that complete the pool.
- Perk cards; multiple save slots (single-slot autosave is already Wave 1).

Music is deliberately out of wave scope and tracked in `docs/BACKLOG.md`. Out of scope entirely: real 3D, character walking / pathfinding, a licensing or legalisation route (the venue always stays underground), multiplayer, voice acting, real-money mechanics and mobile.

## Tech stack

| Item | Choice | Status |
| --- | --- | --- |
| Engine | Unity 6000.7.0f1 (6.7 LTS), pinned in `ProjectSettings/ProjectVersion.txt` | On main |
| Render pipeline | URP 2D Renderer | In progress (branch `setup/urp2d-project-skeleton`, not merged) |
| Input | New Input System; keyboard-only timing/reflex actions, Space = pause, 1/2/3 = speed | In progress (with the setup / WP work packages, not merged) |
| UI | uGUI + TextMeshPro (1920×1080 reference, usable at 1280×720) | In progress (WP work packages, not merged) |
| Language | C#; pure simulation/mini-game logic separated from Unity views | Contracts on main; systems in progress (WP1–WP10, not merged) |
| Save | `JsonUtility` JSON, single-slot nightly autosave; saves store stable content Ids | In progress (design in ARCHITECTURE §6.5; WP1 not merged) |
| Tests | NUnit EditMode tests under `Assets/_Project/Tests/EditMode/`, incl. Monte Carlo RTP checks | In progress (with the WP work packages, not merged) |
| Version control | Git (plain blobs; Git LFS removed — its S3 storage endpoint is unreachable from this network, see `docs/DECISIONS.md` D-23 note) | On main (`.gitattributes`) |
| Tools | Blender 5.2 isometric sprite pipeline (`tools/blender`) | On main |
| Tools | Python balance simulations (`tools/balance`) | In progress (`docs/BALANCE.md` + `tools/balance`, branch `docs/balance`, not merged) |
| Tools | mcp-unity (`com.gamelovers.mcp-unity` in `Packages/manifest.json`) | On main |

Architecture in short (see `docs/ARCHITECTURE.md`): the contract layer on main (`Core.Contracts`) is pure C#, with no `UnityEngine` references, and the planned simulation and mini-game layers follow the same rule; ScriptableObjects will hold designer-tunable content and convert to plain data DTOs, while managers and UI only drive timing and presentation. Balance numbers are never hard-coded — the intended single source is the planned `docs/BALANCE.md` plus the `BalanceConfig` ScriptableObject (in progress, not merged yet).

## Getting started

### Requirements

- Windows PC
- Git (plain Git is enough; Git LFS is not used — see the D-23 note in `docs/DECISIONS.md`)
- Unity Hub with editor **6000.7.0f1** installed (the project is pinned to this version; do not upgrade)
- Optional, for art/balance tools: Blender 5.2 and Python with Pillow

### Clone and open

Clone the repository (art/audio files are plain Git blobs, no extra step needed):

```powershell
git clone <repository-url> house-edge
cd house-edge
```

Then open the project in Unity Hub (Add → select the cloned folder). Unity resolves packages from `Packages/manifest.json`.

### First scene and tests

- There is no scene on `main` yet (the build scene list in `ProjectSettings/EditorBuildSettings.asset` is empty). Open the **`MainMenu`** scene first once it lands — it arrives after the setup PR (URP 2D project skeleton) merges. Scenes on the roadmap: `MainMenu`, `Street`, `CityMap`, `Venue`, `CareerSummary`. Until a scene lands on your branch, there is nothing to play yet — the design docs, contract layer, event data and Blender pipeline are the current content of `main`.
- Tests: **Window → General → Test Runner → EditMode → Run All** (once `Assets/_Project/Tests/EditMode/` is merged; the tests are in progress with the WP1–WP10 work packages). Monte Carlo RTP tests carry the `MonteCarlo` category and are meant to run separately.

### Building for Windows

The automated Windows build lives in `Assets/_Project/Scripts/Editor/BuildTools.cs` (Editor-only assembly, so debug/smoke tools such as the auto-play smoke driver — `#if UNITY_EDITOR` gated — never enter a player build):

- **From the Editor:** **House Edge → Build → Windows (Release)** or **House Edge → Build → Windows (Development)**. Output goes to `Builds/Windows/Release/HouseEdge.exe` (or `.../Development/HouseEdge.exe` with `BuildOptions.Development`). Scenes come from the enabled list in `EditorBuildSettings` with `MainMenu` first; the build is aborted while scripts are compiling or in Play mode. Before building, `PlayerSettings.bundleVersion` is set to `0.1.<git commit count>` (`git rev-list --count HEAD`; left unchanged when git is unavailable) and the original value is restored right after the build, so `ProjectSettings.asset` is not left dirty (the built player keeps the build-time version). Afterwards the summary (result, duration, size, error/warning counts) is logged and written to `Builds/Windows/<Release|Development>/build_report.txt`.
- **Headless / batchmode:** run `tools/build/build_windows.ps1` from the repo root, e.g. `.\tools\build\build_windows.ps1` (Release) or `.\tools\build\build_windows.ps1 -Configuration Development`. The script launches Unity with `-quit -batchmode -projectPath <repo> -executeMethod HouseEdge.Editor.BuildTools.BuildWindowsRelease -logFile Builds/Windows/Release/unity_build.log` (Unity path defaults to `C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Unity.exe`; override with `-UnityPath`). On a successful Release build it also zips the output folder to `Builds/Windows/HouseEdge_v<version>_win64.zip` for distribution (`-SkipZip` to skip; Development builds are not zipped; the log and report are left out of the zip).
- **Open Editor caveat:** a batchmode build cannot run while the same project is open in the Unity Editor. The script checks `Temp/UnityLockfile`, warns, and stops without building — close the Editor first, or use the **House Edge → Build** menu inside the open Editor instead.

## Repository layout

```
.
├── Assets/
│   └── _Project/
│       ├── Scripts/
│       │   ├── Core/Contracts/     # WP0 contracts: GameState, DTOs, interfaces (no UnityEngine)
│       │   ├── Core/               # GameSession, scene flow (planned)
│       │   ├── Simulation/         # pure economy / night simulation (planned)
│       │   ├── Data/               # ScriptableObject definitions + ToData() (planned)
│       │   ├── MiniGames/          # pure mini-game logic + views (planned)
│       │   ├── Managers/           # Unity-side managers (planned)
│       │   ├── UI/                 # HUD and panels (planned)
│       │   └── Editor/             # catalog validators, setup helpers (planned)
│       ├── Tests/EditMode/         # NUnit tests (planned, in progress with WP1–WP10)
│       ├── ScriptableObjects/      # designer content assets (planned)
│       ├── Prefabs/                # planned
│       └── Scenes/                 # MainMenu, Street, CityMap, Venue, CareerSummary (planned, after setup PR)
├── Packages/manifest.json
├── ProjectSettings/
├── content/events/                 # event data: 13 instant + 34 decision events (JSON)
├── docs/                           # design, decisions, architecture, balance, art requests
├── tools/                          # blender/ on main; balance/ in progress (not merged)
├── references/                     # style references only — never production assets
├── art_inbox/                      # planned drop folder for generated images (see ART_REQUESTS)
└── README.md
```

On `main` today: the Unity project skeleton (editor version and packages, but no scenes), the contract layer under `Assets/_Project/Scripts/Core/Contracts/`, the event data under `content/events/`, the design documents under `docs/` (including `ARCHITECTURE.md` and `ART_REQUESTS.md`), and the Blender pipeline under `tools/blender/`. Still in progress and not merged: the URP 2D setup (`setup/urp2d-project-skeleton`), `docs/BALANCE.md` and `tools/balance`, and the WP1–WP10 systems, tests and scenes.

## Documentation index

| File | Contents |
| --- | --- |
| `docs/MASTER.md` | Design document v0.3: concept, pillars, loops, economy, game/item/staff catalogs, events, waves, paper-prototype and playtest plan. |
| `docs/DECISIONS.md` | Decisions D-01–D-24 that override MASTER where they conflict (60 nights, five resources, wave content, controls, save, tech base, art line). |
| `docs/ARCHITECTURE.md` | Technical contract: layers and namespaces, `GameState` schema, ScriptableObject fields, subsystem interfaces, night state machine, test strategy, work packages WP0–WP10. |
| `docs/BALANCE.md` | *(in progress, branch `docs/balance`, not merged)* Intended single source for all numeric balance values: rent, wages, odds and probability tables, heat and debt coefficients. |
| `docs/ASSET_SOURCES.md` | Research on free asset sources (3D, textures, icons, audio, fonts, animation, VFX), licence policy and automation notes. |
| `docs/ART_REQUESTS.md` | Visual needs list (on main): ready free assets per need, plus generated-image requests for characters, portraits and backgrounds, with a shared style block. |
| `docs/BACKLOG.md` | Deferred work: dynamic music by venue tier and heat level, event stingers, comic pages, multi-slot saves, pending D-15 approval. |
| `AGENTS.md` | Ajan çalışma talimatı: taze alt ajan, küçük iş paketleri, dosya-tabanlı devir, QA adımları ve değişmeyen proje kuralları. |
| `docs/HANDOFF.md` | Oturum devir notu. |
| `docs/House Edge — Oyun Konsepti ve Milestone 2 Rehberi.pdf` | Original concept PDF; MASTER.md is its Markdown conversion (PDF prevails over MASTER, DECISIONS prevails over both). |
| `content/events/README.md` | Schema and assumptions for the event JSON data (13 instant events for Wave 1, 34 decision events for Wave 2). |

## Art and assets pipeline

- **Props and furniture (tables, machines, bar):** free 3D models are rendered in Blender from a fixed isometric orthographic camera and turned into 2D sprites — 2:1 dimetric projection, 128×64 px per tile, 512×512 transparent canvas, 4 directions (0/90/180/270°), toon style by default (`flat` optional). The pipeline is on main under `tools/blender/` (`render_iso.py`, `verify_outputs.py`, `batch.example.json`), with batch rendering and output verification; see `tools/blender/README.md`.
- **Characters, portraits and backgrounds:** generated images per `docs/ART_REQUESTS.md` (on main), delivered as PNG files with the exact file names listed there into the planned `art_inbox/` folder. Placeholders with the same names are used in Unity until the real images arrive.
- **Ready-made assets:** CC0 / CC-BY (and OFL font) sources first — priority Poly Haven, Kenney and OpenGameArt, Sketchfab as backup. Licence is recorded per asset, never assumed from the site name.
- **Credits:** every third-party asset must be entered in `CREDITS.md` (planned; template in `docs/ASSET_SOURCES.md`) before it enters the project.
- **`references/`** holds style references only. Nothing in it is used as a production asset.

## Workflow

Development is branch → pull request → review → squash merge into `main`. Nothing is committed directly to `main`.

Branch name patterns:

- `feature/<topic>` — gameplay and systems work (e.g. core/save, economy, mini-games)
- `docs/<topic>` — documentation and design/balance documents
- `content/<topic>` — game content data (events, items, text)
- `tools/<topic>` — pipelines and helper tools (e.g. Blender sprite pipeline)
- `setup/<topic>` — project/package setup (e.g. URP 2D project skeleton)

## License

No license has been chosen for the code yet: **all rights reserved until a license is chosen**. Third-party assets remain under their own licenses (CC0, CC-BY, OFL and others) and are recorded in the planned `CREDITS.md`.

---

## Türkçe özet

*House Edge*, 1980'lerin sonundaki kurgusal bir liman şehrinde geçen 2.5D izometrik bir kumarhane yönetim/tycoon oyunudur. Oyuncu sokak oyunlarında para biriktirir, şehir haritasından bir paravan mekan seçer, onu temizleyip tadilat eder; masa, makine ve personelle donatarak 60 gece boyunca mekânı büyütür. Her gece nakit, itibar, ısı (polis dikkati), memnuniyet ve müşteri güveni arasında denge kurar. Oynanabilir mini oyunlar (Hi-Lo, rulet, slot, blackjack ve devamı) hem sokakta hem mekanda oynanır; refleks anları fare yerine klavyeyle yapılır. Oyun tamamen kurgudur: gerçek para, mikro ödeme ve loot box yoktur.

Güncel durum: `main` üzerinde Unity proje iskeleti (Unity 6000.7.0f1; sahne henüz yok), mimari sözleşme katmanı (`Assets/_Project/Scripts/Core/Contracts/`), 13 anlık + 34 karar olayı verisi (JSON), tasarım dokümanları (`docs/MASTER.md`, `docs/DECISIONS.md`, `docs/ARCHITECTURE.md`, `docs/ART_REQUESTS.md`, `docs/ASSET_SOURCES.md`, `docs/BACKLOG.md`) ve Blender sprite hattı (`tools/blender/`) bulunur. URP 2D proje iskeleti (`setup/urp2d-project-skeleton`), `docs/BALANCE.md` ve `tools/balance` ile WP1–WP10 kodları **in progress** aşamasındadır (henüz merge edilmedi); `MainMenu` başta olmak üzere sahneler, setup PR'ı merge edildikten sonra gelecektir. Git LFS kullanılmaz (depoları S3 ucuna bu ağdan ulaşılamıyor, bkz. `docs/DECISIONS.md` D-23 notu); tüm dosyalar normal Git ile gelir. Kod için lisans henüz seçilmedi; üçüncü parti asset'ler kendi lisanslarında ve planlanan `CREDITS.md` içinde kayıt altına alınacaktır. Ayrıntılar yukarıdaki İngilizce bölümde ve `docs/` altındaki dokümanlardadır.
Windows build'i için açık Editor'de **House Edge → Build → Windows (Release/Development)** menüsünü, kapalı Editor'de `tools/build/build_windows.ps1` scriptini kullanın; exe, `build_report.txt` ve dağıtım zip'i `Builds/Windows/` altına yazılır.
