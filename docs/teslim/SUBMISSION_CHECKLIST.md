# House Edge — SENG216 Milestone 3 Submission Checklist and Rubric Map

> **Older snapshot.** This list was written on the night of 29 to 30 December 2026. The current status, browser test and limitations are in [ReadMe.txt](../../ReadMe.txt), sections 9 and 10.

Last updated: 30 December 2026.

- **Playable build (WebGL):** https://house-edge-webgl.vercel.app
- **Repository:** https://github.com/tunadeniz1304/216oyun (delivery branch: `teslim-m3-webgl`)
- **Build base:** `33736ffe` plus the WebGL port; committed and pushed on branch `teslim-m3-webgl` (not merged to `main`; open a PR / merge through the team workflow).
- **Status legend:** READY = exists and matches the requirement; PARTIAL = exists with an open manual check; PENDING = not produced yet (e.g. demo video, separate task).

## 1. Deliverables

| Deliverable | Path / link | Status | Notes / action |
| --- | --- | --- | --- |
| Playable WebGL build | https://house-edge-webgl.vercel.app | **READY** | 45.6 MB, 0 build errors, 0 console errors in live headless Chrome smoke (menu → New Game → Harbor → city map). Full manual playthrough pending. |
| Windows build (optional backup) | `Builds/HouseEdge-Windows/` (not in this worktree; older local build exists outside repo) | PENDING (optional) | Not required for WebGL submission; rebuild from final commit if a zip backup is wanted. |
| Unity project + version control | GitHub repo, Unity 6000.7.0f1, `Assets/Scenes/Casino.unity` | **READY** (repo is public per GitHub API) | Commit/push the WebGL port and docs before submission; confirm course staff received the link. |
| ReadMe.txt | `ReadMe.txt` (project root) and `Builds/HouseEdge-WebGL/ReadMe.txt` (build folder) | **READY** | No placeholders; WebGL URL included; all required sections present. |
| Design summary (1–2 pages) | `docs/teslim/HouseEdge_Design_Summary.pdf` and `.docx`; source `docs/DESIGN_SUMMARY.md` | **READY** | 2 pages A4, verified by render; WebGL limitation updated. |
| Contribution statement per member | `docs/teslim/Contribution_Statements.md` (+ `.docx`/`.pdf` in delivery folder) | **PARTIAL** | Drafts based on git evidence; each member must read, confirm and sign. |
| Team evidence | `docs/teslim/Team_Evidence.md` | **READY** | Git/PR statistics, identity mapping, tracking workflow; supporting document. |
| QA checklist | `docs/teslim/QA_CHECKLIST.md` | **PARTIAL** | Live smoke passed (0 errors, 4 harmless warnings). Manual first-night/save-reload/audio/settings checks remain open. |
| Demonstration video / presentation | — | **PENDING (separate task)** | Out of scope for this round; record separately (3–5 min). |
| Academic integrity / AI declaration | `CREDITS.md` and `ReadMe.txt` §11; design summary §8 | **READY** | Claude Code use declared; asset licences listed. |
| Credits file | `CREDITS.md` | **READY** | Team-made character/Blender models and hand models recorded; external assets credited. |

## 2. Rubric mapping (100 points)

| Criterion | Points | Evidence | Status |
| --- | ---: | --- | --- |
| Core mechanic and gameplay | 25 | WebGL build; Buy/place tables, set house edge, night simulation, staff, events, night report (`NightSim.cs`, `NightShift.cs`, `HouseEdge.cs`); QA smoke reached play map | Ready for demo; manual playthrough recommended |
| Rules, goals and game flow | 15 | Day/night loop, 60 nights, 3 venues, 3 difficulties, goals, loss/restart, 3 save slots; guide first night | Implemented; save/reload persistence still to verify in a real browser session |
| Player experience and feedback | 10 | Guided first night, `?` help, tooltips, HUD gauges, settings, toasts; ReadMe first-session section | Implemented; browser text fit/settings manually check |
| Technical quality and reliability | 20 | WebGL port (sequential sound/snow/table work, IndexedDB sync, pure C# gzip), 121/121 baseline + 193/193 targeted tests, clean smoke, header/hash checks | READY for smoke scope; full manual QA pending |
| Design summary | 15 | `HouseEdge_Design_Summary.pdf/.docx`, 2 pages A4 | READY |
| Project management and teamwork | 10 | GitHub issue/branch/PR flow, roadmap/live map, `Team_Evidence.md`, contribution statements | READY except member signatures |
| Documentation and demonstration | 5 | `ReadMe.txt` (root + build), `CREDITS.md`, checklists; demo video separate | Docs READY; demo video PENDING (separate) |

## 3. Before submission

1. WebGL port, `ReadMe.txt`, `CREDITS.md`, `docs/DESIGN_SUMMARY.md`, `Assets/WebGLTemplates`, `Assets/Editor/WebGLBuild.cs`, `Tools/vercel-webgl.json` and `docs/teslim/` are committed and pushed on branch `teslim-m3-webgl`. Open a PR / merge through the team workflow (do not push directly to `main`).
2. Update ReadMe/design summary if a final commit hash is added to the submission form.
3. Redeploy `Builds/HouseEdge-WebGL` once after final docs so `/ReadMe.txt` matches the root file.
4. Members read and sign `Contribution_Statements`.
5. Optionally run the remaining manual QA: first night, save → reload → Continue, audio, settings, Firefox/Edge.
6. Record the 3–5 minute demo video separately and attach/link it in the LMS submission.
7. Submit the LMS form with: WebGL link, repository link, ReadMe, design summary, contribution statements.

## 4. Delivery folder contents (Desktop copy)

- `ReadMe.txt`
- `HouseEdge_Design_Summary.pdf` / `.docx`
- `Contribution_Statements.md` / `.docx` / `.pdf`
- `Team_Evidence.md`
- `CREDITS.md`
- `DESIGN_SUMMARY.md`
- `TESLIM_BILGILERI.txt`
- `Kontrol-Listeleri/QA_CHECKLIST.md`, `Kontrol-Listeleri/SUBMISSION_CHECKLIST.md`
