using System.Collections.Generic;

namespace Casino.Tycoon
{
    /// Hırsızın notları (#912): püskürtülen soygun sonrası açık kalan güvenlik açıklarını söyler.
    /// Notlar kendi kaydında durur (Saves.cs değişmez); oyuncu önlemi alınca kapanır, yeni soygun eskilerini değiştirir.
    public class SecurityNotes : GameSystem<SecurityNotes.Save>
    {
        [System.Serializable]
        public class Save { public List<string> notes = new(); }

        /// Rapor satırlarının başı.
        public const string Prefix = "The thief's notes: ";
        /// Rapora en fazla bu kadar not düşer.
        public const int Most = 2;
        /// Açık notların anahtarları.
        public const string Guard = "guard", Camera = "camera", Vault = "vault";
        /// Notun altındaki tek cümle ipucu.
        public const string Hint = "A bouncer, a vault room or a camera that sees the cash stops the next robber.";

        public override int Order => 55;

        public static bool IsNote(string line) => line != null && line.StartsWith(Prefix);

        void Ensure() { if (Data.notes == null) Data.notes = new List<string>(); }

        // ---------- akış ----------
        public override void NewGame() { Data.notes = new List<string>(); Watch(); }
        public override void Loaded() { Ensure(); Watch(); Prune(); }
        public override void MovedIn() { Watch(); Prune(); }
        public override void DayStart() => Prune();
        public override void BuildUI(TycoonHud hud) => Watch();

        void Watch()
        {
            if (G == null) return;
            G.Changed -= OnStatChanged;
            G.Changed += OnStatChanged;
            if (G.Find<Staff>() is { } staff) { staff.Changed -= Prune; staff.Changed += Prune; }
            if (World.I) { World.I.Changed -= Prune; World.I.Changed += Prune; }
        }

        void OnStatChanged(Stat stat, float amount, string why) => Prune();

        // ---------- sorular ----------
        /// Şu an açık notların anahtarları. Kapananlar önce temizlenir.
        public IReadOnlyList<string> Open { get { Prune(); return Data.notes; } }

        /// Şu an açık notların rapor satırları.
        public List<string> Lines()
        {
            Prune();
            return Render();
        }

        List<string> Render()
        {
            var list = new List<string>(Data.notes.Count);
            foreach (var key in Data.notes) list.Add(Line(G, key));
            return list;
        }

        /// Notun rapor satırı: "The thief's notes: ...".
        public static string Line(Game g, string key) => key switch
        {
            Guard => Prefix + "no bouncer guards the cash.",
            Vault => Prefix + "there is no vault room.",
            Camera => Prefix + CameraGap(g),
            _ => Prefix + key
        };

        static string CameraGap(Game g)
        {
            if (Zones.Till(g) is not { } till) return "no camera sees the cash.";
            string name = VenueStats.Name(till.type, 1);
            if (name.Length > 0) name = char.ToLowerInvariant(name[0]) + name[1..];
            return $"no camera sees the cash at the {name}.";
        }

        // ---------- üretim ----------
        /// Soygun püskürtüldü: açık güvenlik açıklarını yeniden yaz. Eskiler düşer, en fazla iki not kalır.
        public void Repelled()
        {
            Ensure();
            Data.notes.Clear();
            foreach (var key in Gaps())
            {
                if (Data.notes.Count >= Most) break;
                Data.notes.Add(key);
            }
            WritePage(G.Core?.today, true);
        }

        List<string> Gaps()
        {
            var list = new List<string>(3);
            if ((G.Find<Staff>()?.Count(Role.Guard) ?? 0) == 0) list.Add(Guard);
            if (!Zones.SeesCash(G)) list.Add(Camera);
            if (!HasVault(G)) list.Add(Vault);
            return list;
        }

        static bool HasVault(Game g) => g.Find<Police>()?.HasVault == true || Rooms.Has(RoomKind.Vault);

        bool StillOpen(string key) => key switch
        {
            Guard => (G.Find<Staff>()?.Count(Role.Guard) ?? 0) == 0,
            Vault => !HasVault(G),
            Camera => !Zones.SeesCash(G),
            _ => false
        };

        // ---------- kapanış ve rapor ----------
        /// Oyuncunun aldığı önlemle kapanan notları siler; rapordaki satırları da temizler.
        public void Prune()
        {
            Ensure();
            if (G == null || G.Venue?.hall == null) return;
            int before = Data.notes.Count;
            Data.notes.RemoveAll(k => !StillOpen(k));
            if (Data.notes.Count == before) return;
            SyncPage(G.Report);
            SyncPage(G.Core?.today);
        }

        void SyncPage(NightReport page)
        {
            if (page?.notes == null || !page.notes.Exists(IsNote)) return;
            WritePage(page, true);
        }

        void WritePage(NightReport page, bool add)
        {
            if (page?.notes == null) return;
            page.notes.RemoveAll(IsNote);
            if (Data.notes.Count == 0) { page.thiefHint = ""; return; }
            if (!add) return;
            foreach (var line in Render()) page.notes.Add(line);
            page.thiefHint = Hint;
        }

        public override void NightEnd(NightReport report)
        {
            Prune();
            WritePage(report, true);
        }
    }
}
