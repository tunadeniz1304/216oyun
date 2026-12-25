using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Mekânın görünüşünü (#683) üç mekânda, gündüz ve gece gezer: Look sekmesi, tabela, amblem, fiş, ışık ve bina önü. Resimler Builds/brand_*.png.
    public static class BrandGallery
    {
        static Game G => Game.I;
        static World W => World.I;

        [MenuItem("Casino/Görünüş Galerisi")]
        public static void Run() => PlayGallery.Run("GÖRÜNÜŞ", Walk);
        static void Shot(string name) => PlayGallery.Shot("brand_" + name);

        static IEnumerator Walk()
        {
            GameRunner.I.StartNew();
            yield return 5;
            for (int tier = 1; tier <= 3; tier++)
            {
                Check(G.Find<Moving>().Jump(tier) == null, tier + ". mekâna geçilemedi");
                yield return 2;
                IntroStage.I.End();
                G.Find<FirstNight>().Again(false);
                G.Set(Stat.Cash, 90000, "Test");
                foreach (var type in new[] { "blackjack", "cashier", "chips" })
                {
                    var d = Catalog.Get(type).NewData();
                    if (ItemShop.FindSpot(W, d)) W.Add(d); else Check(false, $"{tier}: {type} için yer yok");
                }
                var staff = G.Find<Staff>();
                foreach (var d in W.data.items.Where(d => HouseEdge.NeedsDealer(d.type)).ToList()) staff.Assign(staff.ForceHire(Role.Dealer), d.id);
                yield return 60;
                Door(4.2f);
                yield return 90;
                Shot(tier + "_0_plain");

                // ---------- F1 ----------
                if (tier == 1)
                {
                    var dev = Object.FindFirstObjectByType<DevMenu>();
                    dev.Toggle();
                    yield return 3;
                    VisualElement Row(string text) => Root.Q(className: "he-dev").Query<Label>().ToList().Find(l => l.text == text);
                    Click(Row("Sample").parent);
                    Check(Branding.Current.emblem == 5 && G.Venue.Shown == "Lucky Ace", "F1 Sample çalışmadı");
                    Click(Row("Next light").parent);
                    Check(Branding.Current.light == 2, "F1 Next light çalışmadı");
                    Click(Root.Q(className: "he-dev").Query<Label>().ToList().Find(l => l.text == "House style").parent.Query<Label>().ToList().Find(l => l.text == "Reset").parent);
                    Check(Branding.ShellKey == "" && Branding.Current.light == 0, "F1 Reset çalışmadı");
                    dev.Toggle();
                    yield return 3;
                }

                // ---------- pencere ----------
                Click(MenuButton("Venue"));
                yield return 5;
                Click(Root.Query(className: "vs-tab").ToList().Last());
                yield return 5;
                var field = Root.Q<TextField>("br-name");
                Check(field != null, "ad kutusu yok");
                field.value = tier switch { 1 => "Lucky Ace", 2 => "Velvet 54", _ => "Royal & Son" };
                for (int i = 0; i < 90 && G.Venue.Shown != field.value; i++) yield return 10;
                Check(G.Venue.Shown == field.value, "ad kaydedilmedi: " + G.Venue.Shown);
                foreach (var name in tier switch { 1 => new[] { "Spade", "Teal", "Warm", "Green" }, 2 => new[] { "Light bulbs", "Blue", "Star", "Orange", "Purple" }, _ => new[] { "Gold", "Crown", "Pink", "Red" } })
                    Click(Root.Q<VisualElement>(name));
                Branding.Set(s => { s.awning = tier; s.mat = tier == 1 ? 2 : 3; s.pots = true; s.rope = 1; });
                yield return 5;
                CheckText = true;
                Shot(tier + "_1_panel");
                if (tier == 3)
                {
                    var before = Settings.Text;
                    Settings.Text = TextSize.Large;
                    yield return 20;
                    Shot(tier + "_1_panel_large");
                    Settings.Text = before;
                    yield return 20;
                }
                CheckText = false;
                TycoonHud.I.CloseWindow();
                yield return 90;
                Shot(tier + "_2_front");
                if (tier > 1)
                {
                    G.Find<Renovation>().DoAll();
                    G.Venue.hall.works.Add(nameof(RoomKind.Front));
                    W.Rebuild();
                    yield return 30;
                    Shot(tier + "_3_renovated");
                }
                var desk = W.data.items.First(d => d.type == "blackjack");
                Look(desk.x, desk.z, 1.5f);
                yield return 90;
                Shot(tier + "_4_table");
                var show = W.data.items.First(d => d.type == "chips");
                Look(show.x, show.z, 1.1f);
                yield return 90;
                Shot(tier + "_4_chips");

                // ---------- gece: üç ışık ve kapıdaki sıra ----------
                G.Set(Stat.Reputation, 100, "Test");
                G.Find<Events>().Data.waiting.Clear();
                Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
                Look(0, 0, 7.5f);
                for (int light = 0; light < Branding.Lights.Length; light++)
                {
                    int n = light;
                    Branding.Set(s => s.light = n);
                    yield return 260;
                    Shot($"{tier}_5_{light}_{Branding.Lights[light].name}");
                }
                var line = Object.FindFirstObjectByType<FrontQueue>();
                Check(line && line.Count == FrontQueue.Most, "sıra: " + (line ? line.Count : -1));
                Door(4.2f);
                yield return 90;
                Shot(tier + "_6_night");
                G.SkipNight();
                yield return 5;
                Shot(tier + "_7_report");
                G.NextDay();
                yield return 5;
            }
        }
        static void Door(float size) => Look(-W.data.room.w / 2 - .4f, 0, size);
        static void Look(float x, float z, float size) { IsoCamera.I.target = new Vector3(x, 0, z); IsoCamera.I.size = size; }
    }
}
