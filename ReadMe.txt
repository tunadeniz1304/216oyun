HOUSE EDGE - README
===================
SENG216 Introduction to Game Design and Development - Fall 2026
Milestone 3 - Playable Digital Prototype
30 December 2026

Game name : House Edge
Engine    : Unity 6000.7.0f1 (URP, Input System)
Platform  : WebGL, desktop browser (see section 2B)
WebGL URL : https://house-edge-webgl.vercel.app
Mode      : Single-player casino management (English interface)

Team (Group 3):
  Ahmet Karakoyun
  Berke Kuş
  Tuna Deniz
  Barış Taylan Ayduğan
  Berke Önç

Repository : https://github.com/tunadeniz1304/216oyun
Credits    : CREDITS.md (repository root)
Design     : docs/DESIGN_SUMMARY.md
             HouseEdge_Design_Summary.pdf and .docx


1. ABOUT THE GAME
-----------------
House Edge is a single-player casino management game set in a fictional
harbor city in the 1980s. You start with $3,000, buy the back room of a
coffee house, and try to build the biggest casino in the city. The game
can be played in the browser at https://house-edge-webgl.vercel.app. A
Windows version can be built in Unity (see section 10).

You never gamble yourself. You buy and place the tables and machines,
set the house rules and payouts, open and furnish rooms, renovate, hire
and train staff, and deal with trouble while the guests play. The question
behind every decision is the same: how much can the house take before
guests leave or the police arrive?

The prototype contains 3 venues (Back room, Nightclub, Casino), 25 casino
games, 15 room types and 52 events. The public game has one mode, the
single-player tycoon mode. The older 7 Nights, Back Room and Free Mode code
is kept for compatibility and is reachable only from the developer menu
(Ctrl+Shift+F1).


2. HOW TO PLAY
--------------
2A. WINDOWS 64-BIT (ONLY IF YOU BUILD IT YOURSELF)
- The submitted build is the browser version (2B). This package has no
  Windows build. You can make one in Unity, see section 10.
- Open the build folder (HouseEdge-Windows) and run HouseEdge.exe.
- Unity is not needed. Keep the whole folder together; do not move the
  .exe file on its own.
- If Windows SmartScreen shows a warning, choose "More info", then
  "Run anyway".
- The game creates its save files in the local user data folder. Use the
  main menu to continue or manage the three save slots.

2B. WEBGL (BROWSER) - RECOMMENDED
- WebGL link: https://house-edge-webgl.vercel.app
- Open the link in a recent desktop browser with WebGL 2 support:
  Chrome is recommended, because we tested the game there. Edge and
  Firefox are not tested. Mobile browsers are not target platforms.
- The first load took about one minute in our test and can take a few
  minutes on a slow connection (the build is about 45 MB and is
  downloaded and decompressed in the browser). Later loads can use the
  browser cache.
- Click the game once so it receives keyboard and mouse focus, allow
  sound if the browser asks, and use fullscreen for the intended 16:9
  layout (reference 1920x1080; the UI also scales to 1280x720).
- Saves are kept in this browser's IndexedDB storage for this URL. Use
  the same browser and link to continue a save. Clearing site data, using
  private/incognito mode or changing the URL deletes or hides the saves.
- The browser build is made from the main branch (build menu: Casino >
  WebGL Derlemesi).
- Checked in desktop Chrome on 30 December 2026. See section 9 for what
  worked and what is not tested yet.
- If the loading bar stops, the download was cut: reload the page.


3. CONTROLS
-----------
The in-game "?" button lists all keys. Default controls:

Mouse and keyboard
  Left click ................ select, place, or click a guest, employee,
                              table, machine or problem icon
  Space ..................... pause / continue
  1 / 2 / 3 ................. game speed 1x / 2x / 3x
  Esc ....................... pause menu, settings and close panels
  H ......................... heat map: earnings, bored guests, camera gaps
  P ......................... photo mode
  L ......................... lights off at night (first venue only)
  Enter ..................... next day / next report page where shown

Camera
  WASD, arrow keys .......... move camera
  Right or middle drag ...... move camera
  Mouse wheel ............... zoom
  Z / X ..................... turn camera
  F ......................... fit the hall on screen
  V ......................... lower / raise walls

