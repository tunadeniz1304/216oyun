# House Edge: Design Summary

SENG216 Introduction to Game Design and Development, Fall 2026. Milestone 3, playable digital prototype. State of the project: 29 December 2026.

Team: Ahmet Karakoyun, Berke Kuş, Tuna Deniz, Barış Taylan Ayduğan, Berke Önç.

## 1. The game

House Edge is a single-player management game for Windows, made with Unity 6000.7.0f1. It is set in a fictional harbor city in the 1980s. You start with $3,000 and the back room of a coffee house, and try to grow it into the biggest casino in the city.

You never gamble yourself. You buy the tables, set their rules, hire the staff and deal with trouble while the guests play. The question behind every decision is the same: how much can the house take before guests leave or the police arrive?

**Target player:** someone aged 18 to 30 who likes management games such as Game Dev Tycoon and Two Point Hospital, and plays in sessions of 30 to 60 minutes.

## 2. Design goals

| Goal | How the game serves it |
| --- | --- |
| Meaningful decisions every night | Harsher rules earn more per hand but cost trust, reputation and heat. Event cards show the price of each choice. |
| Understand why the house wins | The player sets the house edge and then reads the result in the night report. |
| Challenge that grows with skill | Three venues, each with new games, rooms, guests and dangers. Three difficulty levels change heat and rent. |
| A place that feels like your own | Free placement of furniture, rooms, wall and floor styles, and a name for the sign. |
| Fair, readable conflict | Raid and robbery chances are shown on screen. The report names the reason for a loss. |
| Always a next step | Goals for the current venue and the conditions for the next one stay visible. |

Gambling is a sensitive theme. There is no real money and nothing to buy, the player is always on the house's side, and the game states that it is fiction and does not encourage real gambling.

## 3. Core gameplay loop

![Core gameplay loop](gorseller/core-loop.png)

*Figure 1: The night loop feeds the growth loop. Event cards can also appear during the day.*

A night lasts about 75 seconds at normal speed and can be paused or played at 2x and 3x. What the player earns or loses at night decides what they can build the next day.

## 4. Mechanics and rules

**Resources.** Cash, reputation, heat (police attention), guest satisfaction and customer trust.

**By day** the player buys and places games and furniture, chooses the rule or payout of each game, opens rooms, renovates, hires and trains staff, and takes or repays loans.

**By night** guests arrive, choose games and win or lose. Problems such as fights, breakdowns, drunk guests and cheaters appear as icons. Clicking one sends the nearest suitable employee. The player can also raise the limit, offer a round of drinks or close early.

**Moving up.** To open the nightclub, the player finishes the goals of the back room and has 45 reputation and $6,000. To open the casino, the player finishes the goals of the nightclub and has 70 reputation and $15,000.

**Progress and end.** After night 60 the game shows a career summary. The player can then play one farewell night, "Last call", and continue without a limit. The highest goal is to become number one in the city.

**Losing.** The game ends after a police raid that the player cannot escape, or after three missed loan payments. Raids cannot happen in the first three nights.

**Restarting.** "Try again" returns the player, once per game, to the first morning in the current venue. There are three save slots, and the game saves by itself every morning and around every night.

**Content today:** 3 venues, 25 casino games, 15 room types and 52 events.

## 5. Changes since Milestone 2

The Milestone 2 design is the design document v0.3 (11 December 2026). Later decisions are recorded in `docs/DECISIONS.md` and `docs/KARARLAR.md`.

| Milestone 2 design | Digital prototype | Reason |
| --- | --- | --- |
| The player gambles and cheats on the street during nights 1 to 5, and can sit at tables later | Removed. The player only runs the venue. | Two roles meant building two games. In our simulation the first venue came only around night 8 to 10, so the main promise of the game started too late. |
| 2D isometric sprites | Flat-colored 3D | We already had a working 3D version. Returning to 2D meant making all the art again. |
| Staff are dragged to problems | One click sends the nearest suitable employee | The choice stays, with less handling during a short night. |
| Furniture can be placed and upgraded at night | Building only by day | It separates planning from reacting. |
| Hidden cheating switch on tables, character creation, clothes and prestige, decor themes, staff morale | Shelved | To keep the scope realistic. The full list and what each item would need are kept in `docs/KARARLAR.md`. |
| Furniture moves to the next venue for 10% of its value | Venues start empty, apart from items stored in the box. A manager can keep running the old venue. | Each venue is a fresh layout problem, and earlier work still pays. |
| 9 casino games | 25 games, some only in one venue | Each venue should play differently. |
| A raid comes when heat reaches 100 | Every night has a raid chance that grows with heat and changes during the night | Risk builds up step by step instead of at one number, and lowering heat helps at once. |
| Starting money comes from street gambling | The game starts with $3,000 | It replaces the removed street part and leaves room for a first real choice. |

