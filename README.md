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

### Wave 1 — Core *(planned / in progress; contracts merged)*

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
| Engine | Unity 6000.7.0f1 (6.7 LTS), pinned in `ProjectVersion.txt` | On main |
| Render pipeline | URP 2D Renderer | Planned (`setup/urp2d-project-skeleton` branch, not merged) |
| Input | New Input System; keyboard-only timing/reflex actions, Space = pause, 1/2/3 = speed | Planned |
| UI | uGUI + TextMeshPro (1920×1080 reference, usable at 1280×720) | Planned |
| Language | C#; pure simulation/mini-game logic separated from Unity views | Contracts on main, systems planned |
| Save | `JsonUtility` JSON, single-slot nightly autosave; saves store stable content Ids | Planned (design in ARCHITECTURE §6.5) |
| Tests | NUnit EditMode tests under `Assets/_Project/Tests/EditMode/`, incl. Monte Carlo RTP checks | Planned |
| Version control | Git + Git LFS for large art/audio files | Planned (`.gitattributes` not merged yet) |
| Tools | Blender 5.2 isometric sprite pipeline (`tools/blender`) | In progress (branch `tools/blender-iso-pipeline`, PR open) |
| Tools | Python balance simulations (`tools/balance`) | Planned / in progress (branch `docs/balance`) |
| Tools | mcp-unity (`com.gamelovers.mcp-unity` in `Packages/manifest.json`) | On main |

Architecture in short: calculation lives in pure C# layers (`Core.Contracts`, `Simulation`, mini-game logic) that never reference `UnityEngine`; ScriptableObjects hold designer-tunable content and convert to plain data DTOs; managers and UI only drive timing and presentation. Balance numbers are never hard-coded — their single source is `docs/BALANCE.md` plus the `BalanceConfig` ScriptableObject. See `docs/ARCHITECTURE.md`.

## Getting started

### Requirements

- Windows PC
- Git with Git LFS
- Unity Hub with editor **6000.7.0f1** installed (the project is pinned to this version; do not upgrade)
- Optional, for art/balance tools: Blender 5.2 and Python with Pillow

### Clone and open

```powershell
git clone <repository-url> house-edge
cd house-edge
git lfs install
git lfs pull
```

Then open the project in Unity Hub (Add → select the cloned folder). Unity resolves packages from `Packages/manifest.json`.

### First scene and tests

- Open the **`MainMenu`** scene first once it is merged (planned with the UI work package). Scenes on the roadmap: `MainMenu`, `Street`, `CityMap`, `Venue`, `CareerSummary`. Until a scene lands on your branch, there is nothing to play yet — the design and contract layers are the current content of `main`.
- Tests: **Window → General → Test Runner → EditMode → Run All** (once `Tests/EditMode` is merged). Monte Carlo RTP tests carry the `MonteCarlo` category and are meant to run separately.

### Windows build

**File → Build Settings → PC, Mac & Linux Standalone → Target Platform: Windows → Build.** Add scenes to the build list first; the build is only meaningful once `MainMenu` and the gameplay scenes are merged.

## Repository layout

```
.
├── Assets/
│   └── _Project/
│       ├── Scripts/
│       │   ├── Core/Contracts/     # WP0 contracts: GameState, DTOs, interfaces (no UnityEngine)
│       │   ├── Core/               # GameSession, scene flow
│       │   ├── Simulation/         # pure economy / night simulation (planned)
│       │   ├── Data/               # ScriptableObject definitions + ToData() (planned)
│       │   ├── MiniGames/          # pure mini-game logic + views (planned)
│       │   ├── Managers/           # Unity-side managers (planned)
│       │   ├── UI/                 # HUD and panels (planned)
│       │   └── Editor/             # catalog validators, setup helpers (planned)
│       ├── ScriptableObjects/      # designer content assets (planned)
│       ├── Prefabs/                # planned
│       └── Scenes/                 # MainMenu, Street, CityMap, Venue, CareerSummary (planned)
├── Packages/manifest.json
├── ProjectSettings/
├── content/events/                 # event data: 13 instant + 34 decision events (JSON)
├── docs/                           # design, decisions, architecture, balance, art requests
├── tools/                          # planned on main: blender/ (branch), balance/ (planned)
├── references/                     # style references only — never production assets
├── art_inbox/                      # planned drop folder for generated images (see ART_REQUESTS)
└── README.md
```