Placing and editing items
  Q / E ..................... rotate item 45 degrees
  Shift + Q / E ............. rotate item 15 degrees
  Shift + click ............. place several copies in a row
  Ctrl + D .................. duplicate the selected item
  Delete .................... sell the selected item (asks to confirm)
  Ctrl + Z / Ctrl + Y ....... undo / redo
  G ......................... snap to grid on / off
  Drag on empty floor ....... select several items together
  Right click ............... cancel placement, move or copy

  Ctrl + Shift + F1 opens the developer menu (F1 alone in the Unity
  Editor). It is a test tool and is not needed to play. See section 13.


4. GOAL, WINNING AND LOSING
---------------------------
Goal
  Grow from the Back room to the Nightclub and then to the Casino, and
  make your venue the number one in the city.

  Back room -> Nightclub:
    - complete the Back room goals: first renovation, second game table
    - reputation 45 or higher
    - $6,000 or more

  Nightclub -> Casino:
    - complete the Nightclub goal: 5 nights in a row without a raid
    - reputation 70 or higher
    - $15,000 or more

  Top goal
    - Become number one in the city and earn the title "King of the
      Harbor". Later goals include staying first for 7 nights, hosting
      3 whales, and opening every room that fits (the restaurant, kitchen
      and terrace are optional).

Completion
  After night 60 a career summary appears. From there you may play the
  one-time farewell night "Last call" and/or choose "Keep playing" to
  continue without a limit. A 60-night campaign normally takes many
  sessions; the first 5-10 minutes are covered in section 5.

Losing
  The game ends in two ways:
    - an inescapable police raid (you can try a bribe, the secret exit if
      available, or a lawyer; failing all options ends the game), or
    - unpaid debts: after three missed installments in a row your debts are seized
      and the game ends.
  No raid can happen in the first three nights. Raid chance depends on
  your current heat and can change during the night as heat changes.
  If you lose, "Try again" returns you once per game to the first morning
  of the venue you are currently in.

New game options
  New game automatically chooses a free save slot (if all three slots are
  full, it asks which slot to overwrite first) and then asks for one of
  three difficulties:
    - Quiet street: nightly heat -20%
    - Harbor: normal heat and rent (recommended for a first session)
    - Hot summer: nightly heat +40%, rent +25%
  Starting cash, goals and event costs are the same on all difficulties.


5. YOUR FIRST SESSION (5-10 MINUTES)
------------------------------------
This short plan shows everything needed to understand the loop.

  0-1 min - Start
    Choose New game; it takes a free save slot, then choose Harbor (or
    Quiet street). You begin on the city map with $3,000. Click the Back
    room and choose "Buy for $1,500".

  1-3 min - Prepare the first night
    The first night is guided step by step:
    1. Buy a game table from the shop and place it in the hall.
    2. Assign your free apprentice dealer to the table.
    3. Make sure guests can reach the table.
    4. Press OPEN DOORS.

  3-5 min - Play the first night
    A night lasts 75 seconds at 1x speed. Guests arrive and play. Watch
    for problem icons (for example a drunk guest, a fight, a breakdown or
    a cheater): click an icon to send the nearest suitable employee.
    Space pauses, 1/2/3 change speed. You can also use your night moves
    (drinks, higher limit, quiet hour), choose a poster, or close early.

  5-6 min - Read the morning report
    The night ledger shows what you earned, what you paid, and why guests
    left or the night went badly. Close it to return to the next morning.

  6-10 min - Take the next step
    Use the money from the first night to place a second table, start the
    first renovation, open a room, adjust a table rule or payout, or hire
    staff. The goal panel always shows what the next venue needs. The game
    saves automatically every morning and around every night, so you can
    stop after a few nights and continue later.


6. SAVES AND RESTART
--------------------
- There are three save slots. The game saves automatically every morning,
  before and after each night, and when returning to the menu or quitting.
- Main menu > Saves lets you inspect, load or start in a slot. The pause
  menu can also save and load during day, map or report phases.
- A backup copy of the previous save is kept; if the main file is damaged,
  the backup is offered on load.
- Each slot keeps the first morning of the current venue, which "Try again"
  uses once per game after a loss.
- Leaving during a night returns you to that same evening, not to the
  previous morning.


7. ASSETS NOT CREATED BY THE TEAM
----------------------------------
Full details and licence notes are in CREDITS.md.

