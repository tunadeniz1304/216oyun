using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Masada oyuncuların önündeki fiş ve kartlar (#441, #507, #557, #651, yalnız House Edge): blackjack, poker, rulet, Hi-Lo, barbut ve çarkıfelek. Sandalye boşken hiçbiri görünmez.
    /// Önce el oynanır, sonuç masada görünür, sonra bahis kazanana ya da kasaya kayar, yığın büyür ya da küçülür, yeni bahis konur.
    /// Eller hesapta saniyede bir oynanır, burada birkaçı tek elde toplanır. Görünen sonuç herkesin gerçek sonucuna uyar:
    /// Hi-Lo ve barbutta 7'nin altı ya da üstü (TableThrow), blackjack'te kartların toplamı (TableCards), pokerde en iyi el (TablePoker), rulette topun düştüğü gözün rengi (RouletteBall).
    /// Fişe, karta ve topa kimin elinin gideceğini de masa söyler (HandReach). Zamanı dışarıdan alır: hızla hızlanır, duraklatınca durur.
    public class TableBets
    {
        /// Bir hareketin süresi ve iki hareketin başlangıcı arasındaki en kısa süre.
        public const float Seconds = 1, Rest = 2.6f;
        /// Yığın bu kadar fişlik tek modeldir; azalınca masanın içine gömülür, altı görünmez.
        public const int Most = 10, Least = 1;
        public const float ChipHigh = .013f;
        const float Hop = .09f;

        /// Parçaların adı (Built.partMeshes). Live ile başlayanlar yalnız burada, Still yalnız eski modlarda ve küçük resimde görünür.
        public const string Live = "seat", Still = "still", Dealer = Live + "dealer";
        public static string Stack(int i) => $"{Live}{i}stack";
        public static string Bet(int i) => $"{Live}{i}bet";
        /// Oyuncunun birinci ya da ikinci kartı.
        public static string Cards(int i, int card) => $"{Live}{i}cards{card}";
        public static bool IsLive(string kind) => kind.StartsWith(Live);

        /// betAt: bahsin yığının yanındaki yeri. from: örtüde sürüldüğü yer. goal: kaybedilen bahsin gittiği yer, null ise kasa.
        class Place
        {
            public Transform stack, bet; public Vector3 seat, stackAt, betAt, from; public Vector3? goal;
            public bool taken, waiting, won, paid, inHand, left, big, refund, half; public Transform rest; public int count, pending, hand; public float t = Seconds, push;
        }

        /// Rulette bahsin örtüye sürülme süresi ve topun bu saniyesinden sonra gelen sonuçların sıradaki atışa kalması.
        const float Push = .5f, Closed = 2;
        readonly string handSound;
        int preview = -1;

        // F1: boş koltukta da fişler ödeme bitene kadar kalır.
        public void Preview()
        {
            if (places.Count == 0) return;
            int seat = places.FindIndex(p => p.taken);
            if (seat < 0) { seat = preview = 0; Sit(places[seat]); }
            Played(seat, -1, true);
        }

        bool gripped; // top krupiyenin elindeydi
        readonly List<Place> places = new();
        readonly TableThrow toss; readonly TableCards cards; readonly TablePoker poker; readonly TableRound round; readonly RouletteBall ball; readonly FortuneWheel wheel; readonly Transform ballPart;
        readonly List<int?> results = new(); readonly Vector3 dealer; int shooter = -1;
        /// 7 gelirse ya da kart eşitse hepsi kasanın mı (masanın kuralı, HouseEdge). Değilse o sonuç hiç gösterilmez: hesapta kaybeden bahsin hepsini verir.
        public bool SevenToHouse;
        /// Hi-Lo'nun kartı ya da barbutun zarları. Rulet ve blackjack'te null.
        public TableThrow Toss => toss;
        /// Blackjack'in kartları. Ötekilerde null.
        public TableCards Deal => cards;
        /// Pokerin kartları. Ötekilerde null.
        public TablePoker Poker => poker;
        /// Çarkıfelek. Ötekilerde null.
        public FortuneWheel Wheel => wheel;
        readonly Vector3 bank, shoe; readonly Rect layout; readonly System.Random dice;

        /// Masada bir şey duyuldu: ses ve perdesi. Tam göründüğü anda çağrılır (TableSounds dinler).
        public System.Action<string, float> Sounded;

        /// Masada canlı parça yoksa null.
        public static TableBets Of(Transform visual, Built b, int seed, RouletteBall ball = null, GamePack pack = null) => b.partMeshes.Exists(p => p.kind == Stack(0)) ? new TableBets(visual, b, seed, ball, pack) : null;

        /// Krupiyenin yeri. House Edge'de rulet krupiyesi çarkın yanında durur: topa eli yetişsin.
        public static SeatSpec Placed(Built b, SeatSpec s)
        {
            if (s.kind == SeatKind.Dealer && b.partMeshes.Find(p => p.kind == "wheel") is { kind: not null } w) s.pos.x = w.pos.x + RouletteBall.Stand;
            return s;
        }

        TableBets(Transform visual, Built b, int seed, RouletteBall ball, GamePack pack)
        {
            (this.ball, bank, shoe, layout, dice) = (ball, b.bank, b.shoe, b.layout, new System.Random(seed));
            ballPart = visual.Find("ball");
            dealer = Placed(b, b.seats.Find(s => s.kind == SeatKind.Dealer)).pos;
            for (int i = 0; visual.Find(Stack(i)) is { } stack; i++)
            {
                var bet = visual.Find(Bet(i));
                places.Add(new Place { stack = stack, bet = bet, seat = b.seats[i].pos, stackAt = stack.localPosition, betAt = bet.localPosition });
            }
            round = pack?.MakeRound(visual, b, places.Count);
            if (round == null)
            {
                toss = TableThrow.Of(visual, shoe, layout, places.Count); cards = TableCards.Of(visual, b, places.Count); poker = TablePoker.Of(visual, b, places.Count);
                wheel = FortuneWheel.Of(visual, layout, places.Count); round = toss != null ? toss : cards != null ? cards : poker != null ? poker : wheel;
                if (round == null && pack != null && ball == null) round = new PackRound();
            }
            if (round is PackRound) handSound = pack.HandSound;
            if (round != null) round.Sounded = (sound, pitch) => Sounded?.Invoke(sound, pitch);
            foreach (var p in places) Clear(p);
        }
        /// Fişler el değiştirdi: kazanan varsa parlak, hepsi kasanınsa tok.
        void Paid(bool any, bool won) { if (any) Sounded?.Invoke("chips", won ? 1 : .84f); }

        // ---------- sorular (testler ve galeri) ----------
        public int Count => places.Count;
        public int Chips(int seat) => places[seat].count;
        public bool Shown(int seat) => places[seat].stack.gameObject.activeSelf;
        public bool Moving(int seat) => places[seat].taken && (places[seat].inHand || places[seat].t < Seconds);
        public bool InHand(int seat) => places[seat].inHand;
        public bool Won(int seat) => places[seat].won;
        /// Büyük kazancı salon görebilir mi: oynadığı elin sonucu masada görünüyor mu (HallCheer)?
        public bool Told(int seat)
        {
            return Told(seat, Due(seat));
        }
        /// Son gelen sonucun masada görüneceği elin sırası: bekleyen sonuç sıradaki eldedir (#694).
        public int Due(int seat) => places[seat].hand + (places[seat].waiting ? 1 : 0);
        /// O el masada göründü mü? Ardından gelen elin sonucu beklese de önceki görünmüş sayılır.
        public bool Told(int seat, int hand)
        {
            var p = places[seat]; if (p.hand != hand) return p.hand > hand;
            return ball != null ? !ball.Spinning : !p.inHand || round.Landed;
        }

        /// Bir el oynandı. gain: kasanın kazancı, eksiyse oyuncu kazandı.
        /// big: büyük kazanç; aynı elde toplanan kayıplar ne olursa olsun masada kazanç görünür, oyuncu kaybettiği ele sevinmesin.
        public void Played(int seat, int gain, bool big = false)
        {
            if (seat < 0 || seat >= places.Count) return;
            var p = places[seat]; p.pending += gain; p.waiting = true; p.big |= big;
        }
        /// Ortak yarışın sonucu: masadaki el hesaptakiyle aynı yarışı gösterir.
        public void Expect(int result) => (round as PackRound)?.Expect(result);
        /// Bekleyen sonuç: 1 kazandı, 0 berabere, -1 kaybetti.
        static int Result(Place p) => p.big ? 1 : -System.Math.Sign(p.pending);

        /// taken: sandalyede oturan var mı.
        public void Step(float dt, IReadOnlyList<bool> taken)
        {
            bool any = false;
            for (int i = 0; i < places.Count; i++)
            {
                var p = places[i]; bool sits = i < taken.Count && taken[i];
                if (preview == i)
                {
                    if (sits || !p.waiting && !p.inHand && p.t >= Seconds) preview = -1;
                    else sits = true;
                }
                if (sits != p.taken) { if (sits) Sit(p); else if (p.inHand) Leave(p); else Clear(p); }
                any |= sits || p.left; if (p.left) { if (dt > 0) Collect(p, dt); continue; }
                if (!sits || dt <= 0) continue;
                p.t += dt;
                if (p.t < Seconds + dt) Move(p);
            }
            if (ball != null) Spin(dt); else if (round != null) Round(dt, any);
        }

        // ---------- rulet ----------
        /// Top dönerken sonucu gelen, bahsini örtüye sürer; top düşünce ödenir. Geç gelen sonuç sıradaki atışı bekler.
        void Spin(float dt)
        {
            if (dt <= 0) return;
            bool held = ball.Time < RouletteBall.Grab; if (gripped && !held && ball.Spinning) Sounded?.Invoke("wheel", 1); gripped = held; // top elden çıktı
            bool paid = false, won = false;
            bool waits = places.Exists(p => p.waiting && !p.inHand);
            if (waits && ball.Ready) ball.Throw(0); // gözü hemen aşağıda seçilir
            if (waits && ball.Spinning && !ball.Aimed) ball.Aim(Pocket());
            foreach (var p in places)
            {
                if (p.waiting && !p.inHand && ball.Aimed && ball.Time < Closed && p.t >= Seconds)
                {
                    (p.inHand, p.won, p.pending, p.waiting, p.push) = (true, Result(p) > 0, 0, false, 0); p.big = false; p.hand++;
                    p.from = Cell(p, RouletteBall.ColourOf(ball.Number));
                }
                if (!p.inHand) continue;
                p.push += dt;
                if (ball.Spinning) p.bet.localPosition = Slide(p.betAt, p.from, p.push / Push); else { Pay(p); paid = true; won |= p.won; }
            }
            Paid(paid, won);
        }
        /// Topun gözü: bekleyenlerin sonucuna uyar. Kazanan yoksa arada bir yeşil gelir, hepsi kasanındır.
        int Pocket()
        {
            bool lost = !places.Exists(p => p.waiting && Result(p) > 0);
            return lost && dice.Next(12) == 0 ? 0 : dice.Next(1, RouletteBall.Pockets);
        }
        /// Örtüde sayıların yeri (Tools/make_textures.py: 1024 x 512, y aşağı). layout örtünün bahis konan parçasıdır (Shapes.Roulette).
        static readonly HashSet<int> reds = new() { 1, 3, 5, 7, 9, 12, 14, 16, 18, 19, 21, 23, 25, 27, 30, 32, 34, 36 };
        static Vector2 Field(Rect layout, float x, float y)
        {
            float high = layout.height / .68f, wide = layout.width + .16f;
            return new Vector2(layout.xMin - .08f + x / 1024 * wide, layout.yMin + .28f * high + (.5f - y / 512) * high);
        }
        /// Sayının (0-36) örtüdeki yeri ve rengi.
        public static Vector2 Number(Rect layout, int n) => n == 0 ? Field(layout, 54, 170) : Field(layout, 88 + ((n - 1) / 3 + .5f) * 68, 20 + (2 - (n - 1) % 3 + .5f) * 100);
        public static RouletteBall.Colour ColourOf(int n) => n == 0 ? RouletteBall.Colour.Green : reds.Contains(n) ? RouletteBall.Colour.Red : RouletteBall.Colour.Black;

        /// Bahsin sürüleceği sayı: kazananınki gelen renkten, kaybedeninki öbüründen, önüne yakın ve boş.
        Vector3 Cell(Place p, RouletteBall.Colour came)
        {
            float x = p.stackAt.x + ((float)dice.NextDouble() * 2 - 1) * .2f, best = float.MaxValue; var at = p.betAt;
            for (int n = 0; n <= 36; n++)
            {
                if (n == 0 && !(p.won && came == RouletteBall.Colour.Green) || ColourOf(n) == came != p.won) continue;
                var c = Number(layout, n); var spot = new Vector3(c.x, p.betAt.y, c.y);
                if (n == 0) spot.z += (places.IndexOf(p) - (places.Count - 1) / 2f) * .07f; // sıfıra birkaç kişi oynayabilir
                else if (places.Exists(o => o != p && o.inHand && (o.from - spot).sqrMagnitude < .005f)) continue;
                float far = Mathf.Abs(spot.x - x) + (spot.z - p.stackAt.z) * .35f; if (far < best) (best, at) = (far, spot);
            }
            return at;
        }

        // ---------- blackjack, poker, Hi-Lo, barbut ve çarkıfelek ----------
        int winner = -1, pushes;
        float elapsed;

        internal bool Signature(int seat)
        {
            if (winner >= 0 || round == null || !round.Landed || seat < 0 || seat >= Count || !places[seat].inHand || !Won(seat)) return false;
            winner = seat;
            elapsed = 0;
            pushes = 0;
            if (poker != null)
                foreach (var p in places)
                    if (p.inHand && !p.left && Goal(p) == places[seat].stackAt) pushes++;
            return true;
        }

        internal void StopSignature()
        {
            if (winner < 0) return;
            Pose(0);
            winner = -1;
        }

        void Pose(float k)
        {
            if (wheel != null) wheel.ExtraTurn(k);
            else if (toss != null) toss.Encore(k, bank.z);
            else if (cards != null) cards.GatherWin(winner, k);
            else if (poker != null)
            {
                // Bahisler sırayla yola çıkar, normal ödemeye katılır.
                var target = places[winner].stackAt;
                int n = 0;
                foreach (var p in places)
                {
                    if (p.left || !p.taken || Goal(p) != target || !p.inHand && p.t >= .4f) continue;
                    float normal = p.inHand ? 0 : p.t / .4f;
                    float delay = n++ * .56f / Mathf.Max(1, pushes - 1);
                    float advance = Mathf.Clamp01((k - delay) / .44f);
                    p.bet.localPosition = Slide(p.from, target, Mathf.Max(normal, advance));
                }
            }
        }

        /// Masada bekleyen sonuçların hepsi tek elde görülür.
        void Round(float dt, bool any)
        {
            if (winner >= 0 && (!places[winner].taken || round.Ready || WinSignature.Skip || WinSignature.Calm)) StopSignature();
            if (!any)
            {
                round.Clear();
                if (round is AutoRouletteRound && dt > 0) round.Step(dt);
                return;
            }
            if (dt <= 0) return;
            if (round.Ready) Begin();
            bool was = round.Playing, paid = false, won = false; round.Step(dt);
            foreach (var p in places)
            {
                if (!p.inHand) continue;
                if (round.Playing) p.bet.localPosition = Slide(p.betAt, p.from, round.Pushed);
                else if (was) { Pay(p); paid = true; won |= p.won; }
            }
            Paid(paid, won);
            if (winner < 0) return;
            elapsed += dt;
            float duration = wheel != null ? 1f : poker != null ? 1.05f : .8f;
            if (elapsed >= duration) StopSignature();
            else Pose(elapsed / duration);
        }
        /// Sonuçlar belli, kart ve zar onlara uyar. Zarda ve Hi-Lo'da kazananın bahsi gelen tarafa, kaybedeninki öbür tarafa konur; kazanan yoksa 7 de gelebilir.
        void Begin()
        {
            int n = 0, wins = 0; shooter = -1; results.Clear();
            for (int i = 0; i < places.Count; i++)
            {
                var p = places[i]; results.Add(p.waiting ? cards != null && p.big ? TableCards.Natural : Result(p) : null);
                if (!p.waiting) continue;
                (p.inHand, p.won, p.pending, p.waiting, p.from) = (true, Result(p) > 0, 0, false, p.betAt); p.big = false; p.hand++;
                p.refund = round is PackRound { TieReturns: true } && results[i] == 0;
                if (p.won) wins++;
                if (dice.Next(++n) == 0) shooter = i;
            }
            if (n == 0) return;
            if (round is PackRound custom) { custom.Begin(results, dice); for (int i = 0; i < places.Count; i++) places[i].half = custom.HalfBack && results[i] < 0; Sounded?.Invoke(handSound, 1); return; }
            if (cards != null) { cards.Deal(results, dice); return; }
            if (poker != null)
            {
                Pot(wins); poker.Deal(results, dice); return;
            }
            if (wheel != null)
            {
                int slice = wheel.Pick(dice);
                int winBox = FortuneWheel.BoxOf(FortuneWheel.Slices[slice]);
                for (int i = 0; i < places.Count; i++)
                {
                    if (places[i] is not { inHand: true } p) continue;
                    int box = p.won ? winBox : (winBox + 1 + dice.Next(FortuneWheel.Values.Length - 1)) % FortuneWheel.Values.Length;
                    p.from = wheel.Spot(box, i);
                }
                wheel.Spin(slice);
                return;
            }
            int side = wins == 0 && SevenToHouse && dice.NextDouble() < toss.Sevens ? 0 : Coin();
            for (int i = 0; i < places.Count; i++) if (places[i] is { inHand: true } p) p.from = toss.Spot(side == 0 ? Coin() : p.won ? side : -side, i);
            toss.Throw(side, places[shooter].stackAt, dice);
        }
        /// Pokerde bahisler ortada toplanır; kaybedenlerinki sırayla kazananlara gider. Kazanan yoksa krupiye toplar.
        void Pot(int wins)
        {
            int next = 0; for (int i = 0; i < places.Count; i++)
            {
                if (places[i] is not { inHand: true } p) continue;
                (p.from, p.goal) = (poker.Spot(i), null); if (p.won || wins == 0) continue;
                int nth = next++ % wins; foreach (var o in places) if (o.inHand && o.won && nth-- == 0) { p.goal = o.stackAt; break; }
            }
        }
        int Coin() => dice.Next(2) * 2 - 1;

        /// Elin sonucu göründü: ödeme başlar.
        void Pay(Place p) { p.inHand = false; p.paid = p.refund; p.t = 0; if (p.half) Split(p); if (!p.left) Move(p); }

        /// Yarım iade: bahis ikiye bölünür, yarısı yığına döner, öbür yarısı (rest) kasaya gider.
        static void Split(Place p)
        {
            if (!p.rest) { p.rest = Object.Instantiate(p.bet, p.bet.parent); p.rest.name = p.bet.name + "half"; }
            p.rest.localPosition = p.bet.localPosition;
            p.bet.localScale = p.rest.localScale = new Vector3(1, .5f, 1);
            Set(p.rest, true);
        }
        void MoveHalf(Place p, float k)
        {
            if (!p.half) return;
            if (k < .4f) { p.rest.localPosition = Slide(p.from, bank, k / .4f); return; }
            Whole(p);
        }
        static void Whole(Place p)
        {
            if (!p.half) return;
            p.half = false; p.bet.localScale = Vector3.one;
            if (p.rest) Set(p.rest, false);
        }

        void Sit(Place p)
        {
            Clear(p);
            p.taken = true; p.count = dice.Next(4, 8); p.t = Rest;
            p.bet.localPosition = p.betAt; Height(p);
            Set(p.stack, true); Set(p.bet, true);
        }
        void Clear(Place p)
        {
            Whole(p); p.taken = p.waiting = p.inHand = p.left = p.big = false; p.pending = 0;
            Set(p.stack, false); Set(p.bet, false); round?.Hide(places.IndexOf(p));
        }
        /// Parası biten, el sürerken kalkar: yığını kalkar, bahsi ve kartları elin sonunu bekler.
        static void Leave(Place p) { (p.taken, p.waiting, p.pending, p.left, p.big) = (false, false, 0, true, false); Set(p.stack, false); }
        void Collect(Place p, float dt)
        {
            if (p.inHand) return; // el sürüyor
            p.t += dt; float k = p.t / Seconds;
            if (k >= .4f) { Clear(p); return; }
            p.bet.localPosition = Slide(p.from, Goal(p), k / .4f); MoveHalf(p, k);
        }

        Vector3 Goal(Place p) => p.won || p.refund || p.half ? p.stackAt : p.goal ?? bank;
        void Move(Place p)
        {
            float k = Mathf.Clamp01(p.t / Seconds);
            if (k >= .4f && !p.paid) { p.paid = true; p.count = Mathf.Clamp(p.count + (p.won ? 2 : -1), Least, Most); Height(p); }
            MoveHalf(p, k);
            p.bet.localPosition = k < .4f ? Slide(p.from, Goal(p), k / .4f) : Slide(p.stackAt, p.betAt, (k - .55f) / .35f);
            Set(p.bet, k < .4f || k >= .55f); // arada fişler yığında ya da kasada
        }

        // ---------- eller ----------
        const float Palm = .045f; // avuç, tuttuğu şeyin bu kadar üstünde
        /// Oyuncunun eli: bahsini sürerken, kazancını çekerken, yeni bahsini koyarken fişte; zarı atarken zarda; değilse masanın kenarında.
        public Vector3 HandOf(int seat)
        {
            var p = places[seat]; float k = p.t / Seconds;
            Vector3? at = (round as PackRound)?.ThrowerHand(seat) is { } hand ? hand
                : seat == shooter && toss?.Thrower is { } die ? die
                : p.inHand ? (ball != null ? p.push < Push : round.Pushed is > 0 and < 1) ? p.bet.localPosition : null
                : k < .4f && p.won || k is > .45f and < .95f ? p.bet.localPosition : null;
            // Kafesin kolu avucun içindedir, fişin ve zarın üstünde durur (#1172).
            if (at is { } a) return HandReach.Near(p.seat, a + Vector3.up * (round is TombalaRound ? 0 : Palm), HandReach.Sitting);
            var inward = p.stackAt - p.seat; inward.y = 0;
            return p.seat + inward.normalized * .3f + Vector3.Cross(Vector3.up, inward.normalized) * .11f + Vector3.up * (p.stackAt.y + .03f);
        }
        /// Oyuncu işini sol eliyle mi yapıyor?
        public bool LeftHand(int seat) => round is PackRound pack && pack.LeftHand(seat);
        /// Kafesin kolu masanın ortasındadır, çeviren eğilir.
        public bool Bows(int seat) => round is TombalaRound cage && cage.ThrowerHand(seat) != null;
        /// Yemek tabağının yeri: oyuncunun önünde, fişlerinin öbür yanında (#1172).
        public Vector3 PlateAt(int seat)
        {
            var p = places[seat]; var inward = p.stackAt - p.seat; inward.y = 0; inward.Normalize();
            var right = Vector3.Cross(Vector3.up, inward); var chips = p.stackAt - p.seat;
            float side = Vector3.Dot(chips, right) > .02f ? -1 : 1;
            return new Vector3(p.seat.x, p.stackAt.y, p.seat.z) + inward * .33f + right * (side * .15f);
        }
        /// Krupiyenin eli: topta, kartta, zarda ya da kasaya çektiği fişlerde; değilse masanın kenarında.
        public Vector3 DealerHand
        {
            get
            {
                Vector3? at = ball != null
                    ? ball.Hand != null ? ball.Time < RouletteBall.Grab && ballPart ? ballPart.localPosition : ball.Hand : null
                    : round?.Hand;
                if (at == null)
                {
                    var sum = Vector3.zero; int n = 0;
                    foreach (var p in places) if (!p.inHand && !p.won && p.t < Seconds * .4f && (p.taken || p.left)) { sum += (p.half && p.rest ? p.rest : p.bet).localPosition; n++; }
                    if (n > 0) at = sum / n;
                }
                if (at is { } a) return HandReach.Near(dealer, a + Vector3.up * Palm, HandReach.Standing);
                return dealer + new Vector3(-.11f, bank.y + .03f, -.36f);
            }
        }

        /// Elin başından geçen saniye (rulette topun atılışından, ötekilerde elin başından).
        public float HandTime => ball != null ? ball.Time : round != null ? round.Time : float.MaxValue;
        /// El oynanıyor mu?
        public bool HandPlaying => ball != null ? ball.Spinning : round != null && round.Playing;
        /// Sonucun masada göründüğü an (elin saniyesi).
        public float ResultAt => ball != null ? RouletteBall.Seconds : toss != null ? TableThrow.Land : cards != null ? TableCards.Land : poker != null ? TablePoker.Land : wheel != null ? FortuneWheel.Land : round is PackRound custom ? custom.ResultAt : 0f;
        /// Krupiyenin elinin gerçekten gideceği bir iş var mı? (yoksa el boşta, kenarda/destede)
        public bool DealerReach
        {
            get
            {
                if (ball != null) return ball.Hand != null;
                if (round != null && round.Hand != null) return true;
                foreach (var p in places) if (!p.inHand && !p.won && p.t < Seconds * .4f && (p.taken || p.left)) return true;
                return false;
            }
        }
        /// Oyuncunun elinin gerçekten uzanacağı bir iş var mı? (fiş sürme/çekme ya da zar atma; yoksa el boşta, küçük hareketler oynayabilir)
        public bool PlayerReach(int seat)
        {
            if (seat < 0 || seat >= places.Count) return false;
            var p = places[seat]; float k = p.t / Seconds;
            if (seat == shooter && toss?.Thrower != null || (round as PackRound)?.ThrowerHand(seat) != null) return true;
            if (p.inHand) return ball != null ? p.push < Push : round != null && round.Pushed is > 0 and < 1;
            return k < .4f && p.won || k is > .45f and < .95f;
        }

        static void Height(Place p) => p.stack.localPosition = p.stackAt + Vector3.down * ((Most - p.count) * ChipHigh);
        internal static Vector3 Slide(Vector3 a, Vector3 b, float k) { k = Mathf.SmoothStep(0, 1, k); return Vector3.Lerp(a, b, k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * Hop); }
        internal static void Set(Transform t, bool on) { if (t.gameObject.activeSelf != on) t.gameObject.SetActive(on); }
    }

    /// Hi-Lo'nun açılan kartı ve barbutun zarları (#507, yalnız House Edge). İkisinde de sonuç 7'nin altı ya da üstüdür (BALANCE 10.1 ve 10.2):
    /// kart masadaki açık 7'den, zarların toplamı 7'den küçük ya da büyüktür. Kazanan tarafın çevresi yanar.
    public class TableThrow : TableRound
    {
        /// Bahisler sürülür (Push), kart ya da zar gelir (Land), sonuç okunsun diye biraz beklenir (Seconds). Sonra ödeme, Rest sonra yeni el.
        public const float Push = .5f, Land = 1.4f, Seconds = 1.85f, Rest = 1.35f;
        /// Zarın yarı kenarı; uzaktan seçilsin diye House Edge'de büyür.
        public const float DieHalf = .037f; const float Big = 1.3f;
        /// Açılan kartların sayıları. Papaz 13.
        public static readonly int[] Cards = { 2, 3, 5, 7, 9, 10, 13 };

        public const string Mark = TableBets.Live + "mark", SevenMark = TableBets.Live + "markseven";
        public static string Card(int number) => $"{TableBets.Live}card{number}";

        readonly Transform[] die, cards; readonly Transform mark, seven, reference;
        readonly Vector3[] from = new Vector3[2], to = new Vector3[2], hold = new Vector3[2], axis = new Vector3[2];
        readonly Quaternion[] was = new Quaternion[2], end = new Quaternion[2];
        readonly Vector3 deck, spot; readonly Rect cloth; readonly float high; readonly int seats;
        int now = -1, next = -1;
        protected override (float, float, float) Times => (Land, Seconds, Rest);

        /// Gelen kart ya da zarların toplamı. Daha el oynanmadıysa 0.
        public int Number { get; private set; }
        /// Bir zarın gösterdiği ya da göstereceği yüz.
        public int Face(int i) => faces[i];
        readonly int[] faces = { 1, 1 };
        bool Dice => die != null;
        /// Kart açıldı ya da zarlar durdu mu?
        public override bool Landed => Number > 0 && t >= Land;
        /// Bahislerin sürülme payı (0-1).
        public override float Pushed => Mathf.Clamp01(t / Push);
        /// Hi-Lo'da kart açılana kadar kartta; barbutta krupiye zarı tutmaz, kasanın fişlerini süpürürken uzanır.
        public override Vector3? Hand => Dice ? null : t >= Land ? null : now >= 0 ? cards[now].localPosition : deck;
        /// Zarı atanın eli: zarları çuhadan alır, savurur ve bırakana kadar izler. Barbut değilse ya da bıraktıysa null.
        public Vector3? Thrower => !Dice || t >= Push + .22f ? null : die[0].localPosition;
        /// Herkes kaybettiyse 7 gelme payı: iki zarda sık, kartta seyrek.
        public float Sevens => Dice ? .28f : .1f;

        /// Masada kart ya da zar yoksa null.
        public static TableThrow Of(Transform visual, Vector3 deck, Rect cloth, int seats) => visual.Find(Mark) ? new TableThrow(visual, deck, cloth, seats) : null;

        TableThrow(Transform visual, Vector3 deck, Rect cloth, int seats)
        {
            (this.deck, this.cloth, this.seats, mark, seven) = (deck, cloth, seats, visual.Find(Mark), visual.Find(SevenMark)); high = mark.localPosition.y;
            if (visual.Find("die0") is { } a && visual.Find("die1") is { } b)
            {
                die = new[] { a, b };
                for (int i = 0; i < 2; i++) { die[i].localScale = Vector3.one * Big; to[i] = Flat(die[i].localPosition, high + DieHalf * Big); end[i] = Quaternion.Euler(0, 20 + i * 50, 0); Settle(i); }
            }
            else
            {
                cards = System.Array.ConvertAll(Cards, n => visual.Find(Card(n))); spot = cards[0].localPosition;
                reference = visual.Find("flip");
                if (reference) reference.localPosition = new Vector3(-spot.x, spot.y, spot.z);
            }
            Clear();
        }
        static Vector3 Flat(Vector3 p, float y) => new(p.x, y, p.z);

        // ---------- örtünün yerleri (Tools/make_textures.py: 512 x 256, y aşağı) ----------
        static Rect On(Rect c, float x0, float y0, float x1, float y1) => Rect.MinMaxRect(c.xMin + x0 / 512 * c.width, c.yMax - y1 / 256 * c.height, c.xMin + x1 / 512 * c.width, c.yMax - y0 / 256 * c.height);
        /// Sayının örtüdeki yeri: barbutta kendi karesi, Hi-Lo'da LOW ya da HIGH.
        public static Rect Field(Rect cloth, bool dice, int number)
        {
            if (!dice) return number == 7 ? On(cloth, 204, 66, 308, 216) : number < 7 ? On(cloth, 14, 14, 186, 242) : On(cloth, 326, 14, 498, 242);
            if (number == 7) return On(cloth, 361, 10, 502, 246);
            float x = 8 + (number < 7 ? number - 2 : number - 8) * 70, y = number < 7 ? 8 : 160; return On(cloth, x, y, x + 70, y + 88);
        }
        /// 7'nin altı (-1) ya da üstü (1) için bahis konan yer.
        public static Rect Side(Rect cloth, bool dice, int side)
        {
            if (!dice) return Field(cloth, false, 7 + side);
            Rect a = Field(cloth, true, side < 0 ? 2 : 8), b = Field(cloth, true, side < 0 ? 6 : 12); return Rect.MinMaxRect(a.xMin, a.yMin, b.xMax, b.yMax);
        }
        /// Oyuncunun o taraftaki yeri: iki bahis üst üste gelmez, sayılar ve oklar açıkta kalır. Barbutta ortaya yakın durur: masanın yüksek kenarı örtmesin.
        public Vector3 Spot(int side, int seat)
        {
            var r = Side(cloth, Dice, side);
            return Dice ? new Vector3(Mathf.Lerp(r.xMin, r.xMax, (seat + .5f) / seats), high, side < 0 ? r.yMin + r.height * .15f : r.yMax - r.height * .15f)
                : new Vector3(Mathf.Lerp(r.xMin, r.xMax, seat % 2 == 0 ? .13f : .87f), high, Mathf.Lerp(r.yMin, r.yMax, .14f + seat / 2 * .33f));
        }

        // ---------- atış ----------
        /// side: 7'nin altı -1, üstü 1, kendisi 0. shooter: zarı atanın fişleri.
        public void Throw(int side, Vector3 shooter, System.Random dice)
        {
            Dark(); t = 0;
            if (!Dice)
            {
                do next = dice.Next(Cards.Length); while (SideOf(Cards[next]) != side || next == now && side != 0);
                Number = Cards[next]; return;
            }
            do { faces[0] = dice.Next(1, 7); faces[1] = dice.Next(1, 7); } while (SideOf(faces[0] + faces[1]) != side);
            Number = faces[0] + faces[1];
            var band = On(cloth, 8, 96, 358, 160); float Next(float far) => ((float)dice.NextDouble() * 2 - 1) * far;
            var at = new Vector3(Mathf.Lerp(band.xMin, band.xMax, .32f + (float)dice.NextDouble() * .36f), high + DieHalf * Big, band.center.y);
            var hand = Vector3.Lerp(Flat(shooter, high + .32f), Flat(at, high + .32f), .16f);
            for (int i = 0; i < 2; i++)
            {
                (from[i], was[i]) = (die[i].localPosition, die[i].localRotation);
                hold[i] = hand + new Vector3(i * .1f - .05f, i * .03f, 0);
                to[i] = at + new Vector3((i * 2 - 1) * (.08f + Next(.015f)), 0, Next(band.height * .12f));
                end[i] = Quaternion.Euler(0, Next(40), 0) * Up(faces[i]);
                axis[i] = new Vector3(Next(1), Next(.4f), i * 2 - 1).normalized;
            }
        }
        static int SideOf(int number) => System.Math.Sign(number - 7);

        /// Zarın bu yüzü üste gelsin (Shapes.Die: üstte 1, altta 6, sağda 2, solda 5, arkada 3, önde 4).
        public static Quaternion Up(int face) => face switch { 2 => Quaternion.Euler(0, 0, 90), 3 => Quaternion.Euler(-90, 0, 0), 4 => Quaternion.Euler(90, 0, 0), 5 => Quaternion.Euler(0, 0, -90), 6 => Quaternion.Euler(180, 0, 0), _ => Quaternion.identity };

        public override void Step(float dt)
        {
            if (t >= Seconds + Rest) return;
            before = t; t += dt; float k = Mathf.Clamp01((t - Push) / (Land - Push));
            if (Dice) for (int i = 0; i < 2; i++) Roll(i, k); else Deal(k);
            if (Dice) { if (before == 0) Say("rattle"); if (Just(Mathf.Lerp(Push, Land, .2f))) Say("dice"); } // avuçta, sonra ilk sekiş (Roll)
            else { if (Just(Push)) Say("deal"); if (Just(Mathf.Lerp(Push, Land, .62f))) Say("flip", 1.06f); }
            if (t < Land) return;
            bool on7 = Number == 7; TableBets.Set(mark, !on7); if (seven) TableBets.Set(seven, on7);
            if (!on7) { var f = Side(cloth, Dice, SideOf(Number)).center; mark.localPosition = new Vector3(f.x, high, f.y); }
        }
        internal void Encore(float k, float rim)
        {
            if (!Dice)
            {
                if (now >= 0) cards[now].localPosition = TableCards.GatherAt(spot, deck, k, 0);
                if (reference) reference.localPosition = TableCards.GatherAt(new Vector3(-spot.x, spot.y, spot.z), deck, k, 1);
                return;
            }
            // Kenar çıtasının merkezi bankanın hizasında.
            for (int i = 0; i < 2; i++)
            {
                float hit = .36f + i * .07f;
                float u = k < hit ? k / hit : (1 - k) / (1 - hit);
                var p = to[i];
                p.z = Mathf.Lerp(p.z, rim - .04f - DieHalf * Big, u);
                p.y += (k < hit ? .1f : .06f) * 4 * u * (1 - u);
                die[i].localPosition = p;
            }
        }

        /// Zarlar atanın eline gider, oradan ortaya yuvarlanır.
        void Roll(int i, float k)
        {
            if (k >= 1) { Settle(i); return; }
            if (k <= 0) { float h = Pushed; die[i].localPosition = TableBets.Slide(from[i], hold[i], h); die[i].localRotation = Quaternion.Slerp(was[i], Quaternion.AngleAxis(900, axis[i]) * end[i], h); return; }
            float left = 1 - k; var p = Vector3.Lerp(hold[i], to[i], 1 - left * left);
            p.y = to[i].y + (hold[i].y - to[i].y) * Mathf.Abs(Mathf.Cos(k * Mathf.PI * 2.5f)) * left;
            die[i].localPosition = p; die[i].localRotation = Quaternion.AngleAxis(left * left * 900, axis[i]) * end[i];
        }
        void Settle(int i) { die[i].localPosition = to[i]; die[i].localRotation = end[i]; }
        /// Eski kart desteye döner, yenisi kapalı gelir ve yerinde açılır.
        void Deal(float k)
        {
            if (k <= 0) { if (now >= 0) Turn(now, 1 - Pushed); return; }
            if (now != next) { if (now >= 0) TableBets.Set(cards[now], false); now = next; TableBets.Set(cards[now], true); }
            Turn(now, k);
        }
        void Turn(int i, float k)
        {
            cards[i].localPosition = TableBets.Slide(deck, spot, k / .7f); // Slide payı kendisi sınırlar
            cards[i].localPosition += Vector3.up * (Mathf.Sin(Mathf.Clamp01((k - .5f) / .5f) * Mathf.PI) * .07f);
            cards[i].localRotation = Quaternion.Euler(0, 0, 180 * (1 - Mathf.SmoothStep(0, 1, (k - .5f) / .5f)));
        }
        void Dark() { TableBets.Set(mark, false); if (seven) TableBets.Set(seven, false); }
        /// Masa boşaldı: ışık söner, açılan kart kalkar, zarlar düşeceği yerde durur.
        public override void Clear()
        {
            Dark();
            if (Dice) { if (Playing) for (int i = 0; i < 2; i++) Settle(i); }
            else foreach (var c in cards) TableBets.Set(c, false);
            now = next = -1; t = float.MaxValue;
        }
    }

    /// Çarkıfeleğin dönüşü, kazanan dilimin ve örtüdeki bahis kutusunun ışığı (yalnız House Edge).
    /// Dilimler [1, 2, 5, 10, 20] değerlerini sırayla taşır; çark en az üç tur atıp kazanan dilimde durur.
    public class FortuneWheel : TableRound
    {
        /// Bahis sürülür (Push), çark durur (Land), sonuç okunur (Seconds), ödeme ve yeni el (Rest).
        public const float Push = .5f, Land = 2.6f, Seconds = 3.4f, Rest = 1.1f;
        /// 16 dilimin değerleri: 1, 2, 5, 10, 20.
        public static readonly int[] Slices = { 1, 2, 1, 5, 1, 2, 1, 10, 1, 2, 1, 5, 1, 2, 1, 20 };
        /// Örtüdeki beş bahis kutusunun değerleri.
        public static readonly int[] Values = { 1, 2, 5, 10, 20 };
        /// Çarkın parçası. Eşyanın türüyle aynı ad olmaz: gövde o adı taşır, arayan çark yerine masayı bulup onu döndürür (#651).
        public const string Part = "fortunewheel";
        /// Kazanan dilimin ve bahis kutusunun ışık parçaları.
        public const string SliceGlow = TableBets.Live + "wheelglow", BoxGlow = TableBets.Live + "boxglow";

        readonly Transform wheel, sliceGlow, boxGlow; readonly Rect cloth; readonly float high; readonly int seats;
        float angle, startAngle, spinDelta;
        /// Kazanan dilim; henüz oynanmadıysa -1.
        public int Slice { get; private set; } = -1;
        /// Kazanan dilimin değeri; yoksa 0.
        public int Value => Slice >= 0 ? Slices[Slice] : 0;
        /// Kazanan değerin örtüdeki kutusu; yoksa -1.
        public int WinBox => Slice >= 0 ? BoxOf(Value) : -1;
        /// Işıklar yanıyor mu?
        public bool Lit => sliceGlow && sliceGlow.gameObject.activeSelf;
        protected override (float, float, float) Times => (Land, Seconds, Rest);
        public override bool Landed => Slice >= 0 && t >= Land;
        public override float Pushed => Mathf.Clamp01(t / Push);
        /// Çarkıfelekte krupiye yok.
        public override Vector3? Hand => null;

        /// Değerin örtüdeki kutu numarası (0-4).
        public static int BoxOf(int value) => System.Array.IndexOf(Values, value);
        /// Dilimin derecesi: 0 en üstteki dilimin ortası.
        public static float AngleOf(int slice) => Mathf.Repeat(slice * (360f / Slices.Length), 360f);
        /// Bahis örtüsündeki (bets, 512 x 128) kutu numarasının yeri.
        public static Rect Box(Rect cloth, int box)
        {
            float x0 = cloth.xMin + (8f + box * 99.5f) / 512f * cloth.width;
            float w = 92f / 512f * cloth.width;
            float y0 = cloth.yMin + 10f / 128f * cloth.height;
            float h = 108f / 128f * cloth.height;
            return new Rect(x0, y0, w, h);
        }

        /// Masada çark ve kazanan dilim ışığı yoksa null.
        public static FortuneWheel Of(Transform visual, Rect cloth, int seats) => visual.Find(Part) && visual.Find(SliceGlow) ? new FortuneWheel(visual, cloth, seats) : null;

        FortuneWheel(Transform visual, Rect cloth, int seats)
        {
            (this.cloth, this.seats) = (cloth, seats);
            wheel = visual.Find(Part); sliceGlow = visual.Find(SliceGlow); boxGlow = visual.Find(BoxGlow);
            high = boxGlow ? boxGlow.localPosition.y : .666f;
            angle = wheel.localEulerAngles.z;
            Clear();
        }

        /// Yeni dilim seçer; aynı dilim arka arkaya gelmesin diye tekrar dener.
        public int Pick(System.Random dice)
        {
            int next;
            do next = dice.Next(Slices.Length); while (next == Slice);
            return next;
        }

        /// Kutu içinde oyuncunun bahsinin duracağı yer: iki sütun, örtünün yüksekliğinde.
        public Vector3 Spot(int box, int seat)
        {
            var r = Box(cloth, box);
            float u = seat % 2 == 0 ? .28f : .72f;
            float v = seats <= 2 ? .5f : Mathf.Lerp(.24f, .76f, (seat / 2) / Mathf.Max(1f, (seats - 1) / 2));
            return new Vector3(Mathf.Lerp(r.xMin, r.xMax, u), high, Mathf.Lerp(r.yMin, r.yMax, v));
        }

        internal void ExtraTurn(float k)
        {
            wheel.localRotation = Quaternion.Euler(0, 0, angle + 360 * Mathf.SmoothStep(0, 1, k));
            TableBets.Set(sliceGlow, k == 0);
        }

        /// Çarkı kazanan dilime doğru döndürür: en az üç tur, sonra o dilimde durur.
        public void Spin(int slice)
        {
            Dark(); t = 0; Slice = slice;
            startAngle = Mathf.Repeat(angle, 360f);
            float target = AngleOf(slice);
            float rem = Mathf.Repeat(target - startAngle, 360f);
            spinDelta = 3f * 360f + rem;
        }

        public override void Step(float dt)
        {
            if (dt <= 0 || t >= Seconds + Rest) return;
            before = t; t += dt;
            if (Just(Push)) Say("clack"); // çark döndü
            float k = Mathf.Clamp01((t - Push) / (Land - Push));
            float left = 1f - k;
            float ease = 1f - left * left * left;
            angle = k >= 1f ? AngleOf(Slice) : startAngle + spinDelta * ease;
            wheel.localRotation = Quaternion.Euler(0, 0, angle);
            if (t < Land) return;
            TableBets.Set(sliceGlow, true);
            if (boxGlow) { var c = Box(cloth, WinBox).center; boxGlow.localPosition = new Vector3(c.x, high, c.y); TableBets.Set(boxGlow, true); }
        }

        void Dark()
        {
            if (sliceGlow) TableBets.Set(sliceGlow, false);
            if (boxGlow) TableBets.Set(boxGlow, false);
        }

        public override void Clear()
        {
            Dark();
            if (Playing && Slice >= 0) { angle = AngleOf(Slice); wheel.localRotation = Quaternion.Euler(0, 0, angle); }
            Slice = -1; t = float.MaxValue;
        }
    }
}
