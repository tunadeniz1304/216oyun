using System.Collections.Generic;
using System.Globalization;
using Casino.Tycoon;
using UnityEngine;

namespace Casino
{
    /// Tüplü ekranın yeri: ortası, eğimi, metre olarak boyu, piksel olarak boyu ve camın kabarıklığı.
    public struct ScreenFrame
    {
        public Vector3 at; public float tilt, w, h, bulge; public int cols, rows;
        public Quaternion Rot => Quaternion.Euler(tilt, 0, 0);
        public Vector3 Out => Rot * Vector3.back;
        /// Piksel noktasının camın üstündeki yeri. Her katman bir öncekinin biraz önünde durur.
        public Vector3 On(float x, float y, int layer)
        {
            float a = x / cols * 2 - 1, b = y / rows * 2 - 1;
            return at + Rot * new Vector3(a * w / 2, b * h / 2, -bulge * (1 - (a * a + b * b) / 2) - layer * .0012f);
        }
    }

    /// Ekrana çizilen büyük pikselli resim. Her piksel paletten renk alan küçük bir dörtgendir: doku gerekmez, uzaktan bulanmaz.
    public class ScreenCanvas
    {
        public readonly ScreenFrame F; public int Cols => F.cols; public int Rows => F.rows;
        readonly List<Vector3> v = new(); readonly List<Vector2> uv = new(); readonly List<int> tri = new(); readonly List<Vector3> n = new();
        public ScreenCanvas(ScreenFrame f) => F = f;

        public void Clear() { v.Clear(); uv.Clear(); tri.Clear(); n.Clear(); }

        /// Sol alt köşesi (x, y) olan dörtgen; ekranın dışında kalan yanı kesilir. Büyük olan parçalara bölünür ki cama otursun.
        public void Box(float x, float y, float w, float h, Pal c, int layer = 1)
        {
            float x1 = Mathf.Min(x + w, Cols), y1 = Mathf.Min(y + h, Rows); x = Mathf.Max(x, 0); y = Mathf.Max(y, 0);
            if (x1 <= x || y1 <= y) return;
            int nx = Mathf.CeilToInt((x1 - x) / Cols * 6 - .01f), ny = Mathf.CeilToInt((y1 - y) / Rows * 6 - .01f);
            var u = Palette.UV(c); var normal = F.Out;
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < ny; j++)
                {
                    float a = Mathf.Lerp(x, x1, i / (float)nx), b = Mathf.Lerp(x, x1, (i + 1f) / nx), d = Mathf.Lerp(y, y1, j / (float)ny), e = Mathf.Lerp(y, y1, (j + 1f) / ny);
                    int o = v.Count;
                    v.Add(F.On(a, d, layer)); v.Add(F.On(a, e, layer)); v.Add(F.On(b, e, layer)); v.Add(F.On(b, d, layer));
                    for (int k = 0; k < 4; k++) { uv.Add(u); n.Add(normal); }
                    tri.Add(o); tri.Add(o + 1); tri.Add(o + 2); tri.Add(o); tri.Add(o + 2); tri.Add(o + 3);
                }
        }

        /// Satırlar yukarıdan aşağı. Boşluk saydamdır, harfin rengini `ink` söyler. Yan yana aynı pikseller tek dörtgen olur.
        public void Sprite(string[] rows, float x, float y, float size, System.Func<char, Pal> ink, int layer = 2)
        {
            for (int r = 0; r < rows.Length; r++)
            {
                string s = rows[r]; float top = y + (rows.Length - r) * size;
                for (int i = 0; i < s.Length;) { int j = i; while (j < s.Length && s[j] == s[i]) j++; if (s[i] != ' ' && s[i] != '.') Box(x + i * size, top - size, (j - i) * size, size, ink(s[i]), layer); i = j; }
            }
        }

        public static float Width(string text) { float w = 0; foreach (char c in text) w += (c == ' ' ? 2 : PixelFont.Of(c)[0].Length) + 1; return w - 1; }
        /// Yazıyı verilen genişliğe sığdırıp ortalar. y: yazının ortası, most: bir pikselin en büyük boyu.
        public void Text(string text, float x, float y, float width, float most, Pal c, int layer = 3)
        {
            float size = Mathf.Min(most, width / Width(text)), at = x + (width - Width(text) * size) / 2;
            foreach (char ch in text) { if (ch != ' ') { var g = PixelFont.Of(ch); Sprite(g, at, y - g.Length * size / 2, size, _ => c, layer); at += g[0].Length * size; } else at += 2 * size; at += size; }
        }

