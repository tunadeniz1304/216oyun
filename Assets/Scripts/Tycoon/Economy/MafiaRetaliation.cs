using System;
using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Mafya misillemesi, çelik kepenk, zırhlı cam ve dış fedai kulübesi sayıları (#1262).
    public static class MafiaNumbers
    {
        public static readonly int[] ArmoredGlassPrice = { 450, 1800, 3800 };
        public static readonly int[] SteelShutterPrice = { 650, 2400, 4800 };
        public static readonly int[] GuardBoothPrice = { 550, 2100, 4200 };

        public const int DriveByReputationLoss = 3;
        public const int DriveBySatisfactionLoss = 10;
        public const int DriveByHeat = 4;

        public const int ShutterMaxHits = 2;
        public const int ShutterDriveByHeat = 2;
        public const int ShutterDriveBySatisfactionLoss = 3;

        public const int BulletHolesKeepReputation = 2;
        public const int BulletHolesKeepHeat = 2;

        public const int SledgehammerSatisfactionLoss = 8;
        public const int SledgehammerHeat = 5;
        public const int SledgehammerReputationLoss = 2;
        public const float SledgehammerSeconds = 18f;

        public const int BoothSecurityBonus = 5;
        public const int ShutterPrivacyBonus = 4;
        public const int ArmoredSecurityBonus = 4;

        public const float DriveByDuration = 5.5f;
        public const float DriveByShotTime = 1.6f;
        public const float DriveByLightsOutTime = 3.5f;

        public static int ByTier(int[] list, int tier) => list[Mathf.Clamp(tier, 1, list.Length) - 1];
    }

    /// Mafya misillemesi (#1262):
    /// 1) Geçen Arabanın Farları: sokaktan ağır geçen arabadan vitrine kurşun sıkılır; cam kırılır, ışıklar söner, müzik kesilir, müşteriler yere kapaklanır.
    /// 2) Çelik Kepenk: binaya doğal oturan kepenk kurşunlamayı karşılar.
    /// 3) Dış Fedai Kulübesi: kapı önünde değil dışta/yanda konumlanır, güvenlik ve balyoz savunması verir.
    public class MafiaRetaliation : GameSystem<MafiaRetaliation.Save>
    {
        [Serializable]
        public class Save
        {
            public int hostility;
            public bool driveByPending;
            public bool aftermathPending;
            public bool bulletHoles;
            public bool armoredGlass;
            public bool steelShutter;
            public bool guardBooth;
            public int driveByCount;
            public int sledgehammerCount;
            public int shutterHits;
        }

        public override int Order => 25; // Events (20) PlanDay sonrasında çalışsın

        public bool DriveByActive { get; private set; }
        public bool ShutterClosed { get; private set; }
        public bool PreviewShutter { get; private set; }
        public bool ShowShutterClosed => ShutterClosed || PreviewShutter;

        float driveByTimer;
        bool shotFired;
        bool lightsCutByUs;
        float scheduledAt = -1f;
        UnityEngine.UIElements.VisualElement hudPanel;
        UnityEngine.UIElements.Label hudHostility, hudProt;

        public int ArmoredGlassCost => MafiaNumbers.ByTier(MafiaNumbers.ArmoredGlassPrice, G.Venue?.tier ?? 1);
        public int SteelShutterCost => MafiaNumbers.ByTier(MafiaNumbers.SteelShutterPrice, G.Venue?.tier ?? 1);
        public int GuardBoothCost => MafiaNumbers.ByTier(MafiaNumbers.GuardBoothPrice, G.Venue?.tier ?? 1);

        public override void Loaded()
        {
            // Eski kayitlarda celik kepenk varken hak sayaci yoksa 1 hak taninir
            if (Data.steelShutter && Data.shutterHits <= 0) Data.shutterHits = 1;
        }

        public override void MovedIn()
        {
            // Mekan degisince koruma ekipmanlari ve mermi delikleri yeni mekana tasinmaz
            Data.aftermathPending = false;
            Data.bulletHoles = false;
            Data.armoredGlass = false;
            Data.steelShutter = false;
            Data.guardBooth = false;
            Data.shutterHits = 0;
            DriveByActive = false;
            ShutterClosed = false;
            lightsCutByUs = false;
            scheduledAt = -1f;
            RefreshHud();
        }

        public void AddHostility(int amount)
        {
            Data.hostility = Mathf.Max(0, Data.hostility + amount);
            if (Data.hostility >= 1) Data.driveByPending = true;
            else Data.driveByPending = false;
            RefreshHud();
        }

        /// Misilleme gerceklestiginde veya harac odendiginde mafya dusmanligi azalir.
        public void CoolHostility(int amount = 1)
        {
            if (amount <= 0) return;
            AddHostility(-amount);
        }

        public bool BuySteelShutter()
        {
            if (G.Phase != Phase.Day || Data.steelShutter || G.Cash < SteelShutterCost) return false;
            G.Add(Stat.Cash, -SteelShutterCost, "Steel shutter");
            Data.steelShutter = true;
            Data.shutterHits = MafiaNumbers.ShutterMaxHits;
            Sfx.Play("shutter");
            RefreshHud();
            return true;
        }

        public bool BuyGuardBooth()
        {
            if (G.Phase != Phase.Day || Data.guardBooth || G.Cash < GuardBoothCost) return false;
            G.Add(Stat.Cash, -GuardBoothCost, "Bouncer booth");
            Data.guardBooth = true;
            Sfx.Play("place");
            RefreshHud();
            return true;
        }

        public void InstallArmoredGlass()
        {
            Data.armoredGlass = true;
            Data.bulletHoles = false;
            Data.aftermathPending = false;
        }

        public void KeepBulletHoles()
        {
            Data.bulletHoles = true;
            Data.aftermathPending = false;
            G.Add(Stat.Reputation, MafiaNumbers.BulletHolesKeepReputation, "Bullet-holed window");
            G.Add(Stat.Heat, MafiaNumbers.BulletHolesKeepHeat, "Bullet-holed window");
        }

        /// Gece kurşunlama olayını başlatır.
        public bool TriggerDriveBy()
        {
            if (G.Phase != Phase.Night || DriveByActive) return false;
            DriveByActive = true;
            driveByTimer = 0f;
            shotFired = false;
            lightsCutByUs = false;
            scheduledAt = -1f;
            if (!G.Skipping)
            {
                Surroundings.I?.SendMafiaCar();
            }
            return true;
        }

        public override void DayStart()
        {
            DriveByActive = false;
            ShutterClosed = false;
            lightsCutByUs = false;
            scheduledAt = -1f;
            if (Data.aftermathPending && !G.Skipping && G.Find<Events>() is { } ev && !ev.Data.waiting.Contains("7.4"))
                ev.Data.waiting.Add("7.4");
        }

        public override void NightStart()
        {
            DriveByActive = false;
            ShutterClosed = false;
            PreviewShutter = false;
            lightsCutByUs = false;
            scheduledAt = -1f;
            if (Data.hostility > 0 && G.Night > 3 && !G.Skipping)
            {
                if (Data.driveByPending || G.Dice("mafia driveby " + G.Night).NextDouble() < 0.28)
                    scheduledAt = 18f + (float)G.Dice("mafia time " + G.Night).NextDouble() * 22f;
            }
        }

        public override void Tick(float dt)
        {
            if (G.Phase != Phase.Night) return;
            if (!DriveByActive && scheduledAt > 0 && G.Clock >= scheduledAt)
            {
                scheduledAt = -1f;
                TriggerDriveBy();
            }
            if (!DriveByActive) return;

            driveByTimer += dt;
            if (!shotFired && driveByTimer >= MafiaNumbers.DriveByShotTime)
            {
                ResolveShot();
            }
            if (lightsCutByUs && driveByTimer >= MafiaNumbers.DriveByShotTime + MafiaNumbers.DriveByLightsOutTime)
            {
                lightsCutByUs = false;
                if (!Patrol.Outside) G.LightsOff = false;
            }
            if (driveByTimer >= MafiaNumbers.DriveByDuration)
            {
                DriveByActive = false;
                ShutterClosed = false;
            }
        }

        void ResolveShot()
        {
            shotFired = true;
            Data.driveByCount++;
            CoolHostility(1);
            if (!G.Skipping) Sfx.Play("gunshot");

            if (Data.steelShutter)
            {
                ShutterClosed = true;
                if (!G.Skipping) Sfx.Play("shutter");
                DuckCrowd(1.0f);
                // Kepenk cami korur ama sokaktaki silah sesi yine de isi ve korku yaratir, kepenk yipranir
                G.Add(Stat.Heat, MafiaNumbers.ShutterDriveByHeat, "Drive-by on shutter");
                G.Add(Stat.Satisfaction, -MafiaNumbers.ShutterDriveBySatisfactionLoss, "Drive-by on shutter");
                if (Data.shutterHits > 0) Data.shutterHits--;
                if (Data.shutterHits <= 0)
                {
                    Data.steelShutter = false;
                    Hud.I?.Toast("Steel shutter was wrecked by gunfire!", false);
                }
                RefreshHud();
                return;
            }
            if (Data.armoredGlass)
            {
                if (!G.Skipping) Sfx.Play("knock");
                DuckCrowd(1.2f);
                RefreshHud();
                return;
            }

            // Normal cam kırılır, ışıklar söner, müzik kesilir, müşteriler yere kapaklanır.
            if (!G.Skipping) Sfx.Play("glassbreak");
            if (!G.LightsOff)
            {
                G.LightsOff = true;
                lightsCutByUs = true;
            }
            DuckCrowd(4.0f);
            Data.bulletHoles = true;
            Data.aftermathPending = true;
            G.Add(Stat.Satisfaction, -MafiaNumbers.DriveBySatisfactionLoss, "Drive-by shooting");
            G.Add(Stat.Heat, MafiaNumbers.DriveByHeat, "Drive-by shooting");
            G.Add(Stat.Reputation, -MafiaNumbers.DriveByReputationLoss, "Drive-by shooting");
            RefreshHud();
        }

        internal static void DuckCrowd(float seconds)
        {
            if (!Crowd.I) return;
            foreach (var a in Crowd.I.all)
                if (a && a.role == Role.Guest && !a.wantsOut)
                    a.Duck(seconds);
        }

        public override void Mods(ModSheet m)
        {
            if (Data.steelShutter) m.Add(Mod.Privacy, MafiaNumbers.ShutterPrivacyBonus, "Steel shutter");
            if (Data.guardBooth) m.Add(Mod.Security, MafiaNumbers.BoothSecurityBonus, "Bouncer booth");
            if (Data.armoredGlass) m.Add(Mod.Security, MafiaNumbers.ArmoredSecurityBonus, "Armored glass");
        }

        public override void BuildUI(TycoonHud hud)
        {
            hudPanel = hud.Panel("MafiaStatus", Slot.Right, When.Always, "BossTribute");
            hudPanel.AddToClassList("mafia-panel");
            hudPanel.Add(Hud.Text("MAFIA", "mafia-title"));
            hudPanel.Add(hudHostility = Hud.Text("", "mafia-hostile"));
            hudPanel.Add(hudProt = Hud.Text("", "mafia-prot"));
            RefreshHud();
        }

        internal void RefreshHud()
        {
            if (hudPanel == null) return;
            bool show = Data.hostility > 0 || Data.steelShutter || Data.guardBooth || Data.armoredGlass;
            hudPanel.style.display = show ? UnityEngine.UIElements.DisplayStyle.Flex : UnityEngine.UIElements.DisplayStyle.None;
            if (!show) return;

            if (hudHostility != null)
            {
                hudHostility.text = Data.hostility > 0 ? $"Hostility: {Data.hostility}" : "Hostility: 0 (Calm)";
                hudHostility.EnableInClassList("mafia-hostile", Data.hostility > 0);
                hudHostility.EnableInClassList("mafia-calm", Data.hostility == 0);
            }
            if (hudProt != null)
            {
                var parts = new List<string>(3);
                if (Data.steelShutter) parts.Add($"Shutter ({Data.shutterHits}/{MafiaNumbers.ShutterMaxHits})");
                if (Data.guardBooth) parts.Add("Bouncer booth");
                if (Data.armoredGlass) parts.Add("Armored glass");
                hudProt.text = parts.Count > 0 ? string.Join(" · ", parts) : "No street protection";
            }
        }

        public override void Dev(DevMenu m)
        {
            m.Row("Mafia hostility", () => $"{Data.hostility} (drive-bys: {Data.driveByCount}, balyoz: {Data.sledgehammerCount})");
            m.Row("Protection", () => $"Shutter={Data.steelShutter}({Data.shutterHits}) Booth={Data.guardBooth} Armored={Data.armoredGlass} Holes={Data.bulletHoles}");
            m.Button("Hostility +1", () => AddHostility(1));
            m.Button("Hostility -1", () => CoolHostility(1));
            m.Button("Trigger drive-by shooting", () =>
            {
                if (G.Phase != Phase.Night) { Hud.I?.Toast("Open the doors for night first"); return; }
                TriggerDriveBy();
            });
            m.Button("Trigger Balyoz Night (7.5)", () =>
            {
                if (G.Phase != Phase.Night) { Hud.I?.Toast("Open the doors for night first"); return; }
                if (G.Find<Events>()?.Start("7.5") == null) Hud.I?.Toast("Need at least one table/machine inside");
            });
            m.Button("Open Drive-by aftermath card (7.4)", () =>
            {
                Data.aftermathPending = true;
                G.Find<Events>()?.Open("7.4");
            });
            m.Button("Toggle Steel Shutter", () =>
            {
                Data.steelShutter = !Data.steelShutter;
                Data.shutterHits = Data.steelShutter ? MafiaNumbers.ShutterMaxHits : 0;
                if (!Data.steelShutter) PreviewShutter = false;
                RefreshHud();
            });
            m.Button("Preview Shutter Down", () =>
            {
                if (!Data.steelShutter) { Data.steelShutter = true; Data.shutterHits = MafiaNumbers.ShutterMaxHits; }
                PreviewShutter = !PreviewShutter;
                Sfx.Play("shutter");
                RefreshHud();
            });
            m.Button("Toggle Bouncer Booth", () => { Data.guardBooth = !Data.guardBooth; RefreshHud(); });
            m.Button("Toggle Bullet-Hole Glass", () => Data.bulletHoles = !Data.bulletHoles);
            m.Button("Toggle Armored Glass", () =>
            {
                Data.armoredGlass = !Data.armoredGlass;
                if (Data.armoredGlass) Data.bulletHoles = false;
            });
        }
    }

    /// 7.4 Kurşunlama ertesi sabahı: zırhlı cam taktır ya da kurşun deliklerini hatıra/gözdağı olarak bırak (#1262).
    public class DriveByAftermathEvent : CardEvent
    {
        public override string Id => "7.4";
        public override string Default => "keep";
        public override Urgency Urgency => Urgency.Urgent;
        public override bool Morning => true;
        public override float Weight => 0; // Rastgele gelmez, kurşunlama sonrası açılır

        MafiaRetaliation Mafia => G.Find<MafiaRetaliation>();
        int ArmoredCost => Mafia?.ArmoredGlassCost ?? MafiaNumbers.ByTier(MafiaNumbers.ArmoredGlassPrice, G.Venue?.tier ?? 1);

        public override bool CanHappen() => Mafia?.Data.aftermathPending == true;
        public override bool Prepare() => Mafia != null;

        public override int Cost(string key) => key == "armored" ? ArmoredCost : 0;

        public override StatChange[] Effects(string key) => key switch
        {
            "keep" => new[] { Change(Stat.Reputation, MafiaNumbers.BulletHolesKeepReputation), Change(Stat.Heat, MafiaNumbers.BulletHolesKeepHeat) },
            _ => None
        };

        public override Outcome Choose(string key)
        {
            if (key == "armored") Mafia?.InstallArmoredGlass();
            else Mafia?.KeepBulletHoles();
            return Outcome.Done;
        }
    }

    /// 7.5 Balyoz Gecesi: mafya adamları salona girip bir masayı/eşyayı balyozla hedef alır (#1262).
    public class SledgehammerEvent : InstantEvent
    {
        static readonly Role[] guard = { Role.Guard };
        readonly List<Agent> thugs = new();

        public override string Id => "7.5";
        public override Ico Icon => Ico.Alarm;
        public override float IconHeight => 1.9f;
        public override float Seconds => MafiaNumbers.SledgehammerSeconds;
        public override float Chance
        {
            get
            {
                if (Mafia == null || Mafia.Data.hostility <= 0) return 0f;
                float baseChance = Mathf.Min(0.55f, 0.18f + Mafia.Data.hostility * 0.12f);
                return Mafia.Data.guardBooth ? baseChance * 0.5f : baseChance;
            }
        }
        public override Role[] Helpers => guard;
        public override float WorkSeconds => 2.5f;
        /// Gönderilecek fedai yoksa adamlar ancak harcını alınca gider (#1365).
        public override int Cost(Live e) => Wear.CanGo(G, Role.Guard, e) ? 0 : StaffEventTuning.ByTier(DebtNumbers.Protection, G.Venue.tier);
        public override string Hint(Live e) => "Mafia thugs are heading for a table. " + (e.Told > 0 ? $"Pay them {Lang.Money(e.Told)} to leave." : "Send a bouncer.");
        public override string SolvedText(Live e) => e.Spent > 0 ? "They count the money and walk out." : base.SolvedText(e);

        MafiaRetaliation Mafia => G.Find<MafiaRetaliation>();

        ItemData FindTarget()
        {
            if (G.Venue?.hall?.items == null) return null;
            foreach (var it in G.Venue.hall.items)
                if (!it.broken && Economy.IsGame(it))
                    return it;
            return G.Venue.hall.items.Find(i => !i.broken);
        }

        public override bool CanHappen() => Mafia?.Data.hostility > 0 && G.Night > 3 && FindTarget() != null;

        public override bool Place(Live e)
        {
            var target = FindTarget();
            if (target == null) return false;
            e.item = target.id;

            if (World.I && Crowd.I && World.I.items.TryGetValue(target.id, out var placed))
            {
                var at = placed.Footprint.c;
                var door = Crowd.I.DoorInside;
                if (!World.I.nav.Nearest(at - placed.Footprint.ay * (placed.Footprint.h.y + .45f), 4, out e.spot, Mathf.Max(1, World.I.nav.Region(door))))
                    e.spot = door;
                var spot = e.spot;
                var face = new Vector3(at.x, 0, at.y);
                thugs.Clear();
                for (int i = 0; i < 2; i++)
                {
                    var thug = Crowd.I.Send(Role.Brawler, Look.Of(Face.Gang));
                    thug.hurry = 1.35f;
                    var p = spot + new Vector2((i == 0 ? -.22f : .22f), 0);
                    thug.brain = a => { if (!a.GoNear(p, Act.Fight, 60, face)) a.Halt(Act.Fight, 1); };
                    thugs.Add(thug);
                }
            }
            if (Mafia != null) Mafia.Data.sledgehammerCount++;
            return true;
        }

        public override void Solved(Live e)
        {
            if (e.Spent == 0) // müşteri kavgası değildir: fights sayacına yazılmaz
            {
                if (!G.Skipping) Sfx.Play("fight");
                G.Add(Stat.Reputation, 1, "Stopped mafia thugs");
                G.Add(Stat.Heat, 3, "Fought off mafia thugs");
            }
            Mafia?.CoolHostility(1);
            Leave();
        }

        public override void Missed(Live e)
        {
            if (!G.Skipping) Sfx.Play("sledgehammer");
            if (G.Venue?.hall?.items.Find(i => i.id == e.item) is { } target) target.broken = true;
            MafiaRetaliation.DuckCrowd(2.5f);
            G.Add(Stat.Satisfaction, -MafiaNumbers.SledgehammerSatisfactionLoss, "Sledgehammer attack");
            G.Add(Stat.Heat, MafiaNumbers.SledgehammerHeat, "Sledgehammer attack");
            G.Add(Stat.Reputation, -MafiaNumbers.SledgehammerReputationLoss, "Sledgehammer attack");
            Mafia?.CoolHostility(1);
            Leave();
        }

        void Leave()
        {
            foreach (var t in thugs)
            {
                if (!t) continue;
                t.brain = null;
                t.wantsOut = true;
                t.hurry = 1.4f;
            }
            thugs.Clear();
        }
    }
}