What did not change: the 60-night length, three venues, the five resources, the loop of plan, night, cards and report, and the view that the player is the house.

## 6. Implementation

- **Structure.** Each feature is one class derived from `GameSystem`. The game finds these classes by itself and calls them at fixed moments: day start, night start, every frame of the night, night end and screen building. A new system does not change the main game class. The code is in `Assets/Scripts/Tycoon`, divided into Core, Economy, People, Events, Narration and Venue.
- **Shared values.** Systems do not change each other directly. They add to named values such as comfort, heat gain or rent, and each addition carries its reason, which the interface can show.
- **Simulation.** Night results are calculated apart from the graphics. The same rules run on screen and in our automatic balance bots.
- **Scene.** One Unity scene, `Casino.unity`, is generated by an editor script, so team members do not get scene conflicts.
- **Saving.** Each system stores its own data. Fields are only added, never renamed or removed, so older saves still open.
- **First-time help.** The first night is guided step by step: table, dealer, open the doors. The second and third venues have short, skippable tours. A help window lists the goal and the keys.

## 7. Testing and balance

- **Automatic tests.** On 28 December the full run had 6,157 tests: 6,153 passed and none failed. Each change since then runs the core tests and the tests of the system it touches.
- **Balance bots.** Five bots with different habits each play 100 games of 60 nights. The measurement of 29 December, taken before the last price changes:

| Result over 100 games | Balanced bot | Greedy bot |
| --- | --- | --- |
| Reached the nightclub | 99%, median night 17 | 95%, median night 31 |
| Reached the casino | 98%, median night 33 | 28% |
| Finished 60 nights | 97% | 71% |
| Ended by a raid | 3% | 29% |

- **An example of iteration.** After a new table, "Under and over 7", was added, only 43% of balanced-bot games reached the nightclub in a 30-game test, against 100% without the table. We changed it so that a 7 returns half of the bet, measured again and got back to 100%. A test now checks that the bots can reach the second venue.
- **Playing by hand.** A six-hour session listed 42 points. The team accepted 25 of them, and 23 became 12 new jobs. A full 60-night game on 29 December led to five fixes, including a warning at the door when the safe cannot cover the guests' winnings.

## 8. Teamwork

Work is divided into GitHub issues with a size, required tests and a named reviewer. Each issue has its own branch and pull request, and our rule is that nothing goes to the main branch directly. Roadmap issues and a live map show who is working on what. On 29 December the repository had 534 issues (511 closed), 682 merged pull requests and 3,119 commits, 1,349 of them merges.

| Member | Main areas | Merged pull requests | Commits without merges |
| --- | --- | --- | --- |
| Ahmet Karakoyun | Game core and saving, night economy and report, heat and raids, harbor surroundings, staff screen, balance measurements | 157 | 534 |
| Berke Kuş | People and staff, event system and texts, loans, rivals, casino venue, item model pipeline | 120 | 415 |
| Tuna Deniz | First night, city map, items, rooms and renovation, goals, nightclub, sounds, balance bot | 270 | 410 |
| Berke Önç | Loans and old venues, closing time and the farewell night, weather and seasons, security room and terrace, slot and wheel models, catching cheaters | 74 | 254 |
| Barış Taylan Ayduğan | English interface and settings, sounds, newspaper and cutscenes, stage room, visual theme, main menu | 61 | 154 |

The counts show that everyone contributed. They do not measure effort, because pull requests differ in size.

## 9. Limitations and next steps

| Limitation | Next step |
| --- | --- |
| No structured playtest with people outside the team is recorded. Bots cannot tell us whether the game is fun or clear. | Watch new players start without help, and record what stops them. |
| Money keeps piling up for a player who does well, and final results vary widely. | Tune late-game costs with the bots and with player feedback. |
| The game is large. The later venues introduce many systems at once. | Check the venue tours with new players and shorten the texts. |
| Windows only. There is no public download link yet. | Prepare a link that other students can open, for Windows and macOS or in a browser. |
| No music. The music player works, but no licensed songs have been chosen. | Choose songs with a clear licence, or leave music out. |

## 10. Credits and use of AI

Sounds, fonts, models and tools are listed in `CREDITS.md`. The team used Claude Code, an AI coding assistant by Anthropic, throughout the project. It wrote much of the code and helped with documents, including the first draft of this summary. The team chose the design, wrote and approved the decisions, and reviewed the work.
