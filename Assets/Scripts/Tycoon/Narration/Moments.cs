using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Oyunun altı büyük anı (MASTER "Dünya, anlatım"): üç açılış gecesi, ilk baskın, haciz ve şehirde 1 numara.
    /// Ne zaman oynayacağına ve ne yazacağına burası karar verir, SceneStage oynatır. Kayda girmez.
    public class Moments : GameSystem
    {
        public const string RaidScene = "raid", SeizureScene = "seizure", FirstScene = "number-one", LastScene = "last-call";
        public static string OpeningScene(int tier) => "opening-" + tier;

        SceneStage stage;
        TycoonHud hud;
        /// Sırası gelince oynayacak sahneler. Kurulumları o an yapılır: salon ve kişiler güncel olsun.
        readonly Queue<Func<Scene>> waiting = new();
        bool seized; // bu haczin sahnesi oynadı

        /// Moving'den (0) sonra: açılış gecesi belli olsun.
        public override int Order => 90;

        /// Oynamayı bekleyen sahne var mı?
        public bool Due => stage && (waiting.Count > 0 || SeizureDue);
        Debt Debt => G.Find<Debt>();
        bool SeizureDue => !seized && Debt?.News == true;

        // ---------- ne zaman ----------
        public override void BuildUI(TycoonHud hud)
        {
            this.hud = hud;
            stage = SceneStage.Attach(hud, G, this);
            waiting.Clear();
            seized = false;
            G.PhaseChanged += Next; // GameRunner'dan sonra bağlanır: rapor ve sabah ekranı bir kare bile görünmesin
            if (G.Find<Goals>() is { } goals) goals.Reached += goal => { if (goal.key == Goals.NumberOne) waiting.Enqueue(NumberOne); };
            if (G.Find<Events>() is { } events) events.Changed += Raided;
        }

        public override void NightStart()
        {
            if (!stage || G.Skipping) return;
            if (Moving.OpeningNight) stage.Play(Opening(VenueDefs.Of(G.Venue.tier)));
            else if (G.Find<NightShift>()?.Sim?.Plan.friends is { Count: > 0 } friends) stage.Play(LastCall(friends));
        }

        /// Oyunun ilk baskını: kart açılınca önce sahne oynar, soru arkasında bekler.
        void Raided()
        {
            if (stage && !stage.Playing && G.Find<Events>().Card is { what: RaidEvent, result: null, asking: null } card && !raid && G.CountOf(Police.Counter) == 1)
            {
                raid = true; // aynı kart yeniden çizilince sahne tekrarlamaz
                stage.Play(Raid());
            }
        }
        bool raid;
        public override void NewGame() => raid = false;
        public override void Loaded() => raid = false;

        /// Sıradaki sahneyi oynatır. Sahne yokken her kare ve her bölüm değişince sorulur.
        internal void Next()
        {
            if (Game.I != G || !stage || stage.Playing) return;
            if (Debt?.News != true) seized = false;
            if (!Due || G.Venue == null || G.Skipping || G.Phase is Phase.Map or Phase.Closing) return;
            if (VenueIntro.Playing || TableLook.On || PauseMenu.On || hud.WindowOpen || PaperView.I && PaperView.I.Open || G.Find<Events>()?.Card != null) return;
            if (SeizureDue)
            {
                seized = true;
                stage.Play(Seizure(Debt.CameToday));
            }
            else stage.Play(waiting.Dequeue()());
        }

        // ---------- yazılar ve oyuncular ----------
        static Beat Says(Speaker s, string line, Vector2 at, float size) => new() { who = EventTexts.Name(s), face = EventFaces.Of(s), line = line, at = at, size = size };
        static Beat Title(string small, string big, Vector2 at = default, float size = 0) => new() { small = small, line = big, at = at, size = size };

        static Vector2 In => SceneStage.DoorIn;
        static Vector2 Out => SceneStage.DoorOut;

        // Kuyruk ancak dizideki yerlerin tümü dolarsa kurulur.
        public static int QueueSize => HallTuning.Line.Length;
        public static string OpeningLine(int count, bool tables) => count >= QueueSize ?
            "Look at that queue, boss. And we have not even opened yet." :
            !tables ? "The sign is up and the doors are open, boss. Now we need some tables." :
            count == 0 ? "The doors are open, boss. Now we wait." :
            count == 1 ? "Our first guest, boss. It is a start." : "A small crowd tonight, boss. It is a start.";

        /// Kumarhanede Grand üstüne ekler.
        public static Scene Opening(VenueDef v)
        {
            var shift = Game.I?.Find<NightShift>();
            var plan = Game.I?.Phase == Phase.Night ? shift?.Sim?.Plan : Game.I?.Venue != null ? shift?.Plan() : null;
            int count = plan?.Total ?? 0;
            bool line = count >= QueueSize;
            bool grand = v.tier == VenueDefs.All.Length;
            var guests = new List<Actor>();
            var title = Title("Opening night", v.name);
            title.begin = _ => { ClubGlow.Flicker(); Sfx.Play("win"); };
            var queue = Says(Speaker.Necmi, OpeningLine(count, plan?.tables.Exists(t => t.open) == true), (line ? Out : In) + new Vector2(.7f, 0), 3);
            queue.photo = NewsTexts.Opening(v.tier);
            var open = Says(Speaker.Necmi, "Doors open. Smile at everyone, and count everything twice.", In + new Vector2(1.6f, 0), 3.4f);
            open.begin = s =>
            {
                Sfx.Play("bell");
                var r = World.I.data.room;
                for (int i = 0; i < guests.Count; i++)
                {
                    var to = SceneStage.Free(new Vector2(Mathf.Lerp(-r.w * .15f, r.w * .3f, i / (QueueSize - 1f)), (i % 3 - 1) * r.d * .28f));
                    guests[i].Walk(SceneStage.Way(In, to).Prepend(In), 1.6f, Act.Look, Vector2.zero, i * .3f);
                }
            };
            var scene = new Scene
            {
                key = OpeningScene(v.tier),
                cast = s =>
                {
                    if (line)
                        foreach (var at in HallTuning.Line) guests.Add(s.Add(grand ? VipRoom.Dress() : Look.For(Role.Guest), Out + at, Act.Idle, In));
                    else
                        for (int i = 0; i < count; i++)
                            s.Add(Look.For(Role.Guest), SceneStage.Free(In + new Vector2(2 + i % 2, i - 2)), Act.Look, In);
                    // otelin tabelası kapının arkasını örter, Necmi orada biraz öne çıkar
                    s.Add(EventFaces.Of(Speaker.Necmi), SceneStage.Free(In + (grand ? new Vector2(1.5f, 0) : new Vector2(1.3f, 1.1f))), Act.Idle, In);
                },
                beats = { title, queue, open }
            };
            if (grand) Grand(scene, line);
            return scene;
        }

        /// Altın Saray hâlâ ayaktaysa kıyının patronu sahneye çıkar.
        static bool PalaceAlive() => Game.I?.Find<Rivals>()?.Active.Exists(r => r.district == District.Coast) == true;

        /// Son mekânın açılışı daha büyüktür: konfeti yağar, kıyının eski patronu kapıya kadar gelir.
        static void Grand(Scene scene, bool line)
        {
            var at = SceneStage.Free(In + new Vector2(2.1f, -1.5f));
            var cast = scene.cast;
            bool palace = PalaceAlive();
            scene.confetti = true;
            scene.cast = s =>
            {
                cast(s);
                if (palace) s.Add(EventFaces.Of(Speaker.PalaceBoss), at, Act.Idle, In);
            };
            if (line) scene.beats[1].line = "From a coffee house to this, boss. I had to buy a new hat.";
            if (palace) scene.beats.Insert(2, Says(Speaker.PalaceBoss, "So the harbor has come to my coast. Sleep lightly, my dear.", at, 2.4f));
            foreach (var b in scene.beats) b.seconds = 2.9f; // dört parça da kısa kalsın
        }

        /// Ekip içeri girer, salon donar. Ne yapılacağını arkasından baskın kartı sorar.
        public static Scene Raid()
        {
            Actor haydar = null;
            var at = SceneStage.Free(In + new Vector2(2.1f, 0));
            var enter = Says(Speaker.Haydar, "Good evening, my friend. Nobody move, please.", In + new Vector2(.6f, 0), 3);
            enter.begin = _ => Sfx.Play("door");
            var room = Says(Speaker.Necmi, "Stay calm, boss. I have already hidden the good whisky.", default, 0);
            room.photo = NewsTexts.Raid;
            return new Scene
            {
                key = RaidScene,
                police = true,
                cast = s =>
                {
                    haydar = s.Add(EventFaces.Of(Speaker.Haydar), Out);
                    haydar.Walk(SceneStage.Way(In, at).Prepend(In), 1.5f, Act.Look, Vector2.zero, .9f);
                    for (int i = 0; i < 4; i++)
                    {
                        var to = SceneStage.Free(In + new Vector2(1.1f + i / 2 * 1.3f, i % 2 == 0 ? 1.2f : -1.2f));
                        s.Add(Officer(), Out).Walk(SceneStage.Way(In, to).Prepend(In), 2.8f, Act.Post, Vector2.zero, i * .3f);
                    }
                },
                beats = { enter, room, Says(Speaker.Haydar, "Now, shall we talk, or shall I start counting your tables?", at, 2.4f) }
            };
        }
        static Look Officer()
        {
            var l = Look.For(Role.Guard);
            (l.hat, l.gear, l.jacket, l.skirt) = (Hat.Cap, Gear.Badge, true, false);
            return l;
        }

        /// Eşyalar gitmiştir (Debt): adamlar son sandıkları taşır.
        public static Scene Seizure(IReadOnlyCollection<Lender> came)
        {
            bool shark = came.Contains(Lender.Shark), bank = came.Contains(Lender.Bank) || !shark, both = bank && shark;
            var boss = SceneStage.Free(In + new Vector2(1.7f, 1));
            var desk = SceneStage.Free(In + new Vector2(1.7f, -1.1f)); // ikisi birden gelince bankacının yeri
            var room = World.I.data.room;
            var men = Look.Of(Face.Gang);
            Look clerk = EventFaces.Of(Speaker.TaxInspector), riza = EventFaces.Of(Speaker.Riza);

            var first = Says(Speaker.RizasMen, "Nothing personal. Which one of these is the most expensive?", new Vector2(-room.w * .1f, 0), 4);
            first.photo = NewsTexts.Seizure;
            var last = Says(Speaker.Riza, "Three payments, three misses. I only take what the numbers say.", boss, 2.4f);
            if (bank && !shark)
            {
                (first.who, first.face) = ("The bank", clerk);
                (last.who, last.face, last.line) = ("The bank", clerk, "Sign here, please. And here, for the lamp.");
            }
            var beats = new List<Beat> { first, Says(Speaker.Necmi, "They are taking the good ones first, boss. At least they have taste.", In + new Vector2(.8f, 0), 3.2f), last };
            if (both)
            {
                var paper = Says(Speaker.TaxInspector, "The bank was here first, gentlemen. Sign here, please.", desk, 2.4f);
                paper.who = "The bank";
                beats.Insert(2, paper);
                foreach (var b in beats) b.seconds = 2.9f; // dört parça da kısa kalsın
            }
            return new Scene
            {
                key = SeizureScene,
                cast = s =>
                {
                    for (int i = 0; i < 4; i++)
                    {
                        var from = SceneStage.Free(new Vector2(room.w * (.05f + .08f * i), (i % 2 == 0 ? 1 : -1) * room.d * .22f));
                        var way = SceneStage.Way(from, In).Append(In).Append(Out).ToList();
                        var a = s.Add(shark && !(both && i % 2 == 1) ? men : Look.For(Role.Technician), from, Act.Idle, In);
                        s.Carry(a, "crate", .62f);
                        // yakındaki önce varır: kapıdan arka arkaya çıkarlar
                        a.Walk(way, Mathf.Clamp(SceneStage.Long(from, way) / (4.5f + i), .7f, 2.6f), Act.Idle, null, .4f + i * .25f);
                    }
                    s.Add(shark ? riza : clerk, boss, Act.Look, Vector2.zero);
                    if (both) s.Add(clerk, desk, Act.Look, Vector2.zero);
                },
                beats = beats
            };
        }

        /// Kutlama: herkes salonda, unvan ekranda, gıpta eden rakip kapıda.
        public static Scene NumberOne()
        {
            var middle = SceneStage.Free(Vector2.zero);
            var rival = SceneStage.Free(In + new Vector2(1.5f, .4f));
            var title = Title("Number one in the city", Goals.Of(Goals.NumberOne).title);
            title.begin = _ => { ClubGlow.Flicker(); Sfx.Play("win"); };
            var party = Says(Speaker.Necmi, "Number one, boss. I read the list three times, and it was still you.", middle, 3);
            party.photo = NewsTexts.NumberOne;
            bool palace = PalaceAlive();
            var scene = new Scene
            {
                key = FirstScene,
                confetti = true,
                cast = s =>
                {
                    s.Add(EventFaces.Of(Speaker.Necmi), middle, Act.Cheer, In);
                    for (int i = 0; i < 10; i++)
                    {
                        float turn = i * Mathf.PI * 2 / 10, far = i % 2 == 0 ? 1.5f : 2.4f;
                        s.Add(Look.For(i < 2 ? GuestType.Whale : i < 5 ? GuestType.Tourist : GuestType.None), SceneStage.Free(middle + new Vector2(Mathf.Cos(turn), Mathf.Sin(turn)) * far), Act.Cheer, middle);
                    }
                    if (palace) s.Add(EventFaces.Of(Speaker.PalaceBoss), rival, Act.Idle, middle);
                },
                beats = { title, party }
            };
            if (palace) scene.beats.Add(Says(Speaker.PalaceBoss, "Enjoy the top, my dear. I know every stair that leads down from it.", rival, 2.4f));
            return scene;
        }

        /// Veda gecesi (#942): Necmi defterinin son sayfasını okur, eski tanıdıklar kapıdadır. Gazeteye çıkmaz, F1'deki listede yoktur: oyun içinden gelir.
        public static Scene LastCall(List<OldFriend> friends)
        {
            // otelin tabelası kapının arkasını örter, kumarhanede içeride buluşurlar
            var by = In + new Vector2(Game.I.Home.tier == VenueDefs.All.Length ? 2.4f : 0, 0);
            var necmi = SceneStage.Free(by + new Vector2(1.4f, 1.1f));
            var title = Title("Last call", Game.I.Home.Shown);
            title.begin = _ => Sfx.Play("bell");
            return new Scene
            {
                key = LastScene,
                cast = s =>
                {
                    s.Add(EventFaces.Of(Speaker.Necmi), necmi, Act.Idle, In);
                    for (int i = 0; i < friends.Count; i++) s.Add(friends[i].Dress(), SceneStage.Free(by + new Vector2(2.2f + i % 2 * .7f, .2f - i * .9f)), Act.Look, necmi);
                },
                beats =
                {
                    title,
                    Says(Speaker.Necmi, "This is the last page of my book, boss. I left it for tonight.", necmi, 2.6f),
                    Says(Speaker.Necmi, $"Look who came: {OldFriend.List(friends)}.", by + new Vector2(2.3f, -.3f), 3)
                }
            };
        }

        // ---------- deneme ----------
        /// F1 menüsündeki adı ve sahnesi. 3. mekânın açılışı da buradan denenir.
        public static readonly (string name, Func<Scene> make)[] All =
        {
            ("Opening night: back room", () => Opening(VenueDefs.Of(1))),
            ("Opening night: nightclub", () => Opening(VenueDefs.Of(2))),
            ("Opening night: casino", () => Opening(VenueDefs.Of(3))),
            ("First raid", Raid),
            ("Seizure", () => Seizure(new[] { Lender.Shark })),
            ("Number one", NumberOne),
        };

        public override void Dev(DevMenu m)
        {
            foreach (var (name, make) in All)
                m.Button("Scene: " + name, () =>
                {
                    if (!stage || G.Venue == null || G.Phase is not (Phase.Day or Phase.Night)) { Hud.I.Toast("Only in the hall"); return; }
                    m.Toggle();
                    stage.Play(make());
                });
        }
    }
}
