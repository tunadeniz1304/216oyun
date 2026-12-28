using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Casino.Tycoon;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// game-review skill'inin oyuncusu: adım dosyasını okur, oyunu gerçekten oynar, istenen anlarda ekranı çeker.
    /// Unity.exe -batchmode -projectPath . -executeMethod Casino.EditorTools.ReviewWalk.Run -reviewSteps adimlar.json -logFile ...
    /// Resimler Builds/inceleme/<out>/ içine, her adımın sonucu aynı yerdeki cekim-<adım dosyası>.json dosyasına yazılır.
    /// Adımların listesi: .claude/skills/game-review/references/oynatma.md
    public static class ReviewWalk
    {
        [Serializable] public class Script { public string output = "gezi"; public List<Step> steps = new(); }
        [Serializable] public class Step
        {
            public string op, name, text, group, type, mark, markType;
            public int index, count = 1, tier = 1, width = 1600, height = 900;
            public float x, z, rot, value, size;
            public bool furnish;
        }
        [Serializable] public class Result
        {
            public int step; public string op, detail, file, problem; public string phase; public int night, cash, items; public string stats;
            /// İşaretlenen yerin resimdeki yeri, yüzde olarak: sol, üst, en, boy.
            public float[] mark;
        }
        [Serializable] public class Results { public List<Result> steps = new(); }

        static Script script;
        static Results results;
        static string dir, log;
        static int width, height;
        static Game G => Game.I;

        public static void Run()
        {
            var a = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(a, "-reviewSteps");
            script = JsonUtility.FromJson<Script>(File.ReadAllText(a[i + 1]));
            log = "cekim-" + Path.GetFileNameWithoutExtension(a[i + 1]) + ".json"; // turlar birbirinin sonucunu silmesin
            results = new Results();
            dir = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Builds", "inceleme", script.output);
            Directory.CreateDirectory(dir);
            PlayGallery.Run("INCELEME", Walk);
        }

        static IEnumerator Walk()
        {
            (width, height) = (1600, 900);
            Size(width, height);
            GameRunner.I.StartNew();
            yield return 5;
            for (int i = 0; i < script.steps.Count; i++)
            {
                var s = script.steps[i];
                var r = new Result { step = i, op = s.op };
                results.steps.Add(r);
                IEnumerator e = null;
                try { e = Do(s, r); } catch (Exception x) { r.problem = x.Message; }
                while (e != null)
                {
                    bool more;
                    // bir adımın bozulması gezintiyi bitirmez, sonuca yazılır
                    try { more = e.MoveNext(); } catch (Exception x) { r.problem = x.Message; break; }
                    if (!more) break;
                    yield return e.Current;
                }
                if (G != null)
                {
                    (r.phase, r.night, r.cash) = (G.Phase.ToString(), G.Night, G.Cash);
                    r.items = G.Venue?.hall.items.Count ?? 0;
                    r.stats = string.Join(", ", Enum.GetValues(typeof(Stat)).Cast<Stat>().Select(k => $"{k} {G.Get(k):0.#}"));
                }
                File.WriteAllText(Path.Combine(dir, log), JsonUtility.ToJson(results, true));
            }
        }

        static IEnumerator Do(Step s, Result r)
        {
            switch (s.op)
            {
                case "venue": // mekâna geç; furnish: denenmiş dolu düzeniyle
                    if (G.Find<Moving>().Jump(s.tier) is { } no) r.problem = no.ToString();
                    IntroStage.I.End();
                    yield return 5;
                    G.Set(Stat.Cash, 80000, "Review");
                    if (s.furnish)
                    {
                        if (s.tier == 1) { G.Find<Renovation>().DoAll(); G.Find<Rooms>().OpenAll(); }
                        else { int left = s.tier == 2 ? ClubVenue.Furnish(G) : CasinoVenue.Furnish(G); if (left > 0) r.problem = left + " items did not fit"; }
                    }
                    IsoCamera.I.Frame();
                    yield return 45;
                    break;
                case "cash": G.Set(Stat.Cash, s.value, "Review"); yield return 5; break;
                case "size": (width, height) = (s.width, s.height); Size(width, height); yield return 10; IsoCamera.I.Frame(); yield return 30; break;
                case "place":
                    {
                        var d = Catalog.Get(s.type).NewData();
                        if (Catalog.Get(s.type).wall) (d.host, d.u, d.h, d.rot) = ((int)s.value, s.x, s.z > 0 ? s.z : d.h, s.rot); // duvar süsü: value -1..-4 duvar, x duvardaki yer, z yükseklik
                        else { (d.x, d.z, d.rot) = (s.x, s.z, s.rot); World.I.ClampToRoom(d); }
                        int before = G.Cash;
                        if (!World.I.CanPlace(d, out var why)) { r.problem = why; break; }
                        World.I.Add(d);
                        yield return 10;
                        r.detail = $"paid {before - G.Cash}";
                        break;
                    }
                case "copy": // seçili eşyanın kopyasını (ayarlarıyla) x, z'ye koyar: Ctrl+D ve tıklamanın aynısı
                    {
                        var d = BuildController.I.selected.data.Clone();
                        if (Catalog.Get(d.type).wall) { d.u = s.x; if (s.value < 0) d.host = (int)s.value; if (s.z > 0) d.h = s.z; } else { (d.x, d.z) = (s.x, s.z); World.I.ClampToRoom(d); }
                        d.id = 0; d.book = d.basis = 0;
                        int before = G.Cash;
                        if (!World.I.CanPlace(d, out var why)) { r.problem = why; break; }
                        World.I.Add(d);
                        yield return 10;
                        r.detail = $"paid {before - G.Cash}";
                        break;
                    }
                case "move": // seçili eşyayı x, z'ye taşır
                    {
                        var d = BuildController.I.selected.data.Clone();
                        (d.x, d.z) = (s.x, s.z);
                        World.I.ClampToRoom(d);
                        if (!World.I.CanPlace(d, out var why)) { r.problem = why; break; }
                        World.I.Replace(d);
                        yield return 15;
                        break;
                    }
                case "rotate": for (int i = 0; i < s.count; i++) { BuildController.I.Rotate(s.value < 0 ? -1 : 1); yield return 3; } yield return 15; break;
                case "tip": // yazısız düğme, ipucu yazısıyla: "Help", "Undo (Ctrl+Z)"
                    {
                        var e = Root.Query<VisualElement>().ToList().FirstOrDefault(v => v.tooltip == s.text && Seen(v));
                        if (e == null) { r.problem = "no icon: " + s.text; break; }
                        Click(e);
                        yield return 15;
                        break;
                    }
                case "hover": // fareyi yazısı, ipucu ya da adı bu olanın üstünde tutar, çıkan ipucunu yazar
                    if (!HoverStep.On(s.index > 0 ? Find(s.text, s.index) : HoverStep.Find(Root, s.text))) { r.problem = "nothing to hover: " + s.text; break; }
                    yield return 10;
                    r.detail = TycoonHud.I.ShownTip;
                    if (string.IsNullOrEmpty(r.detail)) r.problem = "no tooltip: " + s.text;
                    break;
                case "unhover": HoverStep.Off(); yield return 5; if (TycoonHud.I.ShownTip is { } stayed) r.problem = "tooltip stayed: " + stayed; break;
                case "card": // dükkândan eşya seçer, eşya elde kalır
                    BuildController.I.BeginPlace(Catalog.Get(s.type));
                    yield return 10;
                    if (BuildController.I.mode != BuildController.Mode.Place) r.problem = "not picked up";
                    break;
                case "cancel": BuildController.I.Cancel(); BuildController.I.Select(null); yield return 5; break;
                case "select":
                    {
                        var it = Item(s.type, s.index);
                        if (it == null) { r.problem = "no such item"; break; }
                        BuildController.I.Select(it);
                        yield return 15;
                        break;
                    }
                case "click":
                    {
                        var e = Find(s.text, s.index);
                        if (e == null) { r.problem = "no button: " + s.text; break; }
                        for (int i = 0; i < s.count; i++) { Click(e); yield return 3; }
                        yield return 15;
                        break;
                    }
                case "set": // ayar grubu: adımlıda index 0 azaltır 1 artırır, seçmelide sıradaki seçenek
                    {
                        var g = GroupBody(s.group);
                        if (g == null) { r.problem = "no setting: " + s.group; break; }
                        for (int i = 0; i < s.count; i++)
                        {
                            g = GroupBody(s.group);
                            var kids = g.ClassListContains("stepper") ? new List<VisualElement> { g[0], g[g.childCount - 1] } : g.Children().ToList();
                            if (s.index >= kids.Count) { r.problem = $"only {kids.Count} choices"; break; }
                            Click(kids[s.index]);
                            yield return 4;
                        }
                        yield return 15;
                        break;
                    }
                case "undo": World.I.Undo(); yield return 15; break;
                case "delete": BuildController.I.Delete(); yield return 10; break;
                case "dealers": // krupiyesiz masalara krupiye bulur
                    {
                        var staff = G.Find<Staff>();
                        foreach (var d in World.I.data.items.Where(Staff.NeedsDealer).ToList()) staff.Assign(staff.ForceHire(Role.Dealer), d.id);
                        yield return 10;
                        break;
                    }
                case "open": if (!G.OpenNight()) r.problem = G.WhyClosed(); Hud.I.SetSpeed(1); yield return 10; break;
                case "until": while (G.Clock < s.value && G.Phase == Phase.Night) yield return 1; break;
                case "speed": Hud.I.SetSpeed((int)s.value); yield return 2; break;
                case "skipnight": G.SkipNight(); yield return 40; break;
                case "nextday": G.NextDay(); yield return 40; break;
                case "map": if (!G.Find<CityMap>().Open()) r.problem = "map closed"; yield return 40; break;
                case "closemap": G.CloseMap(); yield return 20; break;
                case "event": // olay kartı açık kalır, cevabını "click" verir
                    KeepCard = true;
                    if (G.Find<Events>().Try(s.text) is { } off) r.problem = off.ToString();
                    yield return 45;
                    break;
                case "autocards": KeepCard = false; yield return 5; break;
                case "camera": IsoCamera.I.target = new Vector3(s.x, 0, s.z); if (s.size > 0) IsoCamera.I.size = s.size; yield return 45; break;
                case "ui": Root.style.display = s.value > 0 ? DisplayStyle.Flex : DisplayStyle.None; yield return 5; break;
                case "closeup": // eşyaya yaklaşır; size: ekrana sığan yarı yükseklik, metre
                    {
                        var it = Item(s.type, s.index);
                        if (it == null) { r.problem = "no such item"; break; }
                        var at = it.transform.position;
                        IsoCamera.I.target = new Vector3(at.x, 0, at.z);
                        IsoCamera.I.size = s.size > 0 ? s.size : 2.2f;
                        yield return 45;
                        break;
                    }
                case "person": // müşteriye ya da personele yaklaşır; text: Role adı
                    {
                        var who = UnityEngine.Object.FindObjectsByType<Agent>(FindObjectsSortMode.InstanceID).Where(x => string.IsNullOrEmpty(s.text) || x.role.ToString() == s.text).Skip(s.index).FirstOrDefault();
                        if (who == null) { r.problem = "nobody"; break; }
                        IsoCamera.I.size = s.size > 0 ? s.size : 2.2f;
                        for (int i = 0; i < 45 && who; i++) { IsoCamera.I.target = new Vector3(who.transform.position.x, 0, who.transform.position.z); yield return 1; }
                        r.detail = who ? who.role.ToString() : "left";
                        break;
                    }
                case "frame": IsoCamera.I.Frame(); yield return 45; break;
                case "turn": IsoCamera.I.Turn((int)s.value); yield return 45; break;
                case "wait": yield return Mathf.Max(1, (int)s.value); break;
                case "texts": r.detail = string.Join(" | ", Shown().Select(l => l.text)); break;
                case "shot":
                    yield return 20;
                    Shot($"inceleme/{script.output}/{s.name}");
                    r.file = s.name + ".png";
                    r.mark = Mark(s, r);
                    break;
                case "film": // arka arkaya count kare, aralarında value/30 oyun saniyesi: hareketi görmek için
                    {
                        int every = Mathf.Max(1, (int)s.value);
                        Time.captureDeltaTime = 1 / 30f; // çekim yavaş da olsa oyun 30 kareyle akar
                        for (int i = 0; i < s.count; i++) { Shot($"inceleme/{script.output}/{s.name}_{i:00}"); yield return every; }
                        Time.captureDeltaTime = 0;
                        r.file = $"{s.name}_00.png .. {s.name}_{s.count - 1:00}.png";
                        r.detail = $"{s.count} frames, {every / 30f:0.##} s apart";
                        break;
                    }
                case "table": // oynanan bir masaya yaklaşır; type boşsa ilk dolu masa
                    {
                        var seat = UnityEngine.Object.FindObjectsByType<Agent>(FindObjectsSortMode.InstanceID).FirstOrDefault(x => x.role == Role.Guest && x.seat != null && World.I.items.Values.Any(p => p && p.seats.Contains(x.seat) && (string.IsNullOrEmpty(s.type) ? HouseEdge.Of(p.data.type) != null : p.data.type == s.type)));
                        if (seat == null) { r.problem = "nobody plays " + s.type; break; }
                        var t = World.I.items.Values.First(p => p && p.seats.Contains(seat.seat));
                        IsoCamera.I.target = new Vector3(t.transform.position.x, 0, t.transform.position.z);
                        IsoCamera.I.size = s.size > 0 ? s.size : 2.2f;
                        yield return 45;
                        r.detail = t.data.type;
                        break;
                    }
                case "hire": // text: Role adı, count kişi; adaysız ve bedava
                    for (int i = 0; i < s.count; i++) G.Find<Staff>().ForceHire((Role)Enum.Parse(typeof(Role), s.text));
                    yield return 10;
                    break;
                case "follow": // tek kişiyi izleyerek çeker: text Role adı, index kaçıncı; film gibi count ve value
                    {
                        var who = UnityEngine.Object.FindObjectsByType<Agent>(FindObjectsSortMode.InstanceID).Where(x => string.IsNullOrEmpty(s.text) || x.role.ToString() == s.text).Skip(s.index).FirstOrDefault();
                        if (who == null) { r.problem = "nobody"; break; }
                        IsoCamera.I.size = s.size > 0 ? s.size : 2.2f;
                        var said = new List<string>();
                        void Aim() { if (who) IsoCamera.I.target = new Vector3(who.transform.position.x, 0, who.transform.position.z); }
                        for (int i = 0; i < 40; i++) { Aim(); yield return 1; }
                        int gap = Mathf.Max(1, (int)s.value);
                        Time.captureDeltaTime = 1 / 30f;
                        for (int i = 0; i < s.count && who; i++)
                        {
                            Shot($"inceleme/{script.output}/{s.name}_{i:00}");
                            said.Add($"{G.Clock:0.0}s {who.StateName}/{who.body.act}{(who.seat != null ? " " + who.seat.item.data.type : "")}");
                            for (int j = 0; j < gap; j++) { Aim(); yield return 1; }
                        }
                        Time.captureDeltaTime = 0;
                        r.file = $"{s.name}_00.png .. {s.name}_{said.Count - 1:00}.png";
                        r.detail = string.Join(" | ", said);
                        break;
                    }
                case "people": // salondaki herkes: rol, tip, hareket, yer, oturduğu eşya, görünüş anahtarı
                    r.detail = string.Join(" ; ", UnityEngine.Object.FindObjectsByType<Agent>(FindObjectsSortMode.InstanceID).Select(x => $"{x.role} {x.StateName}/{x.body.act} ({x.Pos.x:0.0},{x.Pos.y:0.0}) {(x.seat != null ? x.seat.item.data.type : "-")} {x.body.look.Key}"));
                    break;
                case "meshes": // dükkândaki her eşyanın üçgen sayısı ve hareketli parçaları
                    r.detail = string.Join(" ; ", Catalog.All.Select(d => { var b = Catalog.Build(d.NewData()); int Tris(Mesh m) { long n = 0; for (int i = 0; i < m.subMeshCount; i++) n += m.GetIndexCount(i); return (int)(n / 3); } return $"{d.key} {Tris(b.mesh) + b.partMeshes.Sum(p => Tris(p.mesh))} [{string.Join(",", b.partMeshes.Select(p => p.kind))}] h{b.height:0.00} foot{b.footS.x:0.00}x{b.footS.y:0.00}"; }));
                    break;
                default: r.problem = "unknown step: " + s.op; break;
            }
        }

        // ---------- bulma ----------
        static bool Seen(VisualElement e)
        {
            for (var p = e; p != null; p = p.parent) if (p.resolvedStyle.display == DisplayStyle.None || p.resolvedStyle.visibility == Visibility.Hidden || p.resolvedStyle.opacity < .05f) return false;
            return e.worldBound.width > 0;
        }
        static IEnumerable<Label> Shown() => Root.Query<Label>().ToList().Where(l => !string.IsNullOrEmpty(l.text) && Seen(l));
        static VisualElement Find(string text, int index)
        {
            var all = Shown().Where(l => l.text == text).ToList();
            if (all.Count == 0) all = Shown().Where(l => l.text.StartsWith(text, StringComparison.OrdinalIgnoreCase)).ToList();
            return index < all.Count ? all[index] : null;
        }
        static VisualElement GroupBody(string name)
        {
            var l = Shown().FirstOrDefault(x => x.ClassListContains("group") && x.text == name);
            if (l == null) return null;
            int i = l.parent.IndexOf(l) + 1;
            return i < l.parent.childCount ? l.parent[i] : null;
        }
        static PlacedItem Item(string type, int index)
        {
            var d = World.I.data.items.Where(i => i.type == type).Skip(index).FirstOrDefault();
            return d != null && World.I.items.TryGetValue(d.id, out var p) ? p : null;
        }

        /// mark: yazı ya da ayar grubu; markType: salondaki eşya.
        static float[] Mark(Step s, Result r)
        {
            Rect box;
            if (!string.IsNullOrEmpty(s.markType))
            {
                var it = Item(s.markType, s.index);
                if (it == null) { r.problem = "mark: no such item"; return null; }
                var rs = it.GetComponentsInChildren<Renderer>();
                var b = rs[0].bounds;
                foreach (var x in rs) b.Encapsulate(x.bounds);
                var (lo, hi) = (new Vector2(9, 9), new Vector2(-9, -9));
                for (int i = 0; i < 8; i++)
                {
                    Vector2 v = IsoCamera.I.cam.WorldToViewportPoint(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1)));
                    (lo, hi) = (Vector2.Min(lo, v), Vector2.Max(hi, v));
                }
                box = Rect.MinMaxRect(lo.x, 1 - hi.y, hi.x, 1 - lo.y);
            }
            else if (!string.IsNullOrEmpty(s.mark))
            {
                var e = GroupBody(s.mark) is { } g ? g : Find(s.mark, s.index);
                if (e == null) { r.problem = "mark: not on screen: " + s.mark; return null; }
                var w = e.worldBound;
                if (GroupBody(s.mark) != null) { var head = e.parent[e.parent.IndexOf(e) - 1].worldBound; w = Rect.MinMaxRect(Mathf.Min(w.xMin, head.xMin), head.yMin, w.xMax, w.yMax); }
                var full = Root.worldBound;
                box = new Rect(w.x / full.width, w.y / full.height, w.width / full.width, w.height / full.height);
            }
            else return null;
            const float gap = .006f;
            box = Rect.MinMaxRect(Mathf.Clamp01(box.xMin - gap), Mathf.Clamp01(box.yMin - gap), Mathf.Clamp01(box.xMax + gap), Mathf.Clamp01(box.yMax + gap));
            return new[] { box.x, box.y, box.width, box.height }.Select(v => Mathf.Round(v * 10000) / 100).ToArray();
        }
    }
}
