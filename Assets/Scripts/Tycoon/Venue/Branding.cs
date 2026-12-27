using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Oyuncunun mekâna verdiği görünüş (#683). VenueData'da durur; 0 ve boş hep mekânın kendi hâlidir, alanı olmayan eski kayıt böyle açılır.
    /// Yalnız görüntüdür: hiçbir değere, fiyata ya da olaya karışmaz.
    [Serializable]
    public class HouseStyle
    {
        /// Oyuncunun yazdığı ad. Boşsa mekânın adı.
        public string sign = "";
        /// Tabelanın yazısı (0 boru, 1 ampul) ve rengi: Branding.Neons sırası.
        public int font, neon;
        /// Amblem: Emblem.Names sırası. Fiş rengi ve ötekiler: Branding'deki listelerin sırası.
        public int emblem, chips, light, awning, mat;
        public bool pots;
        /// 0 mekânın kendi hâli, 1 var, 2 yok.
        public int rope;
        public HouseStyle Clone() => (HouseStyle)MemberwiseClone();
    }

    /// Mekânın görünüşünü okuyan, değiştiren ve ekrana yansıtan yer. Çizimler BrandShapes'te, pencere BrandPanel'de.
    public class Branding : GameSystem
    {
        public const int NameLength = 12;
        public static readonly (string name, Pal colour)[] Neons = { ("Pink", Pal.GlowPink), ("Blue", Pal.GlowBlue), ("Gold", Pal.GlowWarm) };
        /// İlki mekânın kendi hâli.
        public static readonly (string name, Pal colour)[] ChipColours = { ("Mixed", Pal.LightGray), ("Orange", Pal.Orange), ("Teal", Pal.Teal), ("Pink", Pal.Pink), ("Purple", Pal.Purple) };
        public static readonly (string name, Pal colour)[] Awnings = { ("None", Pal.LightGray), ("Red", Pal.Red), ("Green", Pal.Green), ("Blue", Pal.Blue), ("Purple", Pal.Purple) };
        public static readonly (string name, Pal colour)[] MatColours = { ("Standard", Pal.LightGray), ("Red", Pal.Red), ("Green", Pal.GreenDark), ("Blue", Pal.Navy), ("Purple", Pal.WallViolet) };
        /// key: gece ana ışığın ve ortam ışığının çarpanı. lamp: duvar ışıklarının yaklaştığı renk.
        public static readonly (string name, Color key, Color lamp)[] Lights =
        {
            ("Standard", Color.white, Color.white),
            ("Warm", new Color(1.12f, .98f, .76f), new Color(1, .74f, .4f)),
            ("Purple", new Color(.92f, .8f, 1.2f), new Color(.65f, .36f, 1)),
            ("Red", new Color(1.2f, .78f, .76f), new Color(1, .28f, .26f)),
        };

        static readonly HouseStyle plain = new();
        /// Açık mekânın görünüşü. Eski modlarda ve mekân yokken sade hâli.
        public static HouseStyle Current => GameMode.HouseEdge && Game.I?.Venue is { } v ? v.style ??= new HouseStyle() : plain;

        /// Işık seçimi bozuk ya da yeni sürümden gelen kayıtta da taşmasın.
        public static T At<T>(T[] list, int i) => list[Mathf.Clamp(i, 0, list.Length - 1)];

        // ---------- ad ----------
        /// Tabelaya yazılabilen harfler: İngilizce harf, rakam, boşluk ve & ' - . !
        public static string Clean(string text)
        {
            var b = new StringBuilder();
            // FormD aksanı harften ayırır, tek başına kalan aksan çizilemediği için düşer; noktasız ı ayrılmaz
            foreach (char c in (text ?? "").Replace('\u0131', 'i').Normalize(NormalizationForm.FormD))
            {
                if (b.Length == NameLength) break;
                if (c == ' ' ? b.Length > 0 && b[^1] != ' ' : Glyphs.Has(c)) b.Append(c);
            }
            return b.ToString();
        }
        /// Cümle içinde: "the nightclub" ya da oyuncunun verdiği ad.
        public static string InText(string venue) =>
            VenueDefs.All.Any(v => v.name == venue) || string.IsNullOrEmpty(venue) ? "the " + (string.IsNullOrEmpty(venue) ? "venue" : venue).ToLowerInvariant() : venue;

        // ---------- değiştirmek ----------
        /// Görünüşü değiştirir ve salonu tazeler. Eşyalar yerinden oynamaz, geri alma listesi durur.
        public static void Set(Action<HouseStyle> change)
        {
            var s = Current;
            if (s == plain) return;
            change(s);
            s.sign = Clean(s.sign).Trim();
            Refresh();
        }
        static void Refresh()
        {
            if (World.I is not { } w || !w || w.data != Game.I.Venue.hall) return;
            if (w.room) w.room.Build(w.data);
            w.Repose();
            w.TouchPeople(); // biraz sonra kaydeder
            if (Crowd.I) foreach (var a in Crowd.I.all) if (a) Badge(a.body);
        }
        /// Kabuğun yeniden çizilmesi gerekiyor mu (RoomView)? Sade görünüşte boş.
        public static string ShellKey
        {
            get
            {
                var s = Current;
                return s.sign == "" && s.emblem + s.awning + s.mat + s.rope == 0 && !s.pots ? "" : $"|{s.sign}|{s.font}|{s.neon}|{s.emblem}|{s.awning}|{s.mat}|{s.pots}|{s.rope}";
            }
        }
        /// Üstünde fiş ya da kart olan eşyanın modeli amblemle ve fiş rengiyle değişir.
        static readonly HashSet<string> printed = new() { "blackjack", "roulette", "poker", "hilo", "barbut", "fortune", "coffee", "chips", "cashier" };
        public static string ItemKey(ItemData d)
        {
            if (!printed.Contains(d.type)) return "";
            var s = Current;
            return s.emblem + s.chips == 0 ? "" : $"|brand{s.emblem}.{s.chips}";
        }

        // ---------- personel ----------
        /// Yelekli personelin göğsündeki amblem. Amblem yoksa kaldırır.
        public static void Badge(PersonBody b)
        {
            if (!b || b.look.role is not (Role.Dealer or Role.Bartender or Role.Cashier or Role.Waiter or Role.Accountant)) return;
            var torso = b.torso;
            if (torso.Find("Badge") is { } old) { old.name = "gone"; if (Application.isPlaying) UnityEngine.Object.Destroy(old.gameObject); else UnityEngine.Object.DestroyImmediate(old.gameObject); }
            int kind = Current.emblem;
            if (kind == 0) return;
            var (mesh, subs) = PersonMesh.Get("badge" + kind, k => Shapes.Badge(k, kind));
            Mats.Spawn("Badge", mesh, subs, torso).transform.localPosition = new Vector3(0, 0, b.ChestShift);
        }

        // ---------- akış ----------
        /// Amblem ve fiş işletmenindir, yeni mekâna taşınır. Ad, ışık ve bina önü mekânındır.
        public override void MovedIn()
        {
            if (G.Core.past.Count == 0 || G.Core.past[^1].style is not { } old) return;
            (G.Venue.style.emblem, G.Venue.style.chips) = (old.emblem, old.chips);
        }

        public override void Dev(DevMenu m)
        {
            m.Row("House style", () => $"{G.Venue?.Shown}, {Emblem.Name(Current.emblem)}, {At(Lights, Current.light).name} light, {FrontQueue.Length(G.Get(Stat.Reputation))} in line",
                ("Sample", () => Set(Sample)),
                ("Next light", () => Set(s => s.light = (s.light + 1) % Lights.Length)),
                ("Reset", () => Set(Reset)));
        }
        public static void Sample(HouseStyle s)
        {
            (s.sign, s.font, s.neon, s.emblem, s.chips) = ("Lucky Ace", 0, 1, 5, 2);
            (s.light, s.awning, s.mat, s.pots, s.rope) = (1, 2, 2, true, 1);
        }
        public static void Reset(HouseStyle s)
        {
            s.sign = "";
            s.font = s.neon = s.emblem = s.chips = s.light = s.awning = s.mat = s.rope = 0;
            s.pots = false;
        }
    }
}
