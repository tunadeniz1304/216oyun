# Eşleme haritası

Bu dosyayı `Tools/export_ui.py` yazar, elle değiştirme. Sınıf sınıf karşılıklar `migration-map.json` içindedir.

## Ekranlar

Kod sütunu, ekrana özgü parçaları kuran C# dosyalarıdır; en çok sınıfı geçen önde yazar. Yolların başı `Assets/Scripts/`.
Hemen her ekranda olan stil dosyaları satırlarda yazmaz: Large.uss, Hud.uss, Core.uss, DevTools.uss, Events.uss, FirstNight.uss, Goals.uss, Paper.uss, Pause.uss, TableWarnings.uss, Wear.uss.

| Ekran | Sayfa | Stil dosyaları | Kod |
| --- | --- | --- | --- |
| Main menu | `screens/menu.html` | SaveUI.uss | Tycoon/Core/SaveUI.cs, Tycoon/Core/PauseMenu.cs, StoryUI.cs, Tycoon/Core/TycoonHud.cs |
| Settings: Sound | `screens/settings_sound.html` | SaveUI.uss | Tycoon/Core/PauseMenu.cs, Tycoon/Core/SaveUI.cs, Tycoon/Core/TycoonHud.cs, StoryUI.cs, Tycoon/Core/CorePages.cs |
| Settings: Screen | `screens/settings_screen.html` | SaveUI.uss | Tycoon/Core/PauseMenu.cs, Tycoon/Core/SaveUI.cs, Tycoon/Core/TycoonHud.cs, StoryUI.cs, Tycoon/Core/CorePages.cs |
| Settings: Play | `screens/settings_play.html` | SaveUI.uss | Tycoon/Core/PauseMenu.cs, Tycoon/Core/SaveUI.cs, Tycoon/Core/TycoonHud.cs, StoryUI.cs, Tycoon/Core/CorePages.cs |
| New game | `screens/new_game.html` | SaveUI.uss | Tycoon/Core/SaveUI.cs, Tycoon/Core/PauseMenu.cs, Tycoon/Core/TycoonHud.cs, StoryUI.cs |
| City map | `screens/map.html` | CityMap.uss | Tycoon/Venue/CityMap.cs, Tycoon/Economy/OldVenuesView.cs, Tycoon/Economy/Rivals.cs, StoryUI.cs, Tycoon/Core/TycoonHud.cs, Tycoon/Core/BuildTrial.cs |
| First day | `screens/first_day.html` | yalnız ortak olanlar | Tycoon/Venue/GuideView.cs, Tycoon/Economy/GoalsView.cs, Hud.cs, Tycoon/Core/TycoonHud.cs, Tycoon/Narration/PhotoMode.cs, Tycoon/Economy/ReportScreen.cs |
| Day, heat 10 | `screens/day_heat10.html` | yalnız ortak olanlar | Tycoon/Economy/GoalsView.cs, Hud.cs, Tycoon/Venue/GuideView.cs, Tycoon/Venue/RoomPanel.cs |
| Day, heat 45 | `screens/day_heat45.html` | yalnız ortak olanlar | Tycoon/Economy/GoalsView.cs, Hud.cs, Tycoon/Venue/GuideView.cs, Tycoon/Venue/RoomPanel.cs |
| Day, heat 85 | `screens/day_heat85.html` | yalnız ortak olanlar | Tycoon/Economy/GoalsView.cs, Hud.cs, Tycoon/Venue/GuideView.cs, Tycoon/Venue/RoomPanel.cs |
| Shop: Tables | `screens/shop_tables.html` | yalnız ortak olanlar | Tycoon/Economy/GoalsView.cs, Hud.cs, Tycoon/Venue/GuideView.cs, Tycoon/Venue/RoomPanel.cs |
| Shop: Machines | `screens/shop_machines.html` | yalnız ortak olanlar | Tycoon/Economy/GoalsView.cs, Tycoon/Venue/GuideView.cs |
| Shop: Bar and seating | `screens/shop_bar_seating.html` | yalnız ortak olanlar | Tycoon/Economy/GoalsView.cs, Tycoon/Venue/GuideView.cs |
| Shop: Decor | `screens/shop_decor.html` | yalnız ortak olanlar | Tycoon/Economy/GoalsView.cs, Tycoon/Venue/GuideView.cs |
| Shop: Equipment | `screens/shop_equipment.html` | yalnız ortak olanlar | Tycoon/Economy/GoalsView.cs, Hud.cs, Tycoon/Venue/GuideView.cs, Tycoon/Venue/RoomPanel.cs |
| Shop: Floors and walls | `screens/shop_floors_walls.html` | yalnız ortak olanlar | Tycoon/Economy/GoalsView.cs, Tycoon/Venue/GuideView.cs, Hud.cs |
| Item panel | `screens/item.html` | Staff.uss, EdgePanel.uss, VenueStats.uss | Tycoon/Economy/EdgePanel.cs, Hud.cs, Tycoon/Economy/GoalsView.cs, Tycoon/Venue/WearPanel.cs, Tycoon/People/StaffPanel.cs, Tycoon/Venue/GuideView.cs |
| Staff | `screens/staff.html` | Staff.uss | Tycoon/People/StaffPanel.cs, Tycoon/Venue/MoveView.cs, Tycoon/Core/TycoonHud.cs, Hud.cs, Tycoon/Events/EventView.cs, Tycoon/Venue/GuideView.cs |
| Hire | `screens/hire.html` | Staff.uss | Tycoon/People/StaffPanel.cs, Tycoon/Venue/GuideView.cs, Tycoon/Core/TycoonHud.cs, Tycoon/Venue/MoveView.cs, Tycoon/Venue/RoomPanel.cs, Tycoon/Venue/CityMap.cs |
| Rooms | `screens/rooms.html` | Rooms.uss | Tycoon/Venue/RoomPanel.cs, Tycoon/Core/TycoonHud.cs, Tycoon/Venue/RoomPlaces.cs, Tycoon/Venue/GuideView.cs, Tycoon/People/StaffPanel.cs, Tycoon/Venue/CityMap.cs |
| Venue | `screens/venue.html` | VenueStats.uss | Tycoon/Venue/VenuePanel.cs, Tycoon/Venue/WearPanel.cs, Tycoon/Venue/HouseWay.cs, Tycoon/Venue/VenueStats.cs, Tycoon/Core/TycoonHud.cs, Tycoon/Economy/GoalsView.cs |
| Venue look | `screens/venue_look.html` | VenueStats.uss | Tycoon/Venue/BrandPanel.cs, Tycoon/Venue/VenuePanel.cs, Tycoon/Core/TycoonHud.cs, Hud.cs, Tycoon/Core/SaveUI.cs, Tycoon/Core/PauseMenu.cs |
| Loans | `screens/loans.html` | Debt.uss | Tycoon/Economy/LoanView.cs, Tycoon/Core/TycoonHud.cs, Hud.cs, Tycoon/Core/SaveUI.cs, Tycoon/Core/PauseMenu.cs |
| Ranking | `screens/ranking.html` | Rivals.uss | Tycoon/Economy/RankingView.cs, Tycoon/Core/TycoonHud.cs, Hud.cs, Tycoon/Core/SaveUI.cs, Tycoon/Core/PauseMenu.cs |
| Stats | `screens/stats.html` | Report.uss, Career.uss | Tycoon/Core/NightsView.cs, Tycoon/Core/CareerPage.cs, Tycoon/Core/TycoonHud.cs, Hud.cs, Tycoon/Core/SaveUI.cs, Tycoon/Core/PauseMenu.cs |
| Help | `screens/help.html` | yalnız ortak olanlar | Hud.cs, Tycoon/Core/TycoonHud.cs, Tycoon/People/StaffPanel.cs, StoryUI.cs |
| Event card | `screens/event.html` | yalnız ortak olanlar | Tycoon/Events/EventView.cs, Tycoon/Core/TycoonHud.cs, Hud.cs |
| Event result | `screens/event_result.html` | yalnız ortak olanlar | Tycoon/Events/EventView.cs, Tycoon/Core/TycoonHud.cs, Hud.cs |
| Night, heat 10 | `screens/night_heat10.html` | EarlyClose.uss, FloorSigns.uss, Police.uss | Tycoon/Events/EventView.cs, StoryUI.cs, Tycoon/Economy/GoalsView.cs, Tycoon/Economy/LightSwitch.cs, Tycoon/Economy/NightMoves.cs, Tycoon/Economy/EarlyClose.cs |
| Night, heat 45 | `screens/night_heat45.html` | EarlyClose.uss, FloorSigns.uss, Police.uss | Tycoon/Events/EventView.cs, Tycoon/Economy/GoalsView.cs, StoryUI.cs, Tycoon/Economy/LightSwitch.cs, Tycoon/Economy/NightMoves.cs, Tycoon/Economy/EarlyClose.cs |
| Night, heat 85 | `screens/night_heat85.html` | EarlyClose.uss, FloorSigns.uss, Police.uss | Tycoon/Events/EventView.cs, Tycoon/Economy/GoalsView.cs, StoryUI.cs, Tycoon/Events/FloorSigns.cs, Tycoon/Economy/LightSwitch.cs, Tycoon/Economy/NightMoves.cs |
| Paused | `screens/pause.html` | EarlyClose.uss, Police.uss | Tycoon/Events/EventView.cs, Tycoon/Core/PauseMenu.cs, Tycoon/Core/SaveUI.cs, StoryUI.cs, Tycoon/Core/TycoonHud.cs, Tycoon/Economy/LightSwitch.cs |
| Load a save | `screens/load.html` | EarlyClose.uss, Police.uss, SaveUI.uss | Tycoon/Events/EventView.cs, Tycoon/Core/SaveUI.cs, Tycoon/Core/PauseMenu.cs, Tycoon/Economy/LightSwitch.cs, Tycoon/Economy/NightMoves.cs, Tycoon/Economy/EarlyClose.cs |
| Night report | `screens/report.html` | Report.uss | Tycoon/Economy/ReportScreen.cs, Tycoon/Core/CareerPage.cs, Tycoon/Venue/VenuePanel.cs, Tycoon/Economy/GoalsView.cs, StoryUI.cs, Tycoon/Core/SaveUI.cs |
| Casino, day | `screens/casino.html` | NightPoster.uss | Tycoon/Economy/GoalsView.cs, Tycoon/Narration/PhotoMode.cs, Tycoon/Economy/ReportScreen.cs, Tycoon/Core/Stats.cs, Tycoon/Venue/GuideView.cs, Hud.cs |
| Ending | `screens/ending.html` | Report.uss, Career.uss | Tycoon/Core/CareerPage.cs, Tycoon/Economy/ReportScreen.cs, Tycoon/Venue/VenuePanel.cs, Tycoon/Economy/GoalsView.cs, Tycoon/Narration/PhotoMode.cs, Tycoon/Core/Stats.cs |
| Badges | `screens/badges.html` | Report.uss, Career.uss | Tycoon/Core/CareerPage.cs, Tycoon/Economy/ReportScreen.cs, Tycoon/Venue/VenuePanel.cs, Tycoon/Economy/GoalsView.cs, Tycoon/Narration/PhotoMode.cs, Tycoon/Core/Stats.cs |

