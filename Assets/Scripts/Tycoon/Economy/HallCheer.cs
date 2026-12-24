using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Büyük kazancı salon da görür (#509): kazanan uzun sevinir, yakındaki birkaç misafir ve krupiye o masaya bakar, masanın üstünde para parlar.
    /// Zar dururken, top dönerken kimse sevinmez: tepki sonuç masada görününce başlar. Hesaba karışmaz, yalnız görüntüdür. Bütün sayılar öneri.
    public class HallCheer
    {
        /// Kazananın sevinci, saniye.
        public const float JoyMin = 2.2f, JoyMax = 2.8f;
        /// Kazananı görecek kadar yakın olanlar (metre) ve en çok kaç misafir baksın.
        public const float Near = 4.5f; public const int Most = 3;
        /// Aynı masadan en çok bu kadar kişi: yan masadan da biri baksın.
        public const int SameTable = 2;
        /// Dolu kumarhanede büyük kazanç sık gelir. Aynı köşe bu kadar saniye yeniden dönüp bakmaz, salonda da iki tepkinin arası en az bu kadar olur.
        public const float RestHere = 7, RestHall = 1.5f;

        /// Makinenin ekranı sonucu bu kadar saniyede gösterir (ScreenArt.End, slotta üç makara). Sonuç görünmezse tepki en geç bu kadar bekler.
        public const float Machine = 1.1f, Latest = 5.5f;

        /// Küçük kazanç ve kaybın kısa hareketi, saniye.
        public const float SmallSeconds = 1.3f;

        class Win { public Agent who; public PlacedItem item; public int seat; public float at; public bool small, won = true, strong; }
        readonly List<Win> waiting = new();
        /// Kazananın sevinci başladı: başındaki simge ve ses.
        public System.Action<Agent> Started;

        readonly List<(Vector2 at, float until)> seen = new();
        readonly List<Agent> close = new();
        float next;

        /// Bu geceki büyük kazançlar ve salonun dönüp baktıkları.
        public int Wins { get; private set; }
        public int Noticed { get; private set; }
        /// Salonun son baktığı kazanan ve ona bakanlar (krupiye dahil).
        public Agent Winner { get; private set; }
        public List<Agent> Watching { get; private set; } = new();

        public void Clear() { seen.Clear(); waiting.Clear(); next = 0; Wins = Noticed = 0; Winner = null; Watching = new(); WinSpark.HideAll(); }

        /// a, item'da büyük kazandı. now: gecenin saniyesi.
        public void Won(Agent a, PlacedItem item, float now)
        {
            Wins++;
            waiting.RemoveAll(w => w.who == a && w.small);
            if (waiting.Exists(w => w.who == a)) return; // aynı atışta görünecek
            waiting.Add(new Win { who = a, item = item, seat = Playing(a, item) ? item.seats.IndexOf(a.seat) : -1, at = now });
            Tick(now);
        }

        /// Sıradan el: yalnız oynayanın kısa tepkisi, salon dönmez. strong: arada bir gelen kollar havada sevinç ya da parası bitenin üzüntüsü.
        public void Small(Agent a, PlacedItem item, bool won, bool strong, float now)
        {
            if (!Playing(a, item) || waiting.Exists(w => w.who == a && !w.small)) return;
            waiting.RemoveAll(w => w.who == a);
            waiting.Add(new Win { who = a, item = item, seat = item.seats.IndexOf(a.seat), at = now, small = true, won = won, strong = strong });
        }

        /// Sonucu görünen kazançların tepkisini başlatır.
        public void Tick(float now)
        {
            for (int i = 0; i < waiting.Count; i++)
            {
                var w = waiting[i];
                if (w.who && Playing(w.who, w.item) && !Shown(w, now - w.at) && now - w.at < Latest) continue;
                waiting.RemoveAt(i--);
                if (!w.who || w.who.wantsOut) continue;
                if (w.small)
                {
                    if (!Playing(w.who, w.item) || !Shown(w, now - w.at)) continue; // sonucu görünmediyse tepki de yok
                    if (w.strong) w.who.React(w.won); else w.who.body.Play(w.won ? Gesture.Win : Gesture.Lose, SmallSeconds);
                    continue;
                }
                Started?.Invoke(w.who);
                React(w.who, w.item, now);
            }
        }

        static bool Playing(Agent a, PlacedItem item) => item && a.Using && a.seat.item == item;
        static bool Shown(Win w, float passed)
        {
            if (w.item.Ball != null) return !w.item.Ball.Spinning;
            if (w.item.Bets?.Toss is { } toss) return toss.Landed && w.item.Bets.InHand(w.seat) && w.item.Bets.Won(w.seat) == w.won;
            return passed >= (w.item.Screens.Count > 0 ? Machine : 0);
        }

        /// Kazanan sevinir. Çevresi de tepki verdiyse true. Daha masaya varmamış olan yalnız simgesini alır.
        public bool React(Agent a, PlacedItem item, float now)
        {
            if (!Playing(a, item)) return false;
            a.Celebrate(Random.Range(JoyMin, JoyMax));
            seen.RemoveAll(s => s.until <= now);
            if (now < next || seen.Exists(s => (s.at - a.Pos2).sqrMagnitude < Near * Near)) return false;
            next = now + RestHall;
            seen.Add((a.Pos2, now + RestHere));

            WinSpark.Show(Top(a.seat), a.seat.spec.kind == SeatKind.Slot ? .7f : 1);
            (Winner, Watching) = (a, Watchers(a, item));
            Noticed++;
            for (int i = 0; i < Watching.Count; i++) Watching[i].Glance(a.transform.position, .15f + i * .14f, Random.Range(2, 2.6f)); // sırayla fark ederler
            return true;
        }

        /// Masanın üstünde, kazananın önü. Makinede oturduğu makinenin tepesi.
        public static Vector3 Top(Seat s)
        {
            var ahead = Quaternion.Euler(0, s.Yaw, 0) * Vector3.forward;
            var p = s.Pos + ahead * (s.spec.kind == SeatKind.Slot ? Vector3.Dot(s.item.transform.position - s.Pos, ahead) : .5f);
            return new Vector3(p.x, s.item.built.height * s.item.data.scale, p.z);
        }

        /// Önce krupiye, sonra yakından uzağa misafirler.
        List<Agent> Watchers(Agent winner, PlacedItem item)
        {
            var list = new List<Agent>();
            foreach (var s in item.seats) if (s.spec.kind == SeatKind.Dealer && s.user && s.user.Using) list.Add(s.user);

            close.Clear();
            var l = World.I.data; var at = winner.Pos2; var room = HallPlan.At(l, at);
            foreach (var o in Crowd.I.all) if (o != winner && Free(o) && (o.Pos2 - at).sqrMagnitude < Near * Near && HallPlan.At(l, o.Pos2) == room) close.Add(o); // duvarın ardı görmez
            close.Sort((x, y) => (x.Pos2 - at).sqrMagnitude.CompareTo((y.Pos2 - at).sqrMagnitude));

            int guests = 0, same = 0;
            void Take(bool any)
            {
                foreach (var o in close)
                {
                    if (guests == Most) return;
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
