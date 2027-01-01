using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Duvardaki hatıralar (#824): ilk gecenin fotoğrafı ve atlatılan büyük olayların pirinç plaketleri.
    /// Yalnız hatıradır: puan, para, cazibe ve zar değişmez.
    public class Memories : GameSystem<Memories.Save>
    {
        /// Duvardaki tek pirinç plaket.
        [Serializable] public class Plaque { public string what; public int night; }

        [Serializable]
        public class Save
        {
            /// Küçük JPG, base64; boş: henüz çekilmedi.
            public string photo = "";
            public int photoNight;
            public List<Plaque> plaques = new();
            /// Veda gecesinin plakası (#942): gecesi ve o geceki tabela adı. 0: asılmadı. Altı plaketten sayılmaz, düşmez.
            public int lastCall;
            public string lastSign = "";
        }

        public const int MaxPlaques = 6;
        public const string Raid = "Raid", Robbery = "Robbery", BurstPipe = "Burst pipe";
        static readonly string[] Samples = { Raid, Robbery, BurstPipe };

        public bool HasPhoto => !string.IsNullOrEmpty(Data.photo);
        public int PhotoNight => Data.photoNight;
        public IReadOnlyList<Plaque> Plaques => Data.plaques;

        /// Plakette görünen yazı: "Raid, night 14".
        public static string PlaqueText(Plaque p) => $"{p.what}, night {p.night}";

        /// Fotoğrafın altındaki geniş plakanın yazısı: "Last call, Golden Palace, night 61". Veda gecesi oynanmadıysa boş.
        public static string LastCallText(Save d) => d.lastCall == 0 ? "" : $"Last call, {d.lastSign}, night {d.lastCall}";

        /// Model önbelleği için sürüm anahtarı: plaketler değişince duvar eşyası kendini yeniler.
        public static string Key(Game g)
        {
            var data = g?.Find<Memories>()?.Data;
            if (data == null) return "";
            var list = data.plaques ?? new();
            var b = new StringBuilder(LastCallText(data));
            for (int i = 0; i < list.Count; i++)
            {
                if (i > 0) b.Append(';');
                b.Append(list[i].what).Append('@').Append(list[i].night);
            }
            return b.ToString();
        }

        // ---------- fotoğraf ve plaket ----------
        /// Fotoğrafı kaydeder ve duvardaki paylaşılan dokuyu yeniler.
        public void SetPhoto(string base64, int night)
        {
            Data.photo = base64 ?? "";
            Data.photoNight = string.IsNullOrEmpty(Data.photo) ? 0 : night;
            MemoryPhoto.Sync(Data.photo);
            Redraw();
        }

        /// Büyük bir olayı plakete yazar. Aynı gece aynı olayı iki kez yazmaz; 6'yı aşınca en eskisi düşer.
        public void Remember(string what) => RememberAt(what, G?.Night ?? 1);

        void RememberAt(string what, int night)
        {
            if (string.IsNullOrWhiteSpace(what)) return;
            Data.plaques ??= new();
            if (Data.plaques.Exists(p => p.what == what && p.night == night)) return;
            Data.plaques.Add(new Plaque { what = what, night = night });
            while (Data.plaques.Count > MaxPlaques) Data.plaques.RemoveAt(0);
            Redraw();
        }

        /// Veda gecesi sağ salim bitti: plakası asılır. Haciz de çözüldükten sonra Game.NextDay çağırır; baskın ya da haciz oyunu bitirdiyse buraya gelinmez (#1159).
        internal void LastCallDone()
        {
            if (G.Find<CareerBook>()?.LastNight != true || G.Home == null) return;
            (Data.lastCall, Data.lastSign) = (G.Night, G.Home.Shown);
            Redraw();
        }

        /// Duvardaki çerçeve yeni plaketi göstersin.
        void Redraw()
        {
            if (Application.isPlaying && World.I && World.I.data == G?.Venue?.hall) World.I.Repose();
        }

        // ---------- akış ----------
        public override void NewGame()
        {
            Data.photo ??= "";
            Data.plaques ??= new();
            MemoryPhoto.Sync(Data.photo);
        }

        public override void Loaded()
        {
            Data.photo ??= "";
            Data.plaques ??= new();
            MemoryPhoto.Sync(Data.photo);
        }

        public override void Tick(float dt)
        {
            if (HasPhoto || G.Skipping || G.Clock <= PaperView.PhotoAt || Narrator.Busy) return;
            if (!World.I || !IsoCamera.I || !IsoCamera.I.cam) return;
            // PaperView bu gece genel kareyi zaten çektiyse onu kullan; aynı kare iki kez çekilmesin.
            if (!PressPhoto.Has("")) PressPhoto.Take("", PressPhoto.BusiestTable(), 3.4f);
            var shot = PressPhoto.Shot("");
            if (!shot) return;
            string encoded = PressPhoto.ToJpgBase64(shot);
            if (!string.IsNullOrEmpty(encoded)) SetPhoto(encoded, G.Night);
        }

        // ---------- F1 ----------
        public override void Dev(DevMenu m)
        {
            m.Button("Take the first night photo", TakeDevPhoto);
            m.Button("Add a plaque", AddDevPlaque);
        }

        void TakeDevPhoto()
        {
            if (!World.I || !IsoCamera.I || !IsoCamera.I.cam) { Hud.I?.Toast("Only in the hall"); return; }
            Texture2D shot = G.Phase == Phase.Night && PressPhoto.Has("") ? PressPhoto.Shot("") : null;
            bool owned = !shot;
            if (owned) shot = PressPhoto.Shoot(PressPhoto.BusiestTable(), 3.4f);
            string encoded = PressPhoto.ToJpgBase64(shot);
            if (owned && shot)
            {
                if (Application.isPlaying) UnityEngine.Object.Destroy(shot);
                else UnityEngine.Object.DestroyImmediate(shot);
            }
            if (string.IsNullOrEmpty(encoded)) return;
            SetPhoto(encoded, G.Night);
            if (G.Phase == Phase.Day) Trophies.Hang(G);
            Hud.I?.Toast("First night photo taken", true);
        }

        void AddDevPlaque()
        {
            int night = G?.Night ?? 1;
            string pick = null;
            foreach (var sample in Samples)
                if (!Data.plaques.Exists(p => p.what == sample && p.night == night)) { pick = sample; break; }
            if (pick == null)
            {
                foreach (var p in Data.plaques) night = Math.Max(night, p.night);
                night++;
                pick = Samples[Data.plaques.Count % Samples.Length];
            }
            RememberAt(pick, night);
            Hud.I?.Toast($"Added: {pick}, night {night}", true);
        }
    }
}