Only the contract layer under `Scripts/Core/Contracts/` is on `main` today; the rest of the tree arrives with its wave work packages.

## Documentation index

| File | Contents |
| --- | --- |
| `docs/MASTER.md` | Design document v0.3: concept, pillars, loops, economy, game/item/staff catalogs, events, waves, paper-prototype and playtest plan. |
| `docs/DECISIONS.md` | Decisions D-01–D-24 that override MASTER where they conflict (60 nights, five resources, wave content, controls, save, tech base, art line). |
| `docs/ARCHITECTURE.md` | Technical contract: layers and namespaces, `GameState` schema, ScriptableObject fields, subsystem interfaces, night state machine, test strategy, work packages WP0–WP10. |
| `docs/BALANCE.md` | *(planned, in progress on branch `docs/balance`)* Single source for all numeric balance values: rent, wages, odds and probability tables, heat and debt coefficients. |
| `docs/ASSET_SOURCES.md` | Research on free asset sources (3D, textures, icons, audio, fonts, animation, VFX), licence policy and automation notes. |
| `docs/ART_REQUESTS.md` | Visual needs list: ready free assets per need, plus generated-image requests for characters, portraits and backgrounds, with a shared style block. |
| `docs/BACKLOG.md` | Deferred work: dynamic music by venue tier and heat level, event stingers, comic pages, multi-slot saves, pending D-15 approval. |
| `docs/House Edge — Oyun Konsepti ve Milestone 2 Rehberi.pdf` | Original concept PDF; MASTER.md is its Markdown conversion (PDF prevails over MASTER, DECISIONS prevails over both). |
| `content/events/README.md` | Schema and assumptions for the event JSON data (13 instant events for Wave 1, 34 decision events for Wave 2). |

## Art and assets pipeline

- **Props and furniture (tables, machines, bar):** free 3D models are rendered in Blender from a fixed isometric orthographic camera and turned into 2D sprites — 2:1 dimetric projection, 128×64 px per tile, 512×512 transparent canvas, 4 directions (0/90/180/270°), toon style by default (`flat` optional). The pipeline lives on branch `tools/blender-iso-pipeline` under `tools/blender/` with batch rendering and output verification; see that branch's `tools/blender/README.md`.
- **Characters, portraits and backgrounds:** generated images per `docs/ART_REQUESTS.md`, delivered as PNG files with the exact file names listed there into the planned `art_inbox/` folder. Placeholders with the same names are used in Unity until the real images arrive.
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

Güncel durum: `main` üzerinde yalnızca tasarım dokümanları, mimari sözleşme katmanı (`Assets/_Project/Scripts/Core/Contracts/`), 13 anlık + 34 karar olayı verisi (JSON) ve Unity proje iskeleti bulunur. Dalga 1–3 sistemleri, URP 2D / Input System kurulumu, testler ve sahneler **planlandı / geliştirme sürüyor** (iş paketleri WP1–WP10). Blender sprite hattı (`tools/blender`) ayrı bir dalda/PR'da ilerliyor; denge tablosu (`docs/BALANCE.md`) ve Python simülasyonları plan aşamasında. Kod için lisans henüz seçilmedi; üçüncü parti asset'ler kendi lisanslarında ve planlanan `CREDITS.md` içinde kayıt altına alınacaktır. Ayrıntılar yukarıdaki İngilizce bölümde ve `docs/` altındaki dokümanlardadır.
