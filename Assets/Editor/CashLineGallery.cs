using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Dolu kumarhanede kasa bankosu ve sahnenin önü (#693): kasiyerler personel ekranından atanır, çıkanlar gişeye uğrar, kalabalıkta sıraya girer,
    /// seyirciler üst üste durmaz. Resimleri Builds/desk_*.png. Komut satırından -quit olmadan çalıştırılır.
    public static class CashLineGallery
    {
        [MenuItem("Casino/Kasa Kuyruğu Galerisi")]
        public static void Run() => PlayGallery.Run("KASA", Walk);

        static Game G => Game.I;
        static World W => World.I;
        static Staff Staff => G.Find<Staff>();
        static CashLine Line => G.Find<CashLine>();
        static void Shot(string name) => PlayGallery.Shot("desk_" + name);
        static VisualElement With(string cls, string text) => Root.Query(className: cls).ToList().Find(e => e.Query<Label>().ToList().Any(l => l.text.StartsWith(text)));
        static IEnumerator Wait(float seconds) { for (float t = Time.unscaledTime + seconds; Time.unscaledTime < t;) yield return 1; }

        static IEnumerator Walk()
        {
            GameRunner.I.StartNew();
            yield return 5;
            G.Core.seed = 7;
            Check(G.Find<Moving>().Jump(3) == null, "kumarhaneye geçilemedi");
            IntroStage.I.End();
            G.Set(Stat.Cash, 90000, "Test");
            yield return 2;
            Check(CasinoVenue.Furnish(G) == 0, "eşyaların hepsi sığmadı");
            Clear();
            TycoonHud.I.CloseWindow();
            var desk = W.items.Values.First(p => p.data.type == "cashier");

            // ---------- atama ----------
            foreach (var w in Staff.All.Where(w => w.Role == Role.Cashier).ToList()) Staff.Fire(w);
            Size(1280, 720);
            BuildController.I.Select(desk);
            yield return 20;
            Check(With("staff-seat", "Closed: no cashier") != null, "kasiyersiz banko kapalı yazmıyor");
            Shot("1_closed");
            BuildController.I.Select(null);
            Click(MenuButton("Staff"));
            yield return 5;
            Click(With("staff-btn", "Hire"));
            yield return 5;
            var roles = Root.Query(className: "staff-role-btn").ToList();
            Check(roles.Count == StaffTuning.Roles.Length, "rol düğmesi eksik");
            Click(With("staff-role-btn", "Cashier"));
            yield return 60;
            Shot("2_hire");
            var box = Root.Q(className: "he-window").worldBound;
            Check(box.yMax <= Root.worldBound.yMax && box.yMin >= Root.worldBound.yMin, $"personel penceresi ekrandan taşıyor {box}");
            foreach (var b in roles) foreach (var l in b.Query<Label>().ToList()) if (l.worldBound.width > b.worldBound.width) Problems.Add("rol düğmesinde yazı taşıyor: " + l.text);
            for (int i = 0; i < 2; i++) // ilk basış sorar, ikincisi alır
            {
                Click(Root.Query(className: "hire").ToList().FirstOrDefault());
                yield return 5;
            }
            Check(Staff.CashiersOf(desk.data.id).Count == 1, "işe alınan gişeye geçmedi");
            Staff.ForceHire(Role.Cashier);
            yield return 5;
            Click(With("staff-btn", "Team"));
            yield return 5;
            Click(With("staff-btn", "Cash desk"));
            yield return 10;
            Shot("3_team");
            Check(With("staff-options", "Cash desk") != null, "banko seçenekleri açılmadı");
            TycoonHud.I.CloseWindow();
            BuildController.I.Select(desk);
            yield return 5;
            Click(With("staff-seat", "Cashiers: 1 of 2")?.Q(className: "btn"));
            yield return 10;
            Click(Root.Query(className: "pick").ToList().Find(b => b.Q<Label>().text.EndsWith("free")));
            yield return 15;
            Check(Staff.CashiersOf(desk.data.id).Count == 2 && With("staff-seat", "Cashiers: 2 of 2") != null, "bankonun panelinden atanamadı");
            Shot("4_panel");
            BuildController.I.Select(null);
            for (var e = Wait(4); e.MoveNext();) yield return e.Current; // kasiyerler yerine yürür

            // ---------- gece ----------
            G.Set(Stat.Reputation, 88, "Test");
            G.Find<CityNights>().Data.holiday = G.Night;
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            Size(1600, 900);
            while (G.Clock < 22 && G.Phase == Phase.Night) { Clear(); yield return 1; }
            Root.style.display = DisplayStyle.None;
            IsoCamera.I.Turn(1); // sıra ve gişeler önden görünsün
            IsoCamera.I.Turn(1);
            Look(desk.transform.position + new Vector3(1.4f, 0, -.2f), .8f, 2.2f);
            yield return 5;
            var spots = CashLine.SpotsOf(desk);
            bool lined = false;
            int stood = 0; // aynı anda yerinde duran en çok kişi
            int sent = Line.Send(18), most = 0; // yarıdan çoğu önce bara, tuvalete ya da sahneye uğrar
            bool paid = false;
            float close = float.MaxValue;
            for (float until = G.Clock + 40; G.Clock < until && !(lined && paid && Line.Served >= 4) && G.Phase == Phase.Night;)
            {
                Clear();
                most = Mathf.Max(most, Line.Waiting);
                int still = spots.Count(p => Crowd.I.all.Exists(a => a && a.HasChips && a.StateName == "Think" && (a.Pos - p).sqrMagnitude < .05f));
                stood = Mathf.Max(stood, still);
                if (!lined && Line.Waiting == 0 && G.Clock > until - 28) { int more = Line.Send(8); sent += more; if (more > 0) until = Mathf.Max(until, G.Clock + 12); } // gişeler hızlı boşaldıysa ikinci grup
                if (!lined && still >= 3) { lined = true; Shot("5_line"); }
                var teller = Crowd.I.all.Find(a => a && a.role == Role.Cashier && a.body.Doing == Gesture.Pay);
                if (!paid && teller && teller.body.NotesShown) { paid = true; for (var e = Wait(.75f); e.MoveNext();) yield return e.Current; Shot("6_pay"); }
                yield return 1;
            }
            Debug.Log($"KASA {sent} kişi yollandı, {Line.Served} parasını aldı, en çok {most} bekledi, {stood} kişi yan yana durdu, {Line.Skipped} doğru çıktı");
            Check(Line.Served >= 4, "gişeye az kişi geldi: " + Line.Served);
            Check(paid, "kasiyer parayı uzatmadı");
            Check(most >= 2, "kalabalıkta sıra olmadı");

            Check(lined, "sırada üç kişi yan yana durmadı");
            IsoCamera.I.Turn(-1);
            IsoCamera.I.Turn(-1);

            // ---------- sahnenin önü ----------
            var room = Rooms.Area(RoomKind.Stage).Value;
            Look(new Vector3(room.center.x - .6f, 0, room.center.y), .7f, 2.4f);
            int crowd = 0, touching = 0;
            var told = new HashSet<(Agent, Agent)>();
            for (float until = G.Clock + 13; G.Clock < until && G.Phase == Phase.Night;)
            {
                Clear();
                var still = Crowd.I.all.Where(a => a && a.role == Role.Guest && a.StateName == "Think" && room.Contains(a.Pos) && a.body.act is Act.Look or Act.Cheer).ToList();
                if (still.Count > crowd) { crowd = still.Count; if (crowd >= 5) Shot("7_stage"); }
                foreach (var a in still) foreach (var b in still) if (a != b) { close = Mathf.Min(close, (a.Pos - b.Pos).magnitude); if ((a.Pos - b.Pos).magnitude < .45f) { touching++; if (told.Add((a, b))) Debug.Log($"KASA yakın çift {(a.Pos - b.Pos).magnitude:0.00} m: {Who(a)} | {Who(b)}"); } }
                yield return 1;
            }
            Root.style.display = DisplayStyle.Flex;
            Debug.Log($"KASA sahnenin önünde en çok {crowd} kişi, en yakın iki kişi {close:0.00} m, iç içe kare {touching}");
            Check(crowd >= 3, "sahneyi seyreden az: " + crowd);
            Check(touching == 0, $"seyirciler iç içe: {close:0.00} m");
        }

        /// Seyirci mi, yeri nerede, ne kadar uzağında?
        static string Who(Agent a)
        {
            var spots = StageRoom.Spots(W.data.rooms.Find(z => z.Is(RoomKind.Stage)));
            return $"{a.Pos} {a.body.act} çıkıyor {a.wantsOut}, en yakın yer {spots.Min(p => (p - a.Pos).magnitude):0.00} m, akıl {a.brain?.Method.DeclaringType?.Name}.{a.brain?.Method.Name}";
        }

        static void Look(Vector3 at, float up, float size) => (IsoCamera.I.target, IsoCamera.I.size) = (new Vector3(at.x, 0, at.z) + Quaternion.Euler(0, IsoCamera.I.Yaw, 0) * Vector3.forward * up, size);

        static void Clear()
        {
            var events = G.Find<Events>();
            events.Data.waiting.Clear();
            for (int i = 0; i < 10 && events.Card is { } card; i++)
            {
                if (card.result == null && card.choices.LastOrDefault(c => c.why == null) is { } open) events.Pick(open.key);
                events.Continue();
            }
        }
    }
}
