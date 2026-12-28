using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Çalışanlara yardım eden altı eşya (#999): F1'den konur, sonra her etki süren gecede denenir. Resimler Builds/help_*.png.
    public static class StaffHelpGallery
    {
        [MenuItem("Casino/Çalışanlara Yardım Galerisi")]
        public static void Run() => PlayGallery.Run("YARDIM", Walk);

        static Game G => Game.I;
        static Events Events => G.Find<Events>();
        static void Shot(string name) => PlayGallery.Shot("help_" + name);
        static PlacedItem Of(string type) => World.I.items.Values.FirstOrDefault(i => i.data.type == type);
        static void Look(Vector3 at, float size) { IsoCamera.I.target = at; IsoCamera.I.size = size; }
        static Agent Worker(Role r) => Crowd.I.all.Find(a => a && a.worker != null && a.worker.Role == r && !a.wantsOut);

        static IEnumerator Walk()
        {
            GameRunner.I.StartNew(); yield return 5;
            G.Core.seed = 7;
            G.Find<Moving>().Jump(2); yield return 5; IntroStage.I.End();
            G.Find<FirstNight>().Again(false); G.Find<FirstNight>().EndTour(); G.Find<Renovation>().DoAll(); ClubVenue.Furnish(G);
            G.Set(Stat.Cash, 90000, "Test"); yield return 40;
            var shop = G.Find<ItemShop>();
            // büyük salon boşaltılır: eşyalar ve arabanın yolu görünsün
            var hall = HallPlan.Hall(World.I.data);
            World.I.RemoveAll(World.I.data.items.Where(i => i.host == 0 && hall.Contains(new Vector2(i.x, i.z)) || i.type is "roulette" or "slot").Select(i => i.id).ToHashSet()); yield return 5;
            var bar = Of("bar"); Check(bar, "bar yok"); if (!bar) yield break;
            var by = new Vector2(Mathf.Clamp(bar.data.x, hall.xMin + 1, hall.xMax - 1), Mathf.Clamp(bar.data.z, hall.yMin + 1, hall.yMax - 1));
            Debug.Log($"YARDIM salon {hall}, bar {bar.data.x:0.0} {bar.data.z:0.0}, yanı {by}");
            var mid = hall.center;
            foreach (var (type, x, z) in new[] { ("roulette", mid.x - 2, mid.y + 1.5f), ("blackjack", mid.x + 2.5f, mid.y + 1.5f), ("slot", mid.x - 3, hall.yMax - 1), ("slot", mid.x - 1.8f, hall.yMax - 1), ("poker", by.x, by.y + 1) })
                Near(type, new Vector2(x, z), null);
            foreach (var role in new[] { Role.Janitor, Role.Technician }) if (!G.Find<Staff>().Has(role)) G.Find<Staff>().ForceHire(role);
            G.Find<Staff>().FillTables(); yield return 20;

            // ---------- F1 düğmesinin koyduğu yer ----------
            foreach (var key in StaffHelp.All) { Check(shop.Gift(Catalog.Get(key)), key + " konamadı"); yield return 3; }
            var wheelAt = Of("roulette").data; var slotAt = Of("slot").data;
            Near(StaffHelp.Board, new Vector2(wheelAt.x - 1.9f, wheelAt.z - .6f), Of(StaffHelp.Board)); Near(StaffHelp.Cabinet, new Vector2(slotAt.x - 1.3f, slotAt.z), Of(StaffHelp.Cabinet));
            Near(StaffHelp.Air, by, Of(StaffHelp.Air)); Near(StaffHelp.Scanner, new Vector2(hall.xMin + 1.8f, 0), Of(StaffHelp.Scanner)); Near(StaffHelp.Cart, mid + new Vector2(1, -2), Of(StaffHelp.Cart));
            G.Find<Staff>().FillTables();
            yield return 60;
            Root.style.display = DisplayStyle.None;
            foreach (var key in StaffHelp.All)
            {
                var p = Of(key); Check(p, key + " salonda yok"); if (!p) continue;
                if (G.OutOfUse(p.data) is { } off) Check(false, $"{key} çalışmıyor: {off}");
                Look(p.transform.position + Vector3.up * (key == StaffHelp.Shuffler ? .1f : key is StaffHelp.Board or StaffHelp.Scanner ? 1.4f : .6f), key == StaffHelp.Shuffler ? .8f : 1.7f); yield return 40; Shot(key);
            }
            Root.style.display = DisplayStyle.Flex;
            foreach (var key in new[] { StaffHelp.Cabinet, StaffHelp.Air, StaffHelp.Shuffler })
            {
                Look(Of(key).transform.position, 5); BuildController.I.Select(Of(key)); yield return 40; Shot("panel_" + key); BuildController.I.Select(null);
            }

            // masa taşınınca karıştırıcı da gider
            Debug.Log($"YARDIM keyif {World.I.data.items.Where(i => HouseEdge.Of(i.type) != null).Max(i => Zones.Mood(G, i))}");

            // ---------- gece ----------
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed()); yield return 5;
            var plan = G.Find<NightShift>().Sim.Plan;
            var wheel = Of("roulette"); var card = World.I.items.Values.First(i => StaffHelp.TableUnder(World.I.data, Of(StaffHelp.Shuffler).data)?.id == i.data.id);
            Check(plan.tables.Find(t => t.id == card.data.id).haste > 1, "karıştırıcı masayı hızlandırmadı");
            Check(plan.doorWait > 0, "dedektör kapıyı yavaşlatmadı");
            Debug.Log($"YARDIM kavga {((InstantEvent)Events.Find("1.2")).Chance:0.000}, soygun {RobberyEvent.Risk(G):0.000}, rulet çekimi {plan.tables.Find(t => t.id == wheel.data.id).sight:0.00}");

            var cart = Of(StaffHelp.Cart).GetComponentInChildren<CartTow>();
            float until = G.Clock + 25; float moved = 0, inside = 0; int steps = 0, shots = 0; Vector3 home = Of(StaffHelp.Cart).transform.position;
            bool litter = false, fixing = false, looked = false; float cleaned = -1, repaired = -1;
            while (G.Phase == Phase.Night && G.Clock < 90)
            {
                if (Events.Card is { } asks) { Events.Pick(asks.choices[0].key); Events.Continue(); }
                yield return 1;
                if (cart.By)
                {
                    moved = Mathf.Max(moved, (cart.transform.position - home).magnitude); steps++;
                    if (!World.I.nav.IsFree(new Vector2(cart.transform.position.x, cart.transform.position.z))) inside++;
                    if (shots < 4 && cart.By.body.act == Act.Walk && steps > 40 + shots * 60) { Look(cart.transform.position + Vector3.up * .5f, 1.8f); yield return 12; Shot("cart_walk" + shots++); }
                }
                else if (G.Clock > until && steps == 0) { Check(false, "temizlikçi arabayı almadı"); until = float.MaxValue; }
                if (!litter && steps > 200 && Events.Lives.Count == 0 && Events.Start("1.5") is { } mess)
                {
                    litter = true; if (!mess.helper) Events.Attend(mess); float t = G.Clock; var who = mess.helper;
                    Check(Mathf.Approximately(mess.what.WorkSeconds, 1.5f), "çöp süresi " + mess.what.WorkSeconds);
                    while (Events.Lives.Contains(mess) && G.Phase == Phase.Night) { if (who && who.body.act == Act.Sweep && cleaned < 0) { cleaned = G.Clock; Look(who.transform.position + Vector3.up * .5f, 1.8f); yield return 8; Shot("cart_sweep"); } yield return 1; }
                    Debug.Log($"YARDIM çöp {G.Clock - t:0.0} sn, süpürme {G.Clock - cleaned:0.0} sn, {(who ? who.role.ToString() : "yok")}");
                }
                if (litter && !fixing && Events.Lives.Count == 0)
                {
                    fixing = true;
                    var broken = Zones.Reached(World.I.data, Of(StaffHelp.Cabinet).data).FirstOrDefault(d => !Wear.IsWheel(d));
                    Check(broken != null, "dolabın yanında bozulacak eşya yok"); if (broken == null) continue;
                    foreach (var d in World.I.data.items) d.wear = d.id == broken.id ? 90 : 0;
                    float plain = Wear.WorkSeconds(G); var live = Events.Start("2.1"); Check(live != null, "arıza başlamadı"); if (live == null) continue;
                    Check(live.item == broken.id && Mathf.Approximately(live.what.WorkSeconds, plain * StaffHelpNumbers.CabinetRepair), $"tamir {live.what.WorkSeconds} sn, dolapsız {plain}");
                    Events.Attend(live);
                    while (Events.Lives.Contains(live) && G.Phase == Phase.Night) { var who = Worker(Role.Technician); if (repaired < 0 && who && who.body.act == Act.Fix) { repaired = G.Clock; Look(who.transform.position + Vector3.up * .6f, 1.9f); yield return 10; Shot("cabinet_fix"); } yield return 1; }
                    Debug.Log($"YARDIM tamir {G.Clock - repaired:0.0} sn, dolapsız {plain:0.0}");
                }
                if (!looked && wheel.Ball.Last.Count >= 4)
                {
                    looked = true; Look(Of(StaffHelp.Board).transform.position + Vector3.up * 1.3f, 1.3f); yield return 25; Shot("board_night");
                    var board = Of(StaffHelp.Board).GetComponentInChildren<NumberBoard>(); Check(board.Shown.SequenceEqual(wheel.Ball.Last), "pano ruleti yazmıyor");
                    Debug.Log("YARDIM pano " + string.Join(" ", board.Shown));
                }
            }
            Debug.Log($"YARDIM araba en çok {moved:0.0} m uzaklaştı, {steps} karede çekildi, {inside} karede ortası bir eşyanın içinde");
            Check(moved > 2, "araba gezmedi"); Check(litter && cleaned >= 0, "çöp denenmedi"); Check(repaired >= 0, "tamir denenmedi"); Check(looked, "pano denenmedi");
            while (G.Phase is Phase.Night or Phase.Closing) yield return 1;
            yield return 3; Check((cart.transform.position - home).magnitude < .1f, "araba yerine dönmedi");
        }

        /// Eşyayı istenen noktaya en yakın boş yere koyar; has verilirse onu oraya taşır.
        static void Near(string type, Vector2 at, PlacedItem has)
        {
            for (float r = 0; r < 5; r += .25f)
                for (int a = 0; a < 360; a += r == 0 ? 360 : 15)
                {
                    var d = has ? has.data.Clone() : Catalog.Get(type).NewData();
                    var want = (at.x + Mathf.Sin(a * Mathf.Deg2Rad) * r, at.y + Mathf.Cos(a * Mathf.Deg2Rad) * r); (d.x, d.z) = want;
                    World.I.ClampToRoom(d); if (want != (d.x, d.z) || !World.I.CanPlace(d, out _)) continue;
                    if (has) World.I.Replace(d); else World.I.Add(d);
                    return;
                }
            Check(false, type + " sığmadı");
        }
    }
}
