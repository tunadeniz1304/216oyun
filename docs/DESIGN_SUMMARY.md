# House Edge: Design Summary

SENG216, Fall 2026. Milestone 3, 30 December 2026. Group 3: Ahmet Karakoyun, Berke Kuş, Tuna Deniz, Berke Önç, Barış Taylan Ayduğan. Play: house-edge-webgl.vercel.app. Code: github.com/tunadeniz1304/216oyun

## 1. Design goals and core mechanics

House Edge is a single-player casino management game set in a harbor city in the 1980s. You start with $3,000, buy one back room and try to own the biggest casino in the city. You never place a bet yourself.

**Core mechanic: setting the house edge.** Tables have house rules and machines have payouts. A harsher rule earns more per bet, but it lowers mood, reputation and trust, so fewer guests come. From the Nightclub on, keeping over 10% of the bets on average also raises Heat, the attention of the police. During the night, one click sends an employee to trouble, and event cards ask for quick decisions.

**Goals.** Every choice should have a cost. The morning report should explain every result. Three venues should add new challenges. The place should feel like the player's own.

## 2. Changes since Milestone 2

| M2 finding and plan | Digital prototype | Why |
| --- | --- | --- |
| G1: street cheating was almost free. Plan: harder penalties. | Revised. Street scenario and player cheating removed. | It was a second game. In our simulation the first venue came only around night 8 to 10. |
| G4, F4: the Back Room was too easy. Plan: higher target, rent rising each night. | Revised. Base rent rises by venue. Moving up needs cash, reputation and venue goals together. | One cash target let players win without decisions. |
| G5, F4: rigging on the last night had no price. Plan: final inspection. | Revised. Rigging removed. In M2 a raid came at Heat 100. Now, from night 4, Heat of 30 or more gives a raid chance every night, and it grows with Heat. | Risk builds up slowly. After night 3, no night is safe to abuse. |
| G6, F5: some cards had one best option. Plan: a price for every option. | Revised with new cards that show costs, and chances when the result is uncertain. Balancing continues. | Both persona agents picked the same free options. |
| G7, G8, F6: unclear rules, no human tests. | Done in part. Guided first night. Four playtesters played; their notes led to 12 finished tasks. | We needed confusion from real players. |

We also added two more venues, trouble icons at night, and a 3D scene instead of 2D sprites.

## 3. Implementation and gameplay loop

**Day: plan** (buy, place, set rules, hire) → **Night: run** (75 seconds, trouble, cards) → **Closing: pay** (rent, wages, loans) → **Report: learn** (results and reasons)

The report leads to the next day. Reputation, cash and venue goals open the next venue. A raid you cannot escape or seized debt ends the game. After night 60 a career page closes the campaign.

| GameObject or system | Main scripts | Job |
| --- | --- | --- |
| House Edge | GameRunner, Game, Tuning | Phases, resources and main balance numbers |
| World, Build | World, LayoutData, BuildController, NavGrid | Items, rooms, paths, placement and undo |
| Crowd | Crowd, Agent, PersonFigure | Guests and staff |
| Night logic | NightSim, NightShift, HouseEdge, Heat | Guests, bets, income and raids; shared with tests and bots |
| Hud | TycoonHud, ReportScreen | Panels, cards, guided first night and report |
| Saving | Saves | Three slots, automatic saving and a backup |

There is one scene, Casino.unity, built by an editor script. Features such as loans, staff and weather are separate GameSystem classes, about 100 in total, that the game finds automatically. A developer menu (Ctrl+Shift+F1) jumps to any venue, night or event, so late features can be tested in seconds.

## 4. Task breakdown and progress tracking

| Member | Responsibility | Board tasks | Merged PRs |
| --- | --- | --- | --- |
| Ahmet Karakoyun | Game core, saving, economy, Heat and raids, staff screen | 136 | 158 |
| Berke Kuş | Guests and staff, events, debt, rivals, casino venue | 113 | 130 |
| Tuna Deniz | First night, map, rooms, goals, nightclub, balance bot | 75 | 275 |
| Berke Önç | Credit rating, old venues, weather, security room, machines | 66 | 76 |
| Barış Taylan Ayduğan | Interface, settings, sound, newspaper, main menu, playtest notes | 55 | 67 |

Our rule for planned tasks was one issue, one branch and one pull request. Other pull requests cover earlier and smaller work. Issues came from playtests, our own play and two Claude Code skills we made, game-review and game-enhance. We checked every finding by hand and ordered the accepted ones by dependency. Our duty tool gave each free member the task that blocked the most work. A live board, house-edge-yol.vercel.app, showed progress: 449 finished tasks in 16 waves. Decisions are in docs/KARARLAR.md.

## 5. Limitations and next steps

| Limitation today | Next step |
| --- | --- |
| Playtests were informal. | Run a structured playtest with set tasks and report the results. |
| Good players collect too much cash late in the game. | Raise late costs and measure again with the balance bots. |
| The later venues introduce many systems at once. | Test their guides with new players and shorten them. |
| A full casino is not yet tested over many nights in the browser. Firefox is not tested. | Finish a campaign in Chrome and Firefox and measure memory use. |
| No music in the game. | Add clearly licensed tracks or keep only sound effects. |

**AI use.** Claude Code wrote much of the code and helped with documents, reviews and ideas. The team chose the design, approved the decisions and checked the results. The ReadMe lists all assets, outside help and AI use.
