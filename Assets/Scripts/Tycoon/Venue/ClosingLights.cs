using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Kapanışta sırayla çekilen sesler (#917): makineler, masalar, bar ile uğultu, en son müzik ve odanın kendi sesi.
    public enum ClosingSound { Machines, Tables, Bar, Music }

    /// Kapanışta sönen lambalar (#831): önce slotlar, sonra masalar ve ötekiler, en son bar. Yalnız görüntüdür, hesaba karışmaz.
    /// Oyunun hızıyla akar, duraklatınca bekler. Sabah olunca hepsi yeniden yanar.
    public class ClosingLights
    {
        /// Bütün sönme (saniye, 1x hızda). Karar: en çok 3.
        public const float Seconds = 2.8f;
        /// Her öbek kendi içinde tek tek söner: ne zaman başlar, ne kadar sürer.
        static readonly (float from, float takes)[] Groups = { (0, .8f), (.9f, .9f), (Seconds, 0) };

        /// 0 slotlar, 1 masalar ve ötekiler, 2 bar.
        public static int GroupOf(string category) => category == Catalog.Get("slot").cat ? 0 : category == Catalog.Get("bar").cat ? 2 : 1;
        /// Öbeğinin count eşyasından index'incisi kaçıncı saniyede söner?
        public static float TimeOf(int group, int index, int count) => Groups[group].from + Groups[group].takes * (count > 1 ? index / (count - 1f) : 0);

        /// Seslerin çekilişi lambaların sırasını izler; müzikten sonra kısa bir suskunluk kalır.
        static readonly (float from, float takes)[] Fades = { (0, .8f), (.8f, .9f), (1.5f, .6f), (2, .6f) };
        /// Kapanışın time. saniyesinde sesin kalan payı, 0-1.
        public static float SoundAt(ClosingSound s, float time) => 1 - Mathf.SmoothStep(0, 1, Mathf.Clamp01((time - Fades[(int)s].from) / Fades[(int)s].takes));
        static ClosingLights now;
        /// Süren kapanışta sesin payı. Kapanış yoksa 1, oyuncu tıklayıp geçtiyse 0.
        public static float Sound(ClosingSound s) => now == null ? 1 : now.Skipped ? 0 : SoundAt(s, now.time);

        readonly List<(PlacedItem item, float at)> waiting = new();
        readonly List<PlacedItem> touched = new();
        float time;
        bool on;

        /// Oyuncu tıkladı: gece beklemeden biter.
        public bool Skipped { get; private set; }
        public bool Done => on && (Skipped || time >= Seconds);
        /// Salonun genel ışığı ne kadar kısıldı, 0-1. Bardan önce biter: son lamba karanlıkta tek başına yanar.
        public float Hush => on ? Mathf.Clamp01(time / Groups[1].from / 2) : 0;

        public void Begin(World world)
        {
            End();
            on = true;
            now = this;
            foreach (var group in world.items.Values.GroupBy(p => GroupOf(p.def.cat)))
            {
                var row = group.OrderBy(p => p.transform.position.x + p.transform.position.z).ToList();
                for (int i = 0; i < row.Count; i++)
                {
                    row[i].Hold();
                    touched.Add(row[i]);
                    waiting.Add((row[i], TimeOf(group.Key, i, row.Count)));
                }
            }
        }

        public void Step(float dt)
        {
            if (!on) return;
            time += dt;
            for (int i = waiting.Count - 1; i >= 0; i--)
            {
                if (time < waiting[i].at) continue;
                if (waiting[i].item) waiting[i].item.Sleep();
                waiting.RemoveAt(i);
            }
        }

        public void Skip() { if (!on) return; Skipped = true; Step(Seconds); }

        /// Sabah: bütün eşyalar uyanır.
        public void End()
        {
            foreach (var p in touched) if (p) p.Wake();
            touched.Clear(); waiting.Clear();
            time = 0; on = Skipped = false;
            if (now == this) now = null;
        }
    }
}
