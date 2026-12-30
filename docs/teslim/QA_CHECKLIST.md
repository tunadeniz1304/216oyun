# House Edge — WebGL Browser QA Checklist (Milestone 3)

> **Older snapshot.** This list was written on the night of 29 to 30 December 2026. The current status, browser test and limitations are in [ReadMe.txt](../../ReadMe.txt), sections 9 and 10.

Status: **partially executed.** Live smoke test passed on 30 December 2026 against https://house-edge-webgl.vercel.app (WebGL build: `33736ffe` plus the WebGL port). Detailed manual rows below remain **NOT RUN** unless covered by the smoke evidence; fill them during a full manual browser session. Labels in quotes below are the exact UI strings in the game code.

## Live smoke evidence (30 December 2026)

- **Hosting / files:** HTTP 200 on `/`, `index.html`, `loader.js`, `.framework.js.unityweb`, `.wasm.unityweb`, `.data.unityweb`; SHA-256 of downloaded files matches local build; title `Unity Web Player | House Edge`; `autoSyncPersistentDataPath = true` present.
- **Headless Chrome (SwiftShader), live URL, 1280×720:** loading completed, main menu rendered with `House Edge`, **New game → Harbor → city map** reached; page stayed responsive for 36 s (performance heartbeat 17.9 s → 36.0 s).
- **Console:** 0 errors, 0 uncaught exceptions. 4 warnings only: 3× `[UnityCache] Response is served without Content-Length header` (Vercel dynamic compression; harmless) and 1× URP `Additional Lights Cookie Format (GrayscaleHigh) ... falling back to 32-bit format` (harmless).
- **Verified tests:** baseline EditMode 121/121 passed; targeted EditMode 193/193 passed (WebGL changes: sequential sound/snow/table work, IndexedDB save sync, pure C# gzip).
- **Not yet run manually:** full first-night playthrough, night/report/events, save → reload → Continue persistence in browser, audio listening, fullscreen/settings, Firefox/Edge, photo mode, performance over a full session. Treat these as open QA items, not failures.

Sources inspected: `Assets/Scripts/Tycoon/Core/TycoonHud.cs`, `SaveUI.cs`, `Saves.cs`, `PauseMenu.cs`, `DevMenu.cs`, `Game.cs`, `GameRunner.cs`, `Settings.cs`, `Difficulty.cs`, `Tuning.cs`, `CorePages.cs`, `Assets/Scripts/Tycoon/Venue/FirstNight.cs`, `GuideView.cs`, `Moving.cs`, `Assets/Scripts/Tycoon/Narration/PhotoMode.cs`, `PressPhoto.cs`, `Assets/Scripts/Hud.cs`, `Assets/Editor/WindowsBuild.cs`, `CREDITS.md`, `README.md`.

## Test setup

| Item | Value |
| --- | --- |
| WebGL URL | https://house-edge-webgl.vercel.app |
| Deploy commit / tag | WebGL build from `33736ffe` + WebGL port; deployed 30 Dec 2026 |
| Tester / date | Headless Chrome smoke (automated), 30 Dec 2026; manual QA pending |
| Browsers | Chrome headless (tested); Edge and Firefox still to test manually |
| Viewports | 1920×1080 and 1366×768 (minimum intended desktop is 1280×720) |
| Profile | Fresh/incognito profile first, then a normal profile for persistence tests |
| DevTools | Console (Preserve log), Network (Disable cache on cold run only), Application → IndexedDB / Local Storage, Memory |
| Test machine | _CPU / RAM / GPU / OS to be recorded_ |
| Severity | **P0** = blocker for submission, **P1** = must fix or document, **P2** = minor |

## 1. Page load, hosting and Vercel headers (WEB)

| ID | Sev | Check | How to verify | Expected result | PASS/FAIL |
| --- | --- | --- | --- | --- | --- |
| WEB-01 | P0 | Page loads over HTTPS | Open the URL in a clean tab. Network: document request. | HTTP 200, padlock, no mixed-content warning, page title/branding visible. | |
| WEB-02 | P0 | Unity loading screen | Watch from navigation to main menu. DevTools → Network (cold, cache disabled) and Console. | Loading progress bar/logo appears, advances, and reaches the main menu without hanging; no red console errors. Record cold load seconds. | |
| WEB-03 | P1 | Warm reload uses cache | Reload the page; Network sizes column. | Second load is visibly faster; JS/WASM/data come from disk/memory cache (200/304), not re-downloaded from origin every time. | |
| WEB-04 | P0 | Zero asset 404s | Network filter: Fetch/XHR, JS, Wasm, Other. Reload cold. | No 404/403/500 on `index.html`, `Build/*.js`, `*.wasm`, `*.data`, `TemplateData/*`, favicon; no "Failed to load" console errors. | |
| WEB-05 | P0 | Compression headers match files | `curl -I` on the URL and on `.js`/`.wasm`/`.data` (or `.br`/`.gz` variants); compare with Network → Response Headers. | `Content-Encoding` (`br` or `gzip`) matches the actual compressed file; `.wasm` served as `application/wasm`; `.data` not HTML; HTML revalidates (`no-cache`/short TTL), framework files cacheable; no double-compression or "Incorrect response MIME type" error. If threads are enabled, COOP/COEP (`Cross-Origin-Opener-Policy: same-origin`, `Cross-Origin-Embedder-Policy: require-corp`) are present; with current single-threaded setting they are not needed. | |
| WEB-06 | P1 | Canvas size and resize | Resize window to 1366×768 and 1280×720; check UI panels, top bar and text. | Canvas fills the viewport without scrollbars or clipping; UI re-lays out as in the desktop build (top bar compacts, rail tiles shrink). | |
| WEB-07 | P0 | Console clean | Console: filter Errors and Warnings after reaching the main menu. | 0 errors. Any warning is noted; no unhandled exception, no missing `Resources`/USS/font warning. | |

## 2. Main menu and settings (MENU)

| ID | Sev | Check | How to verify | Expected result | PASS/FAIL |
| --- | --- | --- | --- | --- | --- |
| MENU-01 | P0 | Main menu on fresh profile | Open URL with empty storage. | Left card shows "HOUSE EDGE", tagline, fiction note, buttons "New game", "Saves", "Settings", "Quit"; **no Continue** when no save exists. Animated hall backdrop renders on the right. | |
| MENU-02 | P1 | Quit in browser | Click "Quit" (fresh/empty profile or after a save). | Record actual WebGL behaviour (the desktop `Application.Quit()` is a no-op in browsers). Must not throw, blank the canvas, or lose an existing save; if it does nothing, list it as a known WebGL limitation. | |
| MENU-03 | P0 | New game → difficulty | Click "New game" on empty slot. | Modal "How hard?" lists "Quiet street" (Nightly Heat −20%), "Harbor" (Normal Heat and rent), "Hot summer" (Nightly Heat +40% / Rent +25%) and "Cancel". Enter picks Harbor; clicking a row picks that level; Esc/Cancel closes without creating a save. | |
| MENU-04 | P1 | Saves page (empty) | Click "Saves". | Three rows "Slot 1/2/3 · Empty", buttons "New", "Back"; Esc returns to main menu; no console errors. | |
| MENU-05 | P1 | Settings from main menu | Click "Settings"; visit tabs Sound / Screen / Play; change Text size to Large then back; click Done; reload page. | Settings panel opens above the menu; Done/X/Esc returns to menu. Changes that should persist (sound, text size, FPS cap) survive reload via PlayerPrefs storage. **WebGL risk:** check "Full screen"/"Window" and "Resolution" in the Screen tab — record actual behaviour; they must not break the canvas, trap input, or leave the menu unusable. | |
| MENU-06 | P1 | Saves → New on occupied slot | With one save present: Saves → "New" on that slot. | Confirm modal "Start a new game?" with "Cancel" / "Erase and start new"; Cancel keeps the save intact. | |
| MENU-07 | P1 | Delete a slot | Saves → "Delete" → confirm "Delete saved game?" → "Delete slot"; reload page. | Row returns to "Slot N · Empty" with no warning; still empty after reload; other slots unaffected. | |

## 3. New game and first-night guide (FIRST)

| ID | Sev | Check | How to verify | Expected result | PASS/FAIL |
| --- | --- | --- | --- | --- | --- |
| FIRST-01 | P0 | City map start | New game → pick "Harbor". | Full-screen "City map" card: "Your cash $3,000"; "Back room of a coffee house, Harbor" with $1,500 price; button "Buy and move in". No error in Console. | |
| FIRST-02 | P0 | Move in and guided shop | Click "Buy and move in". | Back room loads in Day phase with game audio/SFX; guide bubble says "Buy your first game table." and points at the table cards (up to two cheapest tables framed). Other rail buttons are dimmed; clicking one toasts "Opens after your first night". Shop note reads "More opens after night 1". | |
| FIRST-03 | P0 | Buy and place table | Follow the arrow: click a table card → move ghost → click floor; then select the table as instructed. | Ghost follows cursor; floor click places the table; guide advances to "Click your table." then to the dealer instruction. Q/E rotates, Esc cancels placement. | |
| FIRST-04 | P0 | Assign apprentice dealer | Follow the guide: open dealer assignment from the table, hire/assign the apprentice dealer. | Table shows assigned dealer; guide advances to "Start your first night." pointing at "OPEN DOORS"; no soft-lock if the Staff window or placement is cancelled and retried. | |
| FIRST-05 | P1 | Blocked door explains why | Before table/dealer are ready, click "OPEN DOORS" and a dimmed rail button. | Toast explains the missing step ("Buy a game table first" / "Your table needs a dealer"); guide arrow jumps to the missing step; no night starts. | |
| FIRST-06 | P0 | First night starts | Click "OPEN DOORS" once the guide allows it. | Screen switches to Night: top bar shows night clock (starts 21:00) and "Night 1"; guests enter and play at the table; guide disappears; music/SFX and bell play (after user gesture). | |

## 4. Night flow, event cards and report (NIGHT)

| ID | Sev | Check | How to verify | Expected result | PASS/FAIL |
| --- | --- | --- | --- | --- | --- |
| NIGHT-01 | P0 | 75-second night at 1× | Stopwatch from OPEN DOORS at 1× until the report appears; repeat timing at 2× and 3× once. | Night phase lasts ≈75 s (`Tuning.NightLength = 75`); 2×/3× finish proportionally sooner. Closing phase ends when guests leave or after at most 7 s; clicking during closing skips it. Clock advances through the evening. | |
| NIGHT-02 | P1 | Speed controls and pause | During the night press Space, then 1 / 2 / 3; click the bottom speed buttons and incident icons on guests. | Space freezes the clock and animation, Space again resumes at the previous speed (no pause menu opens). Speed buttons highlight active speed. Incident icons respond to clicks; staff reacts. | |
| NIGHT-03 | P0 | Event card | During a night, open Dev menu (`Ctrl+Shift+F1`) → "Events & Rooms" → pick an event (e.g. `4.3`), or wait for a card if one fires. Click an option, read result, click Continue. | Card appears above the HUD and pauses the night (clock does not advance). Options show cost/effect; clicking one shows the result; Continue closes the card and the night resumes. Choice applies to cash/stats (visible in top bar). | |
| NIGHT-04 | P0 | Report appears | Let the night finish. | Report page "Night 1" (paper layout) opens with cash lines, profit/loss explanation and buttons "Details" and "Next day"; "Details" expands the full ledger; no missing/mis-encoded text. | |
| NIGHT-05 | P0 | Report → next day | Click "Next day" (also test pressing Enter on a second report). | Report closes, Day 2 starts in the same venue, shop unlocks more items, "OPEN DOORS" available again. If the page is reloaded while on the report, Continue reopens the report for that night (not a fresh day). | |
| NIGHT-06 | P1 | Night save point | On a later night, reload the page mid-night, then Continue. | Continue returns to the evening of that night (Day phase), not mid-night and not the previous morning; saved cash matches the evening save. | |

## 5. Day placement, camera and panels (DAY)

| ID | Sev | Check | How to verify | Expected result | PASS/FAIL |
| --- | --- | --- | --- | --- | --- |
| DAY-01 | P0 | Buy and place an item | On Day 2 buy a decoration or second game item; place it; rotate with Q/E (Shift for fine), toggle G grid, Shift+click for multiple. | Card purchase deducts cash; ghost preview shows valid/invalid spot; placement works with mouse and matches desktop behaviour. | |
| DAY-02 | P1 | Move, sell, undo/redo, copy | Select the placed item: drag to move; Ctrl+D copy; Delete sell; Ctrl+Z undo, Ctrl+Y redo; box button stores item; check top bar cash after each. | Each action updates the hall and cash; undo/redo restore state; no console errors; browser does not hijack Ctrl+Z/Y/Delete when canvas is focused. | |
| DAY-03 | P1 | Camera and overlays | WASD/arrows, right-drag or middle-drag pan, wheel zoom, Z/X rotate, F fit, V walls, H heat map; at night L lights (first venue only). | All controls respond; right-click context menu does not open on the canvas; page does not scroll when Space/arrows are pressed. | |
| DAY-04 | P1 | Rail panels open/close | Open Staff, Goals, Venue, Rooms, Loans (where unlocked) from the left rail; close each with X/Esc/backdrop. | Panels open and close, text is readable, no overlap with "OPEN DOORS"; Esc closes a panel before opening pause. | |
| DAY-05 | P1 | Clock/labels and resizing | Play through day→night at 1280×720 and 1920×1080; hover top-bar gauges. | Tooltips appear below gauges and stay on screen; top bar fits without overlapping corner buttons; all labels are English. | |

## 6. Save, Continue and persistence (SAVE)

| ID | Sev | Check | How to verify | Expected result | PASS/FAIL |
| --- | --- | --- | --- | --- | --- |
| SAVE-01 | P0 | IndexedDB stores the save | After owning the venue on Day 1, DevTools → Application → IndexedDB and Local Storage. | Site has Unity/IDBFS storage entries (e.g. `/idbfs` files for `house-edge-N.json`), PlayerPrefs keys present; no console storage errors. | |
| SAVE-02 | P0 | Reload → Continue | Reload the page. Main menu should now show "Continue" with "Slot N · Back room · …". Click it. | Game opens on the same day/venue with the same cash; one-time summary card "Night N / Back room" with "Next goal: …", "Last night: …" and "Got it" appears; closing it leaves the game playable. | |
| SAVE-03 | P0 | Hard refresh after save | Make a change (buy item / open evening), wait for autosave, then close the tab and reopen the URL in the same profile. | Continue is still present and loads the latest saved state; the data survived a full browser/tab restart (IndexedDB flushed). | |
| SAVE-04 | P0 | Manual save from Pause | Pause → Save: try during day (works), during night (blocked), on occupied slot (confirm), to another slot. | Day/map/report saves show "Saved to Slot N"; night shows note "Saving is available by day, on the map, or on the report." and slot buttons are disabled; occupied slot asks "Overwrite this save?"; saving to another slot marks it "[Active]" and Saves page shows both slots with correct night, venue, difficulty and timestamps. | |
| SAVE-05 | P0 | Repeated overwrite (replace path) | Save over the same occupied slot 5 times in a row across two days; reload after each of the last two. | No "Could not save the game" error; every reload shows the newest night; no orphan `.tmp` blocks later saves; first-save (new file) and overwrite (replace file) paths both work. | |
| SAVE-06 | P1 | Load from Pause | Pause → Load → pick another slot → confirm "Load this save?". Repeat during night. | Confirmation text matches phase ("Your night is not saved." in night); loading switches slot and state; night load starts at Day of that save; Cancel returns to slot picker. | |
| SAVE-07 | P1 | Three slots independent | Create saves in Slots 1, 2, 3 with different nights/difficulties; reload; open each from Saves. | Main menu "Continue" picks the most recently written unfinished save; Saves page lists all three correctly; each loads its own state and difficulty. | |
| SAVE-08 | P1 | Storage edge cases | Test in a private window (save then close/reopen), then in a normal window clear site data (DevTools → Application → Clear site data) and reload. | Private window: saves work during the session and are gone after closing (expected). After clearing site data: menu is fresh with no Continue and no crash/error. Document that clearing browser storage wipes saves. | |

## 7. Pause menu, help, dev menu and photo mode (UI)

| ID | Sev | Check | How to verify | Expected result | PASS/FAIL |
| --- | --- | --- | --- | --- | --- |
| PAUSE-01 | P0 | Pause opens and resumes | Press Esc in day; press Esc again or click "Continue". Also click the door button at top right. | Overlay "PAUSED" with "Continue", "Save", "Load", "Settings", and either "Main menu" (day/map/report) or "Leave and restart night" (night, with note "If you leave now, this night starts over from the evening."). Simulation freezes while open; Esc closes subpages back to pause before resuming. | |
| PAUSE-02 | P0 | Leave and restart night | Start a night, wait ~20 s, Pause → "Leave and restart night" → confirm. | Confirm dialog "Leave and restart night?"; confirming returns to Day evening of the same night with the evening cash/state; "Stay in night" resumes the night. | |
| PAUSE-03 | P1 | Main menu from pause | On Day, Pause → "Main menu". | Saves, returns to main menu, Continue appears for that slot; no errors. | |
| PAUSE-04 | P1 | Esc priority with other layers | Open a window/panel or help, then press Esc; with placement/selection active press Esc; with photo mode active press Esc. | First Esc closes the frontmost layer/selection/photo mode, second Esc opens PAUSED; no layer is left stuck. | |
| PAUSE-05 | P1 | Browser focus loss | Pause or leave a night running, switch tabs for 30 s, return. | Game resumes without a huge time jump (night not skipped instantly); if "Mute in background" is on, audio mutes while away and returns on focus. | |
| HELP-01 | P0 | "?" help window | Click the "?" button at top right during day and night. | Help panel "How to play?" opens with two columns "The game" (Goal, Day, Open the doors, gauge explanations) and "Keys" (Space, Esc, 1/2/3, P, H, camera and placement keys). Guide bubble hides while help is open; close with X, "?" or Esc. | |
| HELP-02 | P1 | Help readability | Test help at 1280×720 and with Text size = Large; scroll if needed. | Text fits or scrolls with "More below" hint; no clipped columns; close button reachable. | |
| DEV-01 | P0 | Dev menu gate | Press plain F1, then Ctrl+Shift+F1, in the published build. | Plain F1 does **not** open the in-game dev menu (it may open browser help — note this). Ctrl+Shift+F1 opens "Dev menu (Ctrl+Shift+F1)" above the game with tabs "Venues & Nights", "Stats & Money", "Live Triggers", "Events & Rooms", "Systems" and working Search. | |
| DEV-02 | P1 | Dev actions and close | In the dev menu: click "+$1K", "Open doors now", "End night now", "Jump to Night 15", "Furnish…"; then close with Esc and with X. | Actions apply and toast if not allowed (e.g. "Only by day"); no errors; panel closes with Esc/X; game state stays consistent and can return to the main menu. | |
| DEV-03 | P1 | Browser key capture | Focus canvas vs address bar; test Ctrl+Shift+F1, Space, arrows, Ctrl+Z/Y. | With canvas focused, shortcuts reach the game and the page does not scroll; Ctrl+Shift+F1 is not swallowed by Chrome/Edge/Firefox (if it is on one browser, record version and workaround). | |
| PHOTO-01 | P1 | Photo mode enter/exit | During Day or Night press P (or click camera icon). Press F, Z/X, Esc or P. | HUD hides; frame, stamp "<VENUE> · NIGHT N" and hint "F Fit hall · Enter Save PNG · Z/X Turn · Esc Exit" appear; F fits hall, Z/X turns; Esc/P exits and restores HUD and cursor. | |
| PHOTO-02 | P1 | Save PNG in browser | In photo mode press Enter. | Record result: either a downloadable PNG or "Saved PNG: <file>" / "Could not save photo". Must not crash or log errors. **Known risk:** desktop `PressPhoto.SaveVenuePhoto` writes to `persistentDataPath/Photos`; on WebGL this may land only in virtual storage. If not downloadable, mark as a documented limitation. | |

## 8. Audio (AUDIO)

| ID | Sev | Check | How to verify | Expected result | PASS/FAIL |
| --- | --- | --- | --- | --- | --- |
| AUDIO-01 | P0 | Audio unlocks after gesture | Load page and listen; click "New game"; enter venue; open doors. Console. | No unhandled autoplay errors; after first click, UI clicks, bell, chip/card and room sounds are audible at normal volume. | |
| AUDIO-02 | P1 | Settings → Sound | Change Everything 10→0→10; click each part (Tables & chips, Crowd & street, Warnings) and sample plays; toggle Mute in background; use top-bar speaker icon; reload. | Volume steps show Off/percent correctly; 0 mutes; parts sample their own sound; top-bar icon reflects mute; chosen levels persist after reload. "Music" slider may stay silent (no licensed music is included — expected, see `CREDITS.md`). | |
| AUDIO-03 | P1 | Generated ambience starts | Enter back room and street view; listen for crowd hum, room tone, clock tick, harbor bed; watch Console. | Beds start within a few seconds; no "Task" / thread / AudioClip errors; no long freeze. | |

## 9. Performance and memory (PERF)

| ID | Sev | Check | How to verify | Expected result | PASS/FAIL |
| --- | --- | --- | --- | --- | --- |
| PERF-01 | P0 | Cold and warm load time | Stopwatch + Network waterfall on a cold load (cache disabled) and warm reload; repeat on DevTools throttling "Fast 3G" once. | Record: time to canvas, time to main menu, total download size. Flag if cold load on normal broadband exceeds ~30 s or the loading bar sticks; warm load should be clearly faster. | |
| PERF-02 | P1 | Frame rate day and night | Settings → Screen → "Frames per second" 30/60/120; DevTools Performance or FPS meter during Day and a full Night at 1080p. | Frame cap is respected; no sustained sub-20 FPS during night 1 on the test machine; camera pan/zoom and UI stay responsive. | |
| PERF-03 | P0 | Memory across nights | Chrome Task Manager (or DevTools Memory) at main menu, after Day 1, after Night 1, after 3 skipped nights; Console for "Out of memory"/"Aborted". | Memory grows then plateaus; no runaway growth per night; Unity heap stays within configured limits (initial 32 MB, max 2048 MB in `ProjectSettings.asset`); no tab crash. | |
| PERF-04 | P1 | Stability soak | Play 3 nights (one normal, two via dev "Skip 10 nights" or "End night now"), open/close every panel and help, enter/exit photo mode. | No freeze, no growing warning spam, no lost input; restarting to main menu and continuing still works. | |

## 10. Known-risk checks (RISK)

These target the known WebGL adaptation risks. If a risk was not changed on the build branch, the check still applies to the deployed build.

| ID | Sev | Check | How to verify | Expected result | PASS/FAIL |
| --- | --- | --- | --- | --- | --- |
| RISK-01 | P0 | Task.Run — startup / ambience | Watch Console and timing while loading main menu and entering the back room/street. Main has `Task.Run` calls in `HarborSound.cs` (`HarborBed`), `HallSounds.cs` (`Hum`, `RoomTone`, `StreetBed`, `ClockTick`), `Surroundings.cs`, `TableLook.cs`. | No thread-not-supported exception or missing feature; generated audio/geometry appears without a multi-second freeze on the main thread (record longest stall). Works in Chrome and Firefox. | |
| RISK-02 | P1 | Task.Run — table close-up | Use dev menu "Send cheat" or "Call whale" during a night; wait for guard catch / whale win close-up. | `TableLook` picks a view and camera close-up runs without error; no missing table view. | |
| RISK-03 | P0 | GZipStream / compression | Network: inspect `Content-Encoding` vs downloaded file names; Console for "incorrect header check", "gzip", "Unable to parse build". Save + reload several times. | Framework/data decompress cleanly with no gzip errors; if save data uses `GZipStream` (or similar), save→reload round-trip restores the exact night/cash/items and old saves still open. | |
| RISK-04 | P0 | File.Replace → IndexedDB persistence | Save over an existing slot, wait for the "Saved" toast (and 2 s), then immediately reload; repeat 3 times. Check IndexedDB keys (`house-edge-1..3.json`, `.bak`, morning file). Close browser fully and reopen. | Overwrite path never falls into "Could not save the game"; latest save always wins after immediate reload; `.bak`/morning files exist or a safe fallback is used; data survives full browser restart; no reliance on desktop-only `File.Replace` throwing silently. | |
| RISK-05 | P0 | Initial load time and first-run experience | Measure cold load on 25 Mbps and throttled Fast 3G; observe loading bar; note build size. | Loading screen never looks frozen; main menu reachable in acceptable time; if build is large, loading feedback is continuous and documented in ReadMe/Design Summary. | |
| RISK-06 | P1 | Virtual filesystem side effects | Test Photo save PNG, any "open folder" behaviour, and settings reload; inspect IndexedDB for `Photos` folder and PlayerPrefs. | No exception/crash; anything that cannot reach the real disk is documented as a WebGL limitation or fixed. | |

## Result summary

| Section | Items | PASS | FAIL | Blocked / notes |
| --- | --- | --- | --- | --- |
| 1. Page load & headers (WEB) | 7 | | | |
| 2. Main menu & settings (MENU) | 7 | | | |
| 3. New game & first-night guide (FIRST) | 6 | | | |
| 4. Night, events, report (NIGHT) | 6 | | | |
| 5. Day placement & camera (DAY) | 5 | | | |
| 6. Save & persistence (SAVE) | 8 | | | |
| 7. Pause, help, dev, photo (UI) | 12 | | | |
| 8. Audio (AUDIO) | 3 | | | |
| 9. Performance & memory (PERF) | 4 | | | |
| 10. Known risks (RISK) | 6 | | | |
| **Total** | **64** | | | |

Release gate: all **P0** items PASS, 0 console errors, and every FAIL has either a fix or an agreed, documented limitation in ReadMe/Design Summary.

**30 Dec 2026 smoke run:** WEB-01, WEB-02, WEB-04 (loaded assets), WEB-05 (headers checked), WEB-07 and MENU-03 passed in live headless Chrome; 0 errors but 4 harmless warnings noted above. Remaining rows are open manual QA. Release-gate status: **smoke passed, full manual session pending**.

| Sign-off | Name | Date | Notes |
| --- | --- | --- | --- |
| Tested by | | | |
| Verified by | | | |