        /// Hareketsiz resim, eşyanın paylaşılan modeline girer.
        public void Into(MeshKit k) { var old = k.S; k.S = Sub.Glow; k.Raw(v, uv, tri, F.Out); k.S = old; }
        public void Into(Mesh m) { m.Clear(); m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(tri, 0); }
    }

    /// 5 piksel boyunda harfler.
    static class PixelFont
    {
        static readonly Dictionary<char, string[]> map = Read(
            "0 ### #.# #.# #.# ###|1 .#. ##. .#. .#. ###|2 ### ..# ### #.. ###|3 ### ..# ### ..# ###|4 #.# #.# ### ..# ..#|5 ### #.. ### ..# ###|6 ### #.. ### #.# ###|7 ### ..# ..# .#. .#.|8 ### #.# ### #.# ###|9 ### #.# ### ..# ###|" +
            ". . . . . #|/ ..# ..# .#. #.. #..|x ... #.# .#. #.# ...|T# #.### #.#.# #.#.# #.#.# #.###|" +
            "A .#. #.# ### #.# #.#|B ##. #.# ##. #.# ##.|C .## #.. #.. #.. .##|D ##. #.# #.# #.# ##.|E ### #.. ##. #.. ###|F ### #.. ##. #.. #..|G .## #.. #.# #.# .##|H #.# #.# ### #.# #.#|I # # # # #|J ..# ..# ..# #.# .#.|K #.# #.# ##. #.# #.#|L #.. #.. #.. #.. ###|" +
            "M #...# ##.## #.#.# #...# #...#|N #..# ##.# #.## #..# #..#|O ### #.# #.# #.# ###|P ##. #.# ##. #.. #..|Q ### #.# #.# ### ..#|R ##. #.# ##. #.# #.#|S .## #.. .#. ..# ##.|T ### .#. .#. .#. .#.|U #.# #.# #.# #.# ###|V #.# #.# #.# #.# .#.|W #...# #...# #.#.# ##.## #...#|Y #.# #.# .#. .#. .#.");
        /// Karttaki 10: iki rakam tek harf yerine sığar.
        public const char Ten = '\u2469';
        static Dictionary<char, string[]> Read(string all)
        {
            var d = new Dictionary<char, string[]>();
            foreach (var g in all.Split('|')) { var p = g.Split(' '); d[p[0] == "T#" ? Ten : p[0][0]] = new[] { p[1], p[2], p[3], p[4], p[5] }; }
            return d;
        }
        public static string[] Of(char c) => map[c];
    }

    /// Makinelerin ekranında ne görünür. Verilen anı baştan çizer; aynı el ve aynı an hep aynı resmi verir.
    public static class ScreenArt
    {
        public static ScreenFrame Frame(string type) => type switch
        {
            _ when GamePacks.Of(type) is { } pack => pack.Frame,
            "rocket" => new() { at = new Vector3(0, 1.115f, .165f), tilt = 14, w = .47f, h = .4f, bulge = .022f, cols = 36, rows = 30 },
            "mines" => new() { at = new Vector3(0, 1.035f, .215f), tilt = 34, w = .5f, h = .6f, bulge = .014f, cols = 33, rows = 40 },
            // slot sırasındaki tek makine, makinenin ortasından; kabini 5 derece eğik
            "slot" => new() { at = new Vector3(0, .66f, .08f) + Quaternion.Euler(5, 0, 0) * new Vector3(0, .33f, -.184f), tilt = 5, w = .49f, h = .45f, cols = 36, rows = 33 },
            _ => new() { at = new Vector3(0, 1.08f, .155f), tilt = 14, w = .54f, h = .38f, bulge = .016f, cols = 48, rows = 34 },
        };

        /// round boşsa bekleyen makinenin resmi. t: elin başından beri geçen saniye. look: slotun oyunu; ötekilerde bekleme resminin çeşidi (Shapes.ScreenLook), 0 ilk resim.
        public static void Draw(ScreenCanvas c, string type, MachineRound round, float t, int look = 0)
        {
            c.Clear();
            if (GamePacks.Of(type) is { } pack) { pack.Draw(c, round, t, look); return; }
            if (type == "slot") Slot(c, round as SlotRound, t, look); else if (type == "rocket") Rocket(c, round as RocketRound, t, look); else if (type == "mines") Mines(c, round as MinesRound, t, look); else Poker(c, round as PokerRound, t, look);
        }
        public static void Off(ScreenCanvas c) { c.Clear(); c.Box(0, 0, c.Cols, c.Rows, Pal.Black, 0); c.Box(c.Cols / 2f - 1, c.Rows / 2f - .5f, 2, 1, Pal.DarkGray); }

        /// El ekranda kaç saniye sürer? Sonunda sonuç biraz durur.
        public static float Length(MachineRound r) => End(r) + r.Hold;
        /// Sonucun belli olduğu an.
        public static float End(MachineRound r) => r.EndAt ?? r switch
        {
            RocketRound k => Climb(k.Won ? k.stop : k.crash),
            MinesRound m => .1f + m.opened * BoxTime(m.opened),
            SlotRound s => ReelStop(s, 2),
            PlinkoRound p => PlinkoBoard.End(p),
            _ => PokerDraw + .45f,
        };

        static readonly Dictionary<int, string> timesCache = new(), xTimesCache = new();
        static string Times(float x, bool prefix = false)
        {
            bool small = x < 9.995f;
            int key = small ? Mathf.RoundToInt(x * 100f) : 10000 + Mathf.RoundToInt(x * 10f);
            var cache = prefix ? xTimesCache : timesCache;
            if (cache.TryGetValue(key, out var s)) return s;
            s = small ? (key / 100f).ToString("0.00", CultureInfo.InvariantCulture) : ((key - 10000) / 10f).ToString("0.0", CultureInfo.InvariantCulture);
            if (prefix) s = "x" + s;
            return cache[key] = s;
        }

        // ---------- slot ----------
        /// Makaranın durduğu an, soldan sağa; hızı (sembol/sn); durunca geri yaylanması.
        static float ReelStop(int reel) => .45f + reel * .3f;
        const float ReelSpeed = 11.3f, Settle = .2f;
        /// İlk iki makara tuttu ve el kayıpsa (SlotRound.Close) üçüncü makaranın son Last saniyesi Drag kadar uzar (#927).
        /// Kazançta ve ilk ikisi farklıyken makara hep aynı anda durur.
        public const float Last = .4f, Drag = .5f;
        /// Ağırlaşırken makaranın en az kalan hızı: durmadan önce sürünmez.
        const float Crawl = .5f;
        static float ReelStop(SlotRound r, int reel) => ReelStop(reel) + (reel == 2 && r is { Close: true } ? Drag : 0);
        /// Makaranın duracağı sembole kaç sembol kaldı? Durduktan sonra 0.
        static float ReelLeft(SlotRound r, int reel, float t)
        {
            float left = ReelStop(r, reel) - t; if (left <= 0) return 0;
            if (reel != 2 || r is not { Close: true }) return left * ReelSpeed;
            const float slow = Last + Drag; if (left >= slow) return (left - Drag) * ReelSpeed;
            // hız kesintisiz düşer: başta öteki makaralarınki kadar
            float u = left / slow; return Last * ReelSpeed * (Crawl * u + (1 - Crawl) * Mathf.Pow(u, (slow / Last - Crawl) / (1 - Crawl)));
        }
        /// Ağırlaşan makarada kaç sembol geçti? Ses bunu dinler. Sonuncusu makaranın durduğu andır; ağırlaşma yoksa hep 0.
        public static int Passed(SlotRound r, float t) => r.Close ? Mathf.Max(0, Passes - Mathf.CeilToInt(ReelLeft(r, 2, t))) : 0;
        public static readonly int Passes = Mathf.CeilToInt(Last * ReelSpeed);
        const int Cell = 9; // sembol 7 piksel, arası 2
        static readonly Pal[] SlotFrames = { Pal.Blue, Pal.Purple, Pal.Orange, Pal.Red };
        /// Yedi, çubuk, elmas, çan, kiraz, erik. Sıra MachineGames.Reels ile aynı.
        internal static readonly string[][] Symbols =
        {
            new[] { "rrrrrrr", "rrrrrrr", "....rr.", "...rr..", "..rr...", "..rr...", "..rr..." },
            new[] { "kkkkkkk", "yyyyyyy", "kkkkkkk", ".......", "kkkkkkk", "yyyyyyy", "kkkkkkk" },
            new[] { "...b...", "..bwb..", ".bwbbb.", "bwbbbbb", ".bbbbb.", "..bbb..", "...b..." },
            new[] { "...y...", "..yyy..", ".ywyyy.", ".yyyyy.", ".yyyyy.", "yyyyyyy", "...o..." },
            new[] { "....g..", "...g.g.", "..g..g.", ".r...r.", "rwr.rwr", "rrr.rrr", ".r...r." },
            new[] { "...g...", "..gpp..", ".ppppp.", "ppwpppp", "ppppppp", ".ppppp.", "..ppp.." },
        };
        internal static Pal SlotInk(char c) => c switch { 'r' => Pal.Red, 'k' => Pal.Black, 'y' => Pal.Yellow, 'b' => Pal.Blue, 'w' => Pal.White, 'o' => Pal.Orange, 'g' => Pal.GreenDark, _ => Pal.Purple };

        /// Makara, sembolleri sırayla dizilmiş bir şerittir; ortadaki şerit ters sırada. Kazanan sembol yalnız ortadaki çizgide yan yana gelir.
        static void Slot(ScreenCanvas c, SlotRound r, float t, int look)
        {
            float end = r == null ? 0 : End(r); bool won = r is { Won: true } && t >= end, lit = won && (t - end > .7f || Blink(r, t - end));
            var frame = SlotFrames[look % SlotFrames.Length]; const int foot = 3, middle = foot + Cell;
            for (int i = 0; i < 3; i++)
            {
                int x = 2 + i * 11, step = i == 1 ? -1 : 1, stop = r?.stops[i] ?? (look + i * 2) % Symbols.Length;
                c.Box(x, foot, 10, Cell * 3, i == 1 ? Pal.LightGray : Pal.Cream, 0);
                if (lit) c.Box(x, middle, 10, Cell, Pal.Leaf, 1); // bütün semboller yeşilde seçilir
                float late = r == null ? 9 : t - ReelStop(r, i), way = late < 0 ? ReelLeft(r, i, t) : late < Settle ? -Mathf.Sin(late / Settle * Mathf.PI) * .2f : 0;
                for (int n = Mathf.CeilToInt(-way - 1.99f); n - 1.99f <= -way; n++)
                    c.Sprite(Symbols[(int)Mathf.Repeat(stop + n * step, Symbols.Length)], x + 1.5f, middle + 1 + (n + way) * Cell, 1, SlotInk, 2);
            }
            // çerçeve, taşan sembollerin üstünü örter
            c.Box(0, 0, c.Cols, foot, frame, 4); c.Box(0, c.Rows - foot, c.Cols, foot, frame, 4);
            c.Box(0, 0, 2, c.Rows, frame, 4); c.Box(c.Cols - 2, 0, 2, c.Rows, frame, 4);
            c.Box(12, foot, 1, Cell * 3, Pal.GoldDark, 3); c.Box(23, foot, 1, Cell * 3, Pal.GoldDark, 3);
            var line = won ? Pal.GlowGreen : Pal.GlowRed; c.Box(0, middle + 3, 2, 3, line, 5); c.Box(c.Cols - 2, middle + 3, 2, 3, line, 5);
        }

        // ---------- roket ----------
        /// Kat önce yavaş, sonra hızlanarak büyür. Climb: o kata varma süresi.
        const float ClimbRate = 1.55f, Takeoff = .15f;
        static float Climb(float times) => Takeoff + Mathf.Log(Mathf.Max(1, times)) / ClimbRate;
        static float TimesAt(float t) => Mathf.Exp(Mathf.Max(0, t - Takeoff) * ClimbRate);

        static readonly string[] Ship = { "...r...", "..rrr..", "..www..", "..wbw..", "..wbw..", "..www..", ".rwwwr.", "rrwwwrr", "r.ggg.r" };
        static readonly string[] FlameA = { "..yyy..", "..oyo..", "...o..." }, FlameB = { "..yyy..", "...o...", "......." };
        static Pal ShipInk(char c) => c switch { 'r' => Pal.GlowRed, 'w' => Pal.LightGray, 'b' => Pal.GlowBlue, 'g' => Pal.Gray, 'y' => Pal.GlowWarm, _ => Pal.Orange };

        static void Rocket(ScreenCanvas c, RocketRound r, float t, int look)
        {
            // bekleyen makine: her çeşitte roket başka yükseklikte, yıldızlar başka yerde
            float end = r == null ? 0 : End(r), up = r == null ? look * .19f : Mathf.Max(0, t - Takeoff);
            bool done = r != null && t >= end, boom = done && !r.Won;
            c.Box(0, 0, c.Cols, c.Rows, Pal.Navy, 0); c.Box(15, 0, c.Cols, c.Rows, Pal.Black, 3);
            // yıldızlar aşağı kayar, pist geride kalır
            float sky = (boom ? end - Takeoff : up) * 26;
            for (int i = 0; i < 11; i++) { float y = Mathf.Repeat(i * 11.7f - sky * (.6f + i % 3 * .3f), c.Rows); c.Box(1 + i * 5 % 13, Mathf.Floor(y), 1, i % 3 == 0 && up > .3f && !boom ? 2 : 1, i % 4 == 0 ? Pal.GlowBlue : Pal.LightGray); }
            c.Box(0, -sky, 15, 3, Pal.LeafDark, 2); c.Box(2, 2 - sky, 12, 2, Pal.Gray, 3);

            // roket: kazanınca ekranın üstünden çıkıp gider
            float high = Mathf.Clamp01(up / 1.1f) * 13; if (done && r.Won) high += (t - end) * 40;
            float x = 4.5f, y0 = 4 + Mathf.Floor(high);
            if (boom) Blast(c, x + 3.5f, y0 + 4.5f, t - end);
            else { c.Sprite(Ship, x, y0, 1, ShipInk, 4); if (up > 0) c.Sprite((int)(t * 15) % 2 == 0 ? FlameA : FlameB, x, y0 - 3, 1, ShipInk, 4); }

            // sağda kat
            const float tx = 16, tw = 18.5f;
            if (r == null) { c.Text("PLAY", tx, 15, tw, 1.3f, Pal.GlowWarm); return; }
            float times = done ? (r.Won ? r.stop : r.crash) : TimesAt(t);
            c.Text(Times(times), tx, done ? 18 : 15, tw, 1.9f, boom ? Pal.GlowRed : done ? Pal.GlowGreen : Pal.GlowWarm, 5);
            if (done && Blink(r, t - end)) c.Text(boom ? "BOOM" : "WIN", tx, 7, tw, 1.2f, boom ? Pal.Orange : Pal.GlowGreen, 5);
        }

        /// Büyüyen, sonra dağılan patlama.
        static void Blast(ScreenCanvas c, float x, float y, float t)
        {
            float size = Mathf.Lerp(3, 7.2f, Mathf.Clamp01(t / .22f)), hole = Mathf.Clamp01((t - .25f) / .45f) * 9;
            for (int i = -9; i <= 9; i++)
                for (int j = -9; j <= 9; j++)
                {
                    float a = Mathf.Atan2(j, i), d = Mathf.Sqrt(i * i + j * j), edge = size * (.78f + .3f * Mathf.Cos(a * 7 + 1)); int grain = (i * 7 + j * 13 + 400) % 5;
                    if (d > edge || d < hole - grain) continue;
                    c.Box(x + i - .5f, y + j - .5f, 1, 1, d < edge * .35f ? Pal.GlowWhite : d < edge * .62f ? Pal.GlowWarm : grain < 2 ? Pal.GlowRed : Pal.Orange, 4);
                }
        }
        internal static bool Blink(MachineRound r, float t) => GameMode.HouseEdge && (r.pays > NightNumbers.BigWin || WinSignature.Calm)
            || t < .06f || Mathf.Repeat(t, .24f) > .06f;

        // ---------- mayın ----------
        /// Kutular tek tek açılır; çok kutu açan biraz acele eder.
        static float BoxTime(int boxes) => Mathf.Min(.3f, 1.7f / boxes);

        static readonly string[] Gem = { "..g..", ".wgg.", "ggggg", ".ggg.", "..g.." }, Bomb = { "k.k.k", ".kkk.", "kkwkk", ".kkk.", "k.k.k" };
        static Pal MineInk(char c) => c switch { 'g' => Pal.GlowGreen, 'w' => Pal.LightGray, _ => Pal.Black };

        static void Mines(ScreenCanvas c, MinesRound r, float t, int look)
        {
            c.Box(0, 0, c.Cols, c.Rows, Pal.Black, 0);
            float end = r == null ? 0 : End(r); bool done = r != null && t >= end;
            int open = r == null ? 0 : Mathf.Clamp(Mathf.CeilToInt((t - .1f) / BoxTime(r.opened)), 0, r.opened);
            bool boom = done && !r.Won; if (r != null && !r.Won && !done) open = Mathf.Min(open, r.opened - 1);
            for (int i = 0; i < MachineGames.Boxes; i++)
            {
                float x = i % 5 * 6 + 2, y = i / 5 * 6 + 2.5f; int turn = r == null ? 99 : System.Array.IndexOf(r.order, i);
                bool mine = r != null && r.mines[i], hit = boom && turn == r.opened - 1;
                if (hit) { c.Box(x - .5f, y - .5f, 6, 6, Blink(r, t - end) ? Pal.GlowRed : Pal.GlowWarm, 1); c.Sprite(Bomb, x, y, 1, MineInk, 3); }
                else if (turn < open || r == null && look > 0 && (i * 7 + look * 11) % MachineGames.Boxes < 4) { c.Box(x, y, 5, 5, Pal.GreenDark); c.Sprite(Gem, x, y, 1, MineInk, 3); }
                else if (done && mine) c.Sprite(Bomb, x, y, 1, k => k == 'w' ? Pal.LightGray : Pal.Red, 3);
                else { c.Box(x, y, 5, 5, Pal.Blue); c.Box(x, y, 5, 1, Pal.CarBlue, 2); c.Box(x + 4, y, 1, 5, Pal.CarBlue, 2); }
            }
            string text = r == null ? "PLAY" : boom ? "BOOM" : Times(r.PaysAt(open), true);
            if (!done || Blink(r, t - end)) c.Text(text, 2, 35.5f, 29, 1.15f, r == null ? Pal.GlowWarm : boom ? Pal.GlowRed : done ? Pal.GlowGreen : Pal.GlowWarm);
        }

        // ---------- video poker ----------
        /// Kartların çevrildiği an: ilk beşi sırayla, değişenler PokerDraw'dan sonra.
        const float PokerDraw = 1.05f, CardGap = .09f;
        const string Ranks = "23456789\u2469JQKA";
        static readonly string[][] SuitArt =
        {
            new[] { ".###.", ".###.", "#####", "#####", "..#.." }, // sinek
            new[] { "..#..", ".###.", "#####", ".###.", "..#.." }, // karo
            new[] { ".#.#.", "#####", "#####", ".###.", "..#.." }, // kupa
            new[] { "..#..", ".###.", "#####", "#.#.#", "..#.." }, // maça
        };
        static readonly string[] HandText = { "TRY AGAIN", "JACKS OR BETTER", "TWO PAIR", "THREE OF A KIND", "STRAIGHT", "FLUSH", "FULL HOUSE", "FOUR OF A KIND", "STRAIGHT FLUSH", "ROYAL FLUSH" };

        /// Bekleyen makinenin gösterdiği eller: sayı, sonra tür (c sinek, d karo, h kupa, s maça).
        static readonly int[][] Shown = System.Array.ConvertAll(new[] { "As Ks Qs Js Ts", "7c 7d 7h Ks Kh", "9h Tc Jd Qs Kh", "Ac Ad 8s 8h 3c", "2d 5d 8d Jd Kd", "Qs Qh Qd Qc 4h" },
            hand => System.Array.ConvertAll(hand.Split(' '), x => Ranks.IndexOf(x[0] == 'T' ? PixelFont.Ten : x[0]) << 2 | "cdhs".IndexOf(x[1])));

        static void Poker(ScreenCanvas c, PokerRound r, float t, int look)
        {
            c.Box(0, 0, c.Cols, c.Rows, Pal.CarBlue, 0);
            float end = r == null ? 0 : End(r); bool done = r != null && t >= end;
            var shown = r == null && look > 0 ? Shown[look % Shown.Length] : null;
            // üstte ödeme tablosu
            c.Box(0, 26, c.Cols, 8, Pal.Navy, 1);
            for (int i = 0; i < 6; i++) { float y = 27 + i % 3 * 2, x = i < 3 ? 3 : 25; c.Box(x, y, 11 - i % 3 * 2, 1, Pal.Yellow, 2); c.Box(x + 15, y, 5, 1, Pal.Yellow, 2); }
            for (int i = 0; i < 5; i++)
            {
                float x = 2 + i * 9; bool held = r != null && (r.held >> i & 1) == 1;
                bool second = !held && t >= PokerDraw; float from = second ? PokerDraw + .08f + Turn(r, i) * CardGap : .08f + i * CardGap;
                bool face = shown != null || r != null && t >= from;
                if (held && t > .7f) c.Box(x, 23, 8, 1.5f, Pal.GlowWarm, 2);
                if (!face) { c.Box(x, 9, 8, 13, Pal.LightGray, 2); c.Box(x + 1, 10, 6, 11, Pal.Red, 3); c.Box(x + 2.5f, 12.5f, 3, 6, Pal.Yellow, 4); continue; }
                int card = shown != null ? shown[i] : second ? r.final[i] : r.dealt[i], suit = card & 3; var ink = suit is 1 or 2 ? Pal.Red : Pal.Black;
                c.Box(x, 9, 8, 13, Pal.LightGray, 2);
                var rank = PixelFont.Of(Ranks[card >> 2]); c.Sprite(rank, x + 1, 16, 1, _ => ink, 3); c.Sprite(SuitArt[suit], x + 2, 10, 1, _ => ink, 3);
            }
            if (r == null) c.Text("PLAY", 2, 4.8f, 44, 1, Pal.GlowWarm); else if (done && (!r.Won || Blink(r, t - end))) c.Text(HandText[(int)r.hand], 2, 4.8f, 44, 1, r.Won ? Pal.GlowGreen : Pal.Gray);
        }
        /// Bu kart değişenlerin kaçıncısı?
        static int Turn(PokerRound r, int i) { int n = 0; if (r != null) for (int j = 0; j < i; j++) if ((r.held >> j & 1) == 0) n++; return n; }
    }

    /// Makinenin canlı ekranı. Oynayan yokken modelin paylaşılan resmi durur ve hiçbir şey hesaplanmaz.
    /// Oynanırken resim saniyede en fazla 15 kere, tek küçük mesh olarak yenilenir.
    public class MachineScreen : MonoBehaviour
    {
        public string type;
        /// Slotun oyunu: çerçevenin rengi.
        public int look;
        /// Slot sırasındaki makinelerin ekran parçaları. Adı canlı parçalarınki gibi başlar: eski modlarda ve küçük resimde görünmez.
        public static string Reels(int i) => $"{TableBets.Live}{i}reels";
        const float Fps = 15, Rest = 1.6f; // sonuç bu kadar saniye daha durur, sonra bekleme resmi gelir
        ScreenCanvas canvas; Mesh own, still; MachineRound round, next; float t; int frame; bool on = true;
        /// Plinkonun camı yok: aynı eli resim yerine tahtadaki top gösterir.
        bool Board => type == PlinkoBoard.Key; PlinkoDrop drop; PlinkoDrop Drop => drop ??= new PlinkoDrop(transform);
        /// Ekrandaki el kaç saniyedir sürüyor? Arkasında bekleyen el var mı?
        public float Age => t; public bool Waiting => next != null;

        GamePack Pack => GamePacks.Of(type);
        PlacedItem item; PlacedItem Item => item ? item : item = GetComponentInParent<PlacedItem>();

        /// Şu an ekranda dönen el. Bekliyorsa null.
        public MachineRound Round => round;
        /// Son elin sonucu ekranda belli oldu mu? Sırada büyük kazanç varsa o da beklenir.
        public bool Told => round == null || t >= ScreenArt.End(round) && (next == null || next.pays <= NightNumbers.BigWin);

        /// Kapalıyken ekran kararır.
        public bool On
        {
            get => on;
            set { if (on == value) return; StopSignature(); StopRun(); on = value; round = next = null; Pack?.Pose(transform.parent, Item, null, 0, 0); if (on) Still(); else if (Board) Drop.Dark(); else { Ready(); ScreenArt.Off(canvas); canvas.Into(own); } }
        }

        /// Eli gösterir. Önceki el bitmediyse sıraya girer: el elden hızlı oynanırsa ekran arada el atlar, büyük kazancı atlamaz.
        public void Play(MachineRound r)
        {
            if (!on || r == null) return;
            if (round != null && t < ScreenArt.Length(round)) { if (next == null || next.pays <= NightNumbers.BigWin || r.pays > next.pays) next = r; return; }
            Begin(r);
        }
        void Begin(MachineRound r) { StopSignature(); round = r; next = null; t = 0; frame = -1; Show(r, 0); }

        MeshRenderer panel;
        MaterialPropertyBlock tint, original;
        Color baseColor;
        float pulse = -1;
        bool steady;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        public static float Brightness(string type, float seconds, bool calm)
        {
            if (seconds < 0 || seconds >= 1) return 0;
            if (calm) return .16f;
            float gap = type switch { "slot" => .5f, "videopoker" => .58f, "mines" => .66f, "rocket" => 1, _ => .72f };
            float width = type == "rocket" ? 1 : 1 - gap;
            float u = Mathf.Clamp01((seconds < gap ? seconds : seconds - gap) / width);
            return .36f * 4 * u * (1 - u);
        }

        internal bool Signature(bool calm)
        {
            if (!on || round == null || !Told || pulse >= 0) return false;
            var part = Board ? transform.parent.Find(PlinkoDrop.Bulbs) : transform;
            if (!part || !part.TryGetComponent(out panel) || !panel.sharedMaterial) return false;
            tint ??= new MaterialPropertyBlock();
            original ??= new MaterialPropertyBlock();
            panel.GetPropertyBlock(original);
            panel.GetPropertyBlock(tint);
            baseColor = original.HasColor(BaseColor) ? original.GetColor(BaseColor) : panel.sharedMaterial.GetColor(BaseColor);
            pulse = 0;
            steady = calm;
            return true;
        }

        internal void StopSignature()
        {
            if (pulse >= 0 && panel) panel.SetPropertyBlock(original.isEmpty ? null : original);
            pulse = -1;
        }

        // ---------- slotta koşan ampuller (#1001) ----------
        /// Tabelanın çevresinde ışık kaç saniye koşar? Küçük kazançta yalnız bu makinede, büyükte bütün sırada.
        public const float SmallRun = 1.4f, BigRun = 2.6f;
        /// Işık saniyede bu kadar ampul ilerler; sıradaki her makine bir öncekinden bu kadar saniye sonra başlar.
        public const float RunSpeed = 7, RunGap = .12f;
        GameObject bulbs; MeshFilter bulbShape; float runAt, runFor; int place = -1, lit;
        /// Ampuller şu an yanıyor mu? Kaçıncı adım, sabit yanıyorsa -1.
        public bool Running => bulbs && bulbs.activeSelf; public int RunStep => lit;

        void Cheer(MachineRound won)
        {
            if (type != "slot" || !Item || WinSignature.Skip) return;
            var row = Item.Screens; int me = row.IndexOf(this);
            if (won.pays <= NightNumbers.BigWin || WinSignature.Calm || me < 0) { Run(me, 0, won.pays > NightNumbers.BigWin ? BigRun : SmallRun); return; }
            for (int i = 0; i < row.Count; i++) row[i].Run(i, Mathf.Abs(i - me) * RunGap, BigRun);
        }
        void Run(int i, float wait, float seconds)
        {
            if (!on || i < 0) return;
            (place, runAt, runFor, lit) = (i, -wait, seconds, -2);
            if (!bulbs)
            {
                var shape = Shapes.SlotBulbs(false, 0);
                bulbs = Mats.Spawn(TableBets.Live + "slotbulbs", shape.mesh, shape.subs, transform, Vector3.zero, false);
                bulbShape = bulbs.GetComponent<MeshFilter>(); bulbs.SetActive(false);
            }
        }
        void StopRun() { runFor = 0; if (bulbs) bulbs.SetActive(false); }
        void RunOn(float dt)
        {
            if (runFor <= 0) return;
            runAt += dt;
            if (runAt >= runFor || WinSignature.Skip) { StopRun(); return; }
            if (runAt < 0) return;
            // Fewer effects, Fewer flashes ya da hızlı oyun: ampuller koşmaz, sabit yanar
            int now = WinSignature.Steady ? -1 : (int)(runAt * RunSpeed) % 3;
            if (now == lit && bulbs.activeSelf) return;
            lit = now; bulbShape.sharedMesh = Shapes.SlotBulbs(Shapes.ShortSign(Item.data, place), now).mesh; bulbs.SetActive(true);
        }

        void OnDisable() { StopSignature(); StopRun(); }
        void Update() { if (round != null || pulse >= 0 || runFor > 0) Step(Sim.Dt); }

        /// Zamanı ilerletir. Oyunda Update, galeride ve testte elle çağrılır.
        public void Step(float dt)
        {
            if (pulse >= 0)
            {
                pulse += dt;
                if (pulse >= 1 || !panel || WinSignature.Skip) StopSignature();
                else if (dt > 0)
                {
                    steady |= WinSignature.Steady;
                    var color = baseColor * (1 + Brightness(type, pulse, steady));
                    color.a = baseColor.a;
                    tint.SetColor(BaseColor, color);
                    panel.SetPropertyBlock(tint);
                }
            }
            RunOn(dt);
            if (round == null) return;
            float was = t, end = ScreenArt.End(round);
            t += dt; float length = ScreenArt.Length(round);
            if (round.Won && was < end && t >= end) Cheer(round);
            if (t >= length && next != null) { Begin(next); return; }
            Pack?.Pose(transform.parent, Item, round, t, dt);
            if (t >= length + Rest) { bool reels = round is SlotRound; round = null; Pack?.Pose(transform.parent, Item, null, 0, 0); if (!reels) Still(); return; } // makaralar durduğu yerde kalır
            if (Board) { Show(round, t); return; } // top akıcı düşer, kare atlamaz
            int now = (int)(Mathf.Min(t, length) * Fps); if (now == frame) return;
            frame = now; Show(round, now / Fps);
        }

        void Show(MachineRound r, float at)
        {
            if (Board)
            {
                Drop.Show((PlinkoRound)r, at, pulse >= 0 || r.pays > NightNumbers.BigWin || WinSignature.Calm);
                return;
            }
            Ready(); ScreenArt.Draw(canvas, type, r, at, look); canvas.Into(own);
        }
        void Ready()
        {
            var f = GetComponent<MeshFilter>();
            if (!own) { still = f.sharedMesh; own = new Mesh { name = type + "_live" }; own.MarkDynamic(); canvas = new ScreenCanvas(ScreenArt.Frame(type)); }
            f.sharedMesh = own;
        }
        void Still() { if (Board) Drop.Rest(); else if (own) GetComponent<MeshFilter>().sharedMesh = still; }
        void OnDestroy() { drop?.Clear(); if (own) { if (Application.isPlaying) Destroy(own); else DestroyImmediate(own); } }
    }
}
