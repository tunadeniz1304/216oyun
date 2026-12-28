using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    public static class WinSignature
    {
        public static string Sound(string type) => type switch
        {
            "barbut" => "dice",
            "poker" => "chips",
            "blackjack" or "hilo" => "card",
            "fortune" => "wheel",
            "slot" or "videopoker" or "mines" or "rocket" or PlinkoBoard.Key => "beep",
            _ => GamePacks.Of(type)?.WinSound
        };

        internal static bool Calm => Effects.Fewer || Settings.FewerFlashes;
        /// Hızlı oyunda parlamalar sıklaşırdı: makine o zaman sabit aydınlanır.
        internal static bool Steady => Calm || Sim.Speed > 1;
        internal static bool Skip => Game.I is { Skipping: true };

        internal static void Play(PlacedItem item, int seat)
        {
            if (Skip || Sim.Dt <= 0 || seat < 0 || Sound(item.data.type) is not { } sound) return;
            if (item.Bets != null)
            {
                if (Calm || !item.Bets.Signature(seat) && GamePacks.Of(item.data.type) == null) return;
            }
            else
            {
                var screen = item.Screen ? item.Screen : seat < item.Screens.Count ? item.Screens[seat] : null;
                if (!screen || !screen.Signature(Steady)) return;
            }
            Sfx.At(sound, item.seats[seat].Pos, .24f);
        }
    }

    public enum WinTier { Nice, Big, Record }

    /// Büyük kazancı salon da görür (#509): kazanan uzun sevinir, yakındaki birkaç misafir ve krupiye o masaya bakar, masanın üstünde para parlar.
    /// Zar dururken, top dönerken kimse sevinmez: tepki sonuç masada görününce başlar. Hesaba karışmaz, yalnız görüntüdür. Bütün sayılar öneri.
    public class HallCheer
    {
        /// Büyük kazancın kademesi (#921). Hangi kazancın büyük olduğu HouseEdge.Big'dedir; bu yalnız görüntüyü ayırır.
        /// Big: bahsin en az on katı. Record: oyunun o güne kadarki en büyük ödemesi; ilk küçük geceler rekor sayılmasın diye RecordFrom'dan başlar.
        public const int BigPays = 10, RecordFrom = 500;
        public static WinTier TierOf(int bet, int paid, int record) => paid > Mathf.Max(record, RecordFrom) ? WinTier.Record : paid >= bet * BigPays ? WinTier.Big : WinTier.Nice;
        /// Sonuç göründükten sonra salonun tuttuğu nefes, saniye: masanın çevresi durur, uğultu iner, zil bekler.
        public const float Breath = .4f, BreathHum = .5f;
        /// Rekorda daha uzaktan, daha çok kişi bakar.
        public const float RecordNear = 6; public const int RecordMost = 5;
        /// Alkış ve "oo" zilden sonra gelir, kısıktır. Uğultu kabarıp bu sürede söner.
        const float Applause = .7f, SwellSeconds = 1.8f;

        /// Kazananın sevinci, saniye.
        public const float JoyMin = 2.2f, JoyMax = 2.8f;
        /// Kazananı görecek kadar yakın olanlar (metre) ve en çok kaç misafir baksın.
        public const float Near = 4.5f; public const int Most = 3;
        /// Aynı masadan en çok bu kadar kişi: yan masadan da biri baksın.
        public const int SameTable = 2;
        /// Dolu kumarhanede büyük kazanç sık gelir. Aynı köşe bu kadar saniye yeniden dönüp bakmaz, salonda da iki tepkinin arası en az bu kadar olur.
        public const float RestHere = 7, RestHall = 1.5f;

        /// Sonuç görünmezse tepki en geç bu kadar bekler. Rulette geç gelen sonuç sıradaki atışı bekler (#557), ondan uzundur.
        public const float Latest = 8;

        /// Küçük kazanç ve kaybın kısa hareketi, saniye.
        public const float SmallSeconds = 1.3f;

        class Win { public Agent who; public PlacedItem item; public int seat, hand; public float at; public bool small, won = true, strong; public WinTier tier; public float breath; }
        readonly List<Win> waiting = new();
        /// Kazananın sevinci başladı: başındaki simge ve ses.
        public System.Action<Agent> Started;
        internal System.Action<PlacedItem, float> NoticedTable;

        readonly List<(Vector2 at, float until)> seen = new();
        readonly List<Agent> close = new();
        float next;

        /// Bu geceki büyük kazançlar ve salonun dönüp baktıkları.
        public int Wins { get; private set; }
        public int Noticed { get; private set; }
        /// Salonun son baktığı kazanan ve ona bakanlar (krupiye dahil).
        public Agent Winner { get; private set; }
        public List<Agent> Watching { get; private set; } = new();

        /// Son tepkinin kademesi.
        public WinTier Tier { get; private set; }
        /// Salon şu an nefesini tutuyor mu?
        public bool Breathing => clock < calm;
        float clock, calm, swellAt = -SwellSeconds;
        Vector3 swellFrom;
        readonly List<(float at, string sound, Vector3 from, float loud)> voices = new();
        /// Uğultunun çarpanı: nefeste iner, tepkide biraz kabarıp söner. Kamera kazanan masadan uzaktaysa kabarmaz.
        public float Hum
        {
            get
            {
                if (Breathing) return BreathHum;
                float t = (clock - swellAt) / SwellSeconds;
                return t is < 0 or >= 1 ? 1 : 1 + (.12f + .1f * (int)Tier) * Mathf.Sin(t * Mathf.PI) * Sfx.Near(swellFrom);
            }
        }

        PlacedItem lastSignature;
        public void Clear()
        {
            if (lastSignature) lastSignature.StopSignature();
            lastSignature = null;
            voices.Clear(); clock = calm = 0; swellAt = -SwellSeconds;
            seen.Clear(); waiting.Clear(); next = 0; Wins = Noticed = 0; Winner = null; Watching = new(); WinSpark.HideAll();
        }

        /// a, item'da büyük kazandı. now: gecenin saniyesi.
        public void Won(Agent a, PlacedItem item, float now, WinTier tier = WinTier.Nice)
        {
            Wins++;
            int seat = Playing(a, item) ? item.seats.IndexOf(a.seat) : -1, hand = Due(item, seat);
            waiting.RemoveAll(w => w.who == a && w.small && w.hand == hand);
            if (waiting.Find(w => w.who == a && w.hand == hand) is { } same) { if (tier > same.tier) same.tier = tier; return; } // aynı atışta görünecek
            waiting.Add(new Win { who = a, item = item, seat = seat, hand = hand, at = now, tier = tier });
            Tick(now);
        }

        /// Sıradan el: yalnız oynayanın kısa tepkisi, salon dönmez. strong: arada bir gelen kollar havada sevinç ya da parası bitenin üzüntüsü.
        public void Small(Agent a, PlacedItem item, bool won, bool strong, float now)
        {
            if (!Playing(a, item) || won && GamePacks.Of(item.data?.type)?.SharedRoll == true) return;
            int seat = item.seats.IndexOf(a.seat), hand = Due(item, seat);
            if (waiting.Exists(w => w.who == a && !w.small && w.hand == hand)) return;
            // yalnız aynı elde görünecek olanın yerine geçer: masada sırasını bekleyen önceki elin tepkisi silinmez (#694)
            waiting.RemoveAll(w => w.who == a && w.hand == hand);
            waiting.Add(new Win { who = a, item = item, seat = seat, hand = hand, at = now, small = true, won = won, strong = strong });
        }
        /// Sonuç masanın hangi elinde görünecek? Makinede hep 0.
        static int Due(PlacedItem item, int seat) => item && item.Bets != null && seat >= 0 && seat < item.Bets.Count ? item.Bets.Due(seat) : 0;
        /// Masada birkaç sonuç tek elde toplanır: tepki, görünen elin sonucudur.
        static bool Saw(Win w) => w.item.Bets != null && w.seat < w.item.Bets.Count ? w.item.Bets.Won(w.seat) : w.won;

        /// Sonucu görünen kazançların tepkisini başlatır.
        public void Tick(float now)
        {
            clock = now;
            Speak(now);
            for (int i = 0; i < waiting.Count; i++)
            {
                var w = waiting[i];
                if (w.breath > now) continue;
                if (w.breath == 0)
                {
                    if (w.who && Playing(w.who, w.item) && !Shown(w, now - w.at) && now - w.at < Latest) continue;
                    if (Hold(w, now)) continue;
                }
                waiting.RemoveAt(i--);
                if (!w.who || w.who.wantsOut) continue;
                if (w.small)
                {
                    if (!Playing(w.who, w.item) || !Shown(w, now - w.at)) continue; // sonucu görünmediyse tepki de yok
                    // güçlü tepkide kısa hareket onun altında kalır, görünmez; sesi oradan gelir (PeopleSounds)
                    bool won = Saw(w);
                    w.who.body.Play(won ? Gesture.Win : Gesture.Lose, SmallSeconds);
                    if (!w.strong || won != w.won) continue;
                    w.who.React(won);
                    if (won && !Effects.Fewer) Effects.Show(Spark.Star, w.who.transform.position + Vector3.up * 1.5f);
                    continue;
                }
                w.who.body.Play(Gesture.None, 0); // büyük kazanç, önceki elin küçük hareketini bitirir
                Started?.Invoke(w.who);
                if (React(w.who, w.item, now, w.tier) && w.seat >= 0 && w.seat < w.item.seats.Count
                    && w.who.seat == w.item.seats[w.seat] && Shown(w, now - w.at))
                {
                    lastSignature = w.item;
                    WinSignature.Play(w.item, w.seat);
                }
            }
        }

        /// Salon bakacaksa önce nefesini tutar: kazanan, masadakiler ve bakacak olanlar durur. Işık yanarken ya da biri nefesteyken yenisi başlamaz.
        bool Hold(Win w, float now)
        {
            if (w.small || Breathing || WinGlow.On || !w.who || w.who.wantsOut || !Playing(w.who, w.item) || !Shown(w, now - w.at) || Rests(w.who, now)) return false;
            w.breath = calm = now + Breath;
            w.who.body.still = Breath;
            foreach (var s in w.item.seats) if (s.user && s.user.Using) s.user.body.still = Breath;
            foreach (var o in Watchers(w.who, w.item, w.tier)) o.body.still = Breath;
            return true;
        }

        /// Sırası gelen alkış ve "oo". Başka ses çalıyorsa kısa bir süre yer arar, bulamazsa vazgeçer: zili bastırmaz.
        void Speak(float now)
        {
            for (int i = voices.Count - 1; i >= 0; i--)
            {
                var v = voices[i];
                if (now < v.at) continue;
                if (Sfx.Soft(v.sound, v.from, v.loud) || now > v.at + .6f) voices.RemoveAt(i);
            }
        }

        /// Kazananın önündeki ışık ve altınlar. Fewer effects ya da Fewer flashes açıkken bir kademe aşağısı.
        internal static void Light(Seat s, WinTier tier)
        {
            if (WinSignature.Calm && tier > WinTier.Nice) tier--;
            WinSpark.Show(Top(s), tier);
            WinGlow.Show(s, tier);
        }

        internal static void CelebrateTable(PlacedItem item)
        {
            foreach (var seat in item.seats)
                if (seat.spec.kind == SeatKind.Table && seat.user && seat.user.Using && !seat.user.wantsOut)
                    seat.user.Celebrate(SmallSeconds);
        }

        static bool Playing(Agent a, PlacedItem item) => item && a.Using && a.seat.item == item;
        /// Top düştü, kart açıldı, zar durdu ya da makinenin ekranı sonucu gösterdi mi?
        static bool Shown(Win w, float passed) => w.item.Told(w.seat, passed, w.hand);

        /// Kazanan sevinir. Çevresi de tepki verdiyse true. Daha masaya varmamış olan yalnız simgesini alır.
        public bool React(Agent a, PlacedItem item, float now, WinTier tier = WinTier.Big)
        {
            if (!Playing(a, item)) return false;
            a.Celebrate(Random.Range(JoyMin, JoyMax));
            if (Rests(a, now)) return false;
            next = now + RestHall;
            seen.Add((a.Pos2, now + RestHere));

            Light(a.seat, tier);
            (Winner, Watching, Tier) = (a, Watchers(a, item, tier), tier);
            (clock, swellAt, swellFrom) = (now, now, a.transform.position);
            // yan masadan biri varsa ses oradan gelir
            if ((Watching.Find(o => o.role == Role.Guest && o.seat?.item != item) ?? Watching.Find(o => o.role == Role.Guest)) is { } near)
            {
                var from = near.transform.position;
                if (tier != WinTier.Big) voices.Add((now + Applause, "ooh", from, tier == WinTier.Record ? .26f : .16f));
                if (tier != WinTier.Nice) voices.Add((now + (tier == WinTier.Record ? Applause + .7f : Applause), "clap", from, tier == WinTier.Record ? .28f : .2f));
            }
            Noticed++;
            for (int i = 0; i < Watching.Count; i++)
            {
                float delay = .15f + i * .14f;
                Watching[i].Glance(a.transform.position, delay, Random.Range(2, 2.6f));
                Watching[i].body.JoinCheer(delay);
            }
            NoticedTable?.Invoke(item, now);
            return true;
        }

        /// Bu köşe ya da salon az önce baktı mı?
        bool Rests(Agent a, float now)
        {
            seen.RemoveAll(s => s.until <= now);
            return now < next || seen.Exists(s => (s.at - a.Pos2).sqrMagnitude < Near * Near);
        }

        /// Masanın üstünde, kazananın önü. Makinede oturduğu makinenin tepesi.
        public static Vector3 Top(Seat s)
        {
            var ahead = Quaternion.Euler(0, s.Yaw, 0) * Vector3.forward;
            var p = s.Pos + ahead * (s.spec.kind == SeatKind.Slot ? Vector3.Dot(s.item.transform.position - s.Pos, ahead) : .5f);
            return new Vector3(p.x, s.item.built.height * s.item.data.scale, p.z);
        }

        /// Önce krupiye, sonra yakından uzağa misafirler.
        List<Agent> Watchers(Agent winner, PlacedItem item, WinTier tier)
        {
            float reach = tier == WinTier.Record ? RecordNear : Near; int most = tier == WinTier.Record ? RecordMost : Most;
            var list = new List<Agent>();
            foreach (var s in item.seats) if (s.spec.kind == SeatKind.Dealer && s.user && s.user.Using) list.Add(s.user);

            close.Clear();
            var l = World.I.data; var at = winner.Pos2; var room = HallPlan.At(l, at);
            foreach (var o in Crowd.I.all) if (o != winner && Free(o) && (o.Pos2 - at).sqrMagnitude < reach * reach && HallPlan.At(l, o.Pos2) == room) close.Add(o); // duvarın ardı görmez
            close.Sort((x, y) => (x.Pos2 - at).sqrMagnitude.CompareTo((y.Pos2 - at).sqrMagnitude));

            int guests = 0, same = 0;
            void Take(bool any)
            {
                foreach (var o in close)
                {
                    if (guests == most) return;
                    if (list.Contains(o)) continue;
                    bool mate = o.seat?.item == item;
                    if (mate && !any && same == SameTable) continue;
                    list.Add(o); guests++; if (mate) same++;
                }
            }
            Take(false); Take(true); // yan masada kimse yoksa yeri masadakiler doldurur
            return list;
        }

        /// Dönüp bakabilecek misafir: gitmiyor, kabinde ya da kavgada değil, kendi derdine düşmemiş.
        static bool Free(Agent a) => a && a.role == Role.Guest && !a.wantsOut && !a.Glancing && a.StateName is ("Use" or "Think" or "Walk")
            && a.seat?.spec.kind != SeatKind.Stall && a.body.act is not (Act.Cheer or Act.Sad or Act.Fight);
    }
}