## Stil dosyaları

| Web | Oyun | Kural |
| --- | --- | --- |
| `styles/Kit.css` | `Assets/Resources/UI/Kit.uss` | 22 |
| `styles/Large.css` | `Assets/Resources/UI/Tycoon/Large.uss` | 45 |
| `styles/Tokens.css` | `Assets/Resources/UI/Tycoon/Tokens.uss` | 8 |
| `styles/Hud.css` | `Assets/Resources/UI/Hud.uss` | 336 |
| `styles/Core.css` | `Assets/Resources/UI/Tycoon/Core.uss` | 150 |
| `styles/Report.css` | `Assets/Resources/UI/Tycoon/Report.uss` | 102 |
| `styles/Staff.css` | `Assets/Resources/UI/Tycoon/Staff.uss` | 115 |
| `styles/Career.css` | `Assets/Resources/UI/Tycoon/Career.uss` | 45 |
| `styles/CityMap.css` | `Assets/Resources/UI/Tycoon/CityMap.uss` | 79 |
| `styles/Debt.css` | `Assets/Resources/UI/Tycoon/Debt.uss` | 26 |
| `styles/DevTools.css` | `Assets/Resources/UI/Tycoon/DevTools.uss` | 17 |
| `styles/EarlyClose.css` | `Assets/Resources/UI/Tycoon/EarlyClose.uss` | 16 |
| `styles/EdgePanel.css` | `Assets/Resources/UI/Tycoon/EdgePanel.uss` | 16 |
| `styles/Events.css` | `Assets/Resources/UI/Tycoon/Events.uss` | 73 |
| `styles/FirstNight.css` | `Assets/Resources/UI/Tycoon/FirstNight.uss` | 16 |
| `styles/FloorSigns.css` | `Assets/Resources/UI/Tycoon/FloorSigns.uss` | 17 |
| `styles/Goals.css` | `Assets/Resources/UI/Tycoon/Goals.uss` | 45 |
| `styles/Guests.css` | `Assets/Resources/UI/Tycoon/Guests.uss` | 7 |
| `styles/HeatMap.css` | `Assets/Resources/UI/Tycoon/HeatMap.uss` | 6 |
| `styles/Moving.css` | `Assets/Resources/UI/Tycoon/Moving.uss` | 35 |
| `styles/NightPoster.css` | `Assets/Resources/UI/Tycoon/NightPoster.uss` | 16 |
| `styles/OldVenues.css` | `Assets/Resources/UI/Tycoon/OldVenues.uss` | 20 |
| `styles/Paper.css` | `Assets/Resources/UI/Tycoon/Paper.uss` | 16 |
| `styles/Pause.css` | `Assets/Resources/UI/Tycoon/Pause.uss` | 15 |
| `styles/Phone.css` | `Assets/Resources/UI/Tycoon/Phone.uss` | 9 |
| `styles/PhotoMode.css` | `Assets/Resources/UI/Tycoon/PhotoMode.uss` | 15 |
| `styles/Police.css` | `Assets/Resources/UI/Tycoon/Police.uss` | 4 |
| `styles/Raid.css` | `Assets/Resources/UI/Tycoon/Raid.uss` | 6 |
| `styles/Rivals.css` | `Assets/Resources/UI/Tycoon/Rivals.uss` | 24 |
| `styles/Rooms.css` | `Assets/Resources/UI/Tycoon/Rooms.uss` | 80 |
| `styles/SaveUI.css` | `Assets/Resources/UI/Tycoon/SaveUI.uss` | 46 |
| `styles/Scene.css` | `Assets/Resources/UI/Tycoon/Scene.uss` | 17 |
| `styles/SecretExit.css` | `Assets/Resources/UI/Tycoon/SecretExit.uss` | 6 |
| `styles/Storage.css` | `Assets/Resources/UI/Tycoon/Storage.uss` | 8 |
| `styles/TableWarnings.css` | `Assets/Resources/UI/Tycoon/TableWarnings.uss` | 3 |
| `styles/UiKit.css` | `Assets/Resources/UI/Tycoon/UiKit.uss` | 9 |
| `styles/VenueIntro.css` | `Assets/Resources/UI/Tycoon/VenueIntro.uss` | 11 |
| `styles/VenueStats.css` | `Assets/Resources/UI/Tycoon/VenueStats.uss` | 79 |
| `styles/Wear.css` | `Assets/Resources/UI/Tycoon/Wear.uss` | 38 |

## Özellikler

Adı değişmeyen özellik aynen geçer.

| Unity | Web |
| --- | --- |
| `-unity-font-definition: resource("UI/Bitter-Bold")` | `font-family: "Bitter-Bold"` |
| `-unity-text-align: middle-center` | `text-align: center; --valign: center` |
| `-unity-font-style: bold` | `font-weight: 700; font-style: normal` |
| `-unity-background-scale-mode: scale-to-fit` | `background-size: contain` |
| `background-image: resource("UI/Sprites/Button")` | `--sprite: var(--sprite-Button)` |
| `letter-spacing: 12px` | `letter-spacing: 0.12em` (Unity'de yazı boyunun yüzdesidir) |
| `-unity-background-image-tint-color` | `--tint` |
| `-unity-text-outline-width` | `-webkit-text-stroke-width` |
| `-unity-text-outline-color` | `-webkit-text-stroke-color` |
| `-unity-text-generator` | `--unity-text-generator` |
| `Label` seçicisi | `u-label` |
| `:disabled` | `[disabled]` |