Sounds
- Most sounds are generated by the team's own code at runtime
  (Assets/Scripts/Sfx.cs and Assets/Scripts/SoundKit.cs). There is no
  music in the game; the music folders are empty and no licensed tracks
  are included.
- Card, chip and dice recordings: "Casino Audio 1.1" by Kenney
  (Kenney Vleugels), CC0 1.0.
  Source : https://kenney.nl/assets/casino-audio
  Licence: http://creativecommons.org/publicdomain/zero/1.0/
  Processed by Tools/make_sounds.py into Assets/Resources/Audio.
- Crowd, fight, jackpot, tombala and snow-wind recordings: Freesound,
  each CC0 1.0 (https://freesound.org). Individual source pages:
    cheer   : https://freesound.org/s/752709/ (Nox_Sound)
              https://freesound.org/s/863035/ (Robo9418)
              https://freesound.org/s/859009/ (ElevatorFan2020)
    ooh     : https://freesound.org/s/870652/ (CHallSmith)
              https://freesound.org/s/264499/ (noah0189)
    queue   : https://freesound.org/s/653920/ (IENBA)
    fight   : https://freesound.org/s/438342/ (craigsmith)
              https://freesound.org/s/208791/ (uEffects)
    jackpot : https://freesound.org/s/438203/ (craigsmith)
              https://freesound.org/s/320006/ (DisasterServices)
    tombala : https://freesound.org/s/655042/ (juanstrydom2002)
              https://freesound.org/s/245397/ (Cymeon)
    snowwind: https://freesound.org/s/473816/ (guyburns)
  Processed by Tools/make_sounds.py.

Fonts
- Inter (Regular and SemiBold), copyright 2019 The Inter project authors.
  SIL Open Font License 1.1: http://scripts.sil.org/OFL
- Bitter (Bold), copyright 2011 The Bitter Project Authors
  (https://github.com/solmatas/BitterPro). SIL Open Font License 1.1;
  full text: Assets/Resources/UI/Bitter-OFL.txt.

Pictures, models and icons
- Textures in Assets/Resources/Tex: drawn by the team's own script
  Tools/make_textures.py. Paper and print-dot UI textures: drawn by
  Tools/make_paper.py.
- Furniture and machine models: made in Blender by the team's own scripts
  (Tools/make_item_models.py, Tools/item_models, Tools/make_stage_props.py).
- Icons in Assets/Resources/Icons: rendered in Blender by the team's own
  script Tools/make_icons.py.
- Character models: the 179 figures in Assets/Resources/Models/People
  were made by the team in Blender for this project. The hand models in
  Assets/Resources/Models/Hands.bytes are generated by Tools/el_modeli.py.

Code and engine
- Game code was written for this project (with AI assistance as declared
  in section 11).
- Engine: Unity 6000.7.0f1 and Unity's own packages (Universal Render
  Pipeline, Input System). No third-party code library is listed in
  CREDITS.md.


8. HELP FROM OUTSIDE THE GROUP, TUTORIALS AND SITES
---------------------------------------------------
Help from outside the group
  Four playtesters (Emir, Ecren, Yaren and Can) played the game and told us
  what confused them or looked wrong. Their notes became a 42-item report.
  They did not write code, art or text. The five team members did the
  design, code, art and balancing, with the AI assistance declared in
  section 11.

Tutorials and videos
  The game is not based on a tutorial project. We watched two stock videos
  to time the dealer's hand movements; they are not in the game:
    https://mixkit.co/free-stock-video/cards-being-dealt-at-a-poker-table-100440/
    https://mixkit.co/free-stock-video/deck-of-cards-being-shuffled-100384/

Reference and asset sites recorded in the repository
    Kenney (Casino Audio) ......... https://kenney.nl/assets/casino-audio
    Freesound (CC0 recordings) .... https://freesound.org
    Creative Commons CC0 1.0 ......
      http://creativecommons.org/publicdomain/zero/1.0/
    SIL Open Font License 1.1 ..... http://scripts.sil.org/OFL
    Bitter project ................ https://github.com/solmatas/BitterPro
    FezaPlugin (agent skills) ..... https://github.com/feza-co/FezaPlugin
    Project repository ............ https://github.com/tunadeniz1304/216oyun
    Live work map ................. https://house-edge-yol.vercel.app


9. KNOWN BUGS AND LIMITATIONS
-----------------------------
Current limitations
- After a page reload, the photo in the morning newspaper can show the menu
  casino behind your own room. It is only a picture; the save is correct.
- The first WebGL load is slow on a slow connection. Audio is synthesized on
  first use and may cause a short hitch.
- Four playtesters played informally. A structured playtest is
  planned for the final submission.
- Cash keeps piling up for a player who does well, and final results vary
  widely between runs.
- The game is large; the later venues introduce many systems at once, so
  the first morning in the Nightclub or Casino can feel dense.
- A 60-night campaign takes many sessions; one night is a short session.
- No music is included. The music player works, but no licensed tracks
  have been chosen.

Browser test, desktop Chrome, 30 December 2026
- New game -> first night -> report -> day 2 -> page reload -> Continue:
  night number, cash and reputation were the same after the reload.
- Losing: a raid ended the game, the career page opened, and Try again
  returned to the first morning.
- Finishing: the end of night 60 opened the career page, and Keep playing
  continued into night 61. The save also survived a reload there.
  For the raid and night 60 we used the developer menu to jump ahead.
- No crash was seen in normal play. One crash came from the developer-only
  "Ready" button, which fills a whole casino in one click and used up the
  browser memory. Players do not need this menu. The save was not damaged,
  and opening the casino normally worked.
- A full casino played night after night has not been tested in the browser
  yet.
- Not tested yet: Firefox and small screens.

Automatic tests
- The last full run (28 December 2026): 6,157 EditMode tests, 6,153 passed,
  0 failed. Later changes ran the core tests and the tests of the changed
  area.

To report a bug or see the current work list, open an issue at the
repository.


10. NOTES FOR GRADING
---------------------
- Repository: https://github.com/tunadeniz1304/216oyun
- To open the project: install Unity 6000.7.0f1, open the repository
  folder in Unity Hub, open Assets/Scenes/Casino.unity and press Play.
  The scene is generated by Assets/Editor/CasinoSetup.cs
  (menu: Casino > Kurulumu Yenile).
- The WebGL port and its build menu are on the branch teslim-m3-webgl.
  To make a WebGL build in Unity there: Casino > WebGL Derlemesi. Batch:
  Casino.EditorTools.WebGLBuild.Batch. Output: Builds/HouseEdge-WebGL/.
  Public production link: https://house-edge-webgl.vercel.app
- To make a Windows build in Unity (local backup): Casino > Windows
  Derlemesi. Output: Builds/HouseEdge-Windows/. A limited demo build is
  under Casino > Windows Demo Derlemesi.
- An earlier 2D prototype version of the project is kept in the Git
  history; current main is the 3D isometric prototype described here.
- Most design and balancing documents (docs/KARARLAR.md, docs/DECISIONS.md,
  docs/DENGE.md, docs/MASTER.md, docs/OLAYLAR.md) are in Turkish. This
  ReadMe, CREDITS.md and the design summary are in English because the
  game interface is English. The Milestone 3 design summary is also
  delivered as PDF and Word with this submission.
- The game has one public mode. The older 7 Nights, Back Room and Free
  Mode code is kept for compatibility; it is reachable only from the
  developer menu and is not part of the Milestone 3 tycoon mode.


11. AI USE
----------
- Claude Code (Anthropic) was used throughout the project. It wrote much of
  the code and helped with documents, reviews, tests and ideas.
- ElevenLabs generated the narration and the music of the demo video.
- The narrator of the product video is a computer-generated voice
  (Qwen3-TTS and Chatterbox). Its music is "Faster Does It" by Kevin
  MacLeod (incompetech.com), licence CC BY 4.0. The last scene uses about 20
  seconds of a recording of the theme from "The Godfather", composed by Nino
  Rota. This music is not ours; rights belong to their holders.
- None of these voices or music tracks are in the game.
- The team chose the design, made and recorded the decisions, selected which
  findings to act on, and checked the results. AI assistance was also used
  to draft this ReadMe and the design summary.


12. HOW WE WORKED
-----------------
Our goal was to let five people work at the same time without blocking each
other, and to use AI tools well. We built our own process for this.

Where the work came from
  1. Playtest feedback. Four playtesters played the game. Their notes, with
     8 photos, became a report of 42 items, dated 26 December 2026.
  2. Our own play sessions. For example, one full 60-night game played by
     hand gave 5 fixes.
  3. game-review, a skill we made for Claude Code. An AI agent plays the
     game and checks it against HCI rules (heuristic evaluation). Each
     finding has a screenshot, a reason and a suggestion.
  4. game-enhance, a skill we made for Claude Code. It looks for things the
     game does not have yet. It studies the game, similar games and real
     places on the web, and proposes new ideas. One run gave 141 ideas and
     we accepted 24.
  The skills are in the repository under .claude/skills. The review skill
  grew out of FezaPlugin: https://github.com/feza-co/FezaPlugin

Human in the loop
  The output of these skills never went straight into the game. We read the
  findings and ideas one by one, removed the wrong or unnecessary ones, and
  turned the rest into GitHub issues ordered by dependency. Example: we
  judged 25 of the 42 playtest items correct. Two were already covered, and
  the other 23 became 12 issues (#775 to #786). All 12 are finished.

The duty system and the shared pool
  We worked with a shared pool of Claude Code agents. Tools/nobet.py runs
  the "duty" (nobet in Turkish):
  - A member who opens the project joins the duty and is shown as online.
  - A free member automatically gets the ready issue that blocks the most
    other work. The issue is assigned and a branch is opened, so two people
    cannot take the same task.
  - If a member is away for two hours, the task moves to the next person,
    who continues from the same branch.
  - When a task is finished, the next one is given automatically.

The live board
  https://house-edge-yol.vercel.app is built automatically from the GitHub
  issues. It shows finished tasks, who is working on what, what is next and
  which task waits for which. On 30 December 2026 it shows 449 finished
  tasks.

Waves, checks and decisions
  - Work came in 16 waves. After a wave we checked the results, played the
    game and planned the next wave.
  - One issue, one branch, one pull request. Our rule is to take the latest
    main version and pass the core tests before merging.
  - Design decisions are written in docs/KARARLAR.md. If two documents
    disagree, that file is correct.
  - All five members have merged work in the history.


13. DEVELOPER MENU, DEMO MODE AND TEST TOOLS
--------------------------------------------
A full game takes 60 nights. To test a late feature we did not want to play
for hours, so we built our own tools into the project.

Developer menu
  Open: Ctrl + Shift + F1 in any version, or F1 in the Unity Editor. It can
  also help while grading, for example to see a later venue quickly. Use a
  new save slot, because it changes the game you are playing.
  - Venues & Nights: go to any venue, empty or furnished ("Ready"). Jump to
    night 1, 15, 30, 59, 60 or the Last call. Open or end a night at once.
  - Stats & Money: set cash, reputation, heat, mood and trust. Open all
    rooms, repair or break all machines, place any item.
  - Live Triggers: call a whale, a VIP, a cheat or a plainclothes police
    officer. Start a raid, a robbery or a gala, or send a bus or a taxi.
  - Events & Rooms: start any event card, open or close any room.
  - Systems: every system adds its own test buttons here. There is also a
    search box, so a new feature can be tried in seconds.
  Our rule: a new feature is not finished until it can be tried from this
  menu.
  Known problem: in the browser version, "Ready" for the casino can use up
  the memory. Use "Empty", or go to the nightclub instead.

Demo mode
  Demo mode limits the game to the first venue. When you are ready to
  open the Nightclub, the map shows "Demo ends here". It can be switched on
  in the developer menu, or built as a separate small version with
  Casino > Windows Demo Derlemesi. A save from the demo continues in the
  full game. It gives new players a short version with a clear end.

Balance bots
  Bots with different habits (careful, balanced, greedy, careless) play whole
  60-night games without graphics, using the same rules as the player. We
  compare the results before and after a balance change (docs/DENGE.md).
  Menu: Casino > Denge Botu.

Automatic tests and galleries
  EditMode tests check the rules, the saves and the first night. "Gallery"
  tools in the Casino menu open a screen in the Editor and save pictures of
  it, so a visual change can be checked before and after.


14. CREDITS
-----------
House Edge was made by Ahmet Karakoyun, Berke Kuş, Tuna Deniz,
Barış Taylan Ayduğan and Berke Önç.
Engine: Unity 6000.7.0f1 with Universal Render Pipeline and Input System.
For the full asset, licence and sound source list, see CREDITS.md.
