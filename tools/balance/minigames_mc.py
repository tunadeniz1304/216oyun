# -*- coding: utf-8 -*-
"""House Edge mini oyun teorik RTP hesaplari ve Monte Carlo dogrulamasi.

Varsayilan calistirma:
    python tools/balance/minigames_mc.py

- slot, carkifelek, crash, mines, rulet, Hi-Lo, sokak barbutu: 1.000.000 tur
- blackjack ve video poker: 200.000 el (oyun basi; iki kural secenegi de)

Tohum (seed) sabit oldugu icin ayni komut ayni sonucu uretir.
Argumanlar: --seed N  --rounds N  --hands N  --games slot,wheel,...
            --quick (kisa deneme calistirmasi)
"""
import argparse
import math
import random
import sys
import time

# ------------------------------------------------------------------- slot
# Uc makarali slot: uc makara da ayni sembol agirliklarini kullanir.
# Odeme yalnizca uc ayni sembolde (3-of-a-kind) verilir; carpalar toplam
# donus (bahsin kac kati odendigi) olarak yazilmistir.
SLOT_SYMBOLS = ["CHERRY", "LEMON", "BELL", "BAR", "SEVEN", "DIAMOND"]
SLOT_PAYOUTS = [8, 12, 20, 50, 120, 800]
# RTP kaydiricisi uc hazir agirlik setinden birini secer (kesikli kaydirici).
SLOT_WEIGHT_PRESETS = {
    85: [37, 27, 19, 10, 5, 2],
    90: [30, 29, 19, 17, 4, 1],
    95: [35, 26, 16, 18, 2, 3],
}
SLOT_DEFAULT_PRESET = 90


def slot_theoretical_rtp(weights):
    return sum(((w / 100.0) ** 3) * p for w, p in zip(weights, SLOT_PAYOUTS))


def run_slot(rng, rounds):
    weights = SLOT_WEIGHT_PRESETS[SLOT_DEFAULT_PRESET]
    cum = []
    acc = 0
    for w in weights:
        acc += w
        cum.append(acc)
    rnd = rng.random
    total_return = 0.0
    for _ in range(rounds):
        idx = []
        for _reel in range(3):
            r = rnd() * 100.0
            for i, c in enumerate(cum):
                if r < c:
                    idx.append(i)
                    break
        if idx[0] == idx[1] == idx[2]:
            total_return += SLOT_PAYOUTS[idx[0]]
    return total_return / rounds


# ------------------------------------------------------------------- cark
# 20 dilim. Carpalar toplam donustur: 0 kayip, 1 bahis iadesi (karsiz),
# 2 ve uzeri net kazanc carpani.
WHEEL_PRESETS = {
    85: [0] * 12 + [1] * 5 + [2] * 2 + [8],
    90: [0] * 12 + [1] * 6 + [2] + [10],
}
WHEEL_DEFAULT_PRESET = 90


def wheel_theoretical_rtp(slices):
    return sum(slices) / len(slices)


def run_wheel(rng, rounds):
    slices = WHEEL_PRESETS[WHEEL_DEFAULT_PRESET]
    rnd = rng.random
    total = 0
    n = len(slices)
    for _ in range(rounds):
        total += slices[int(rnd() * n)]
    return total / rounds


# ------------------------------------------------------------------ crash
# Patlama noktasi dagilimi: P(crash >= x) = R / x  (x >= 1), R hedef RTP.
# x = 1 sinirinda 1-R olasilikla aninda patlama (1.00) vardir.
# Oyuncu m carpanda cikar: kazanc olasiligi R/m, odeme m, RTP = R.
CRASH_RTP_DEFAULT = 0.95
CRASH_CAP = 100.0
CRASH_CASHOUT_TARGET = 2.0


def crash_sample(rng, rtp):
    u = rng.random()
    crash = rtp / (1.0 - u)
    if crash < 1.0:
        crash = 1.0
    if crash > CRASH_CAP:
        crash = CRASH_CAP
    return crash


def run_crash(rng, rounds):
    rnd = rng.random
    rtp = CRASH_RTP_DEFAULT
    target = CRASH_CASHOUT_TARGET
    total_return = 0.0
    survive10 = 0
    for _ in range(rounds):
        crash = rtp / (1.0 - rnd())
        if crash < 1.0:
            crash = 1.0
        elif crash > CRASH_CAP:
            crash = CRASH_CAP
        if crash >= target:
            total_return += target
        if crash >= 10.0:
            survive10 += 1
    return total_return / rounds, survive10 / rounds


# ------------------------------------------------------------------ mines
# 5x5 izgara, M mayin. k guvenli acilis sonrasi adil carpman:
#   C(25,k) / C(25-M,k) = urun_{i=0..k-1} (25-i)/(25-M-i)
# Uygulanan carpman = adil carpman * RTP hedefi (0.95 varsayilan).
# Boylece her durma kuralinda beklenen donus RTP'nin kendisidir.
MINES_GRID = 25
MINES_DEFAULT_MINES = 5
MINES_DEFAULT_CASHOUT_AFTER = 5
MINES_RTP_DEFAULT = 0.95


def mines_fair_multiplier(mines, safe_picks):
    mult = 1.0
    for i in range(safe_picks):
        mult *= (MINES_GRID - i) / (MINES_GRID - mines - i)
    return mult


def mines_applied_multiplier(mines, safe_picks, rtp=MINES_RTP_DEFAULT):
    return mines_fair_multiplier(mines, safe_picks) * rtp


def run_mines(rng, rounds):
    mines = MINES_DEFAULT_MINES
    picks_target = MINES_DEFAULT_CASHOUT_AFTER
    mult = mines_applied_multiplier(mines, picks_target)
    rnd = rng.random
    total_return = 0.0
    # Sira agacindan ilerleme: hayatta kalinan her adimda mayin sayisi ayni
    # kalir, kalan karo azalir. Bu, gercek izgara yerlesimiyle ayni dagilimi
    # verir ve cok daha hizlidir.
    safe_prob = [(MINES_GRID - i - mines) / (MINES_GRID - i)
                 for i in range(picks_target)]
    for _ in range(rounds):
        survived = True
        for p in safe_prob:
            if rnd() >= p:
                survived = False
                break
        if survived:
            total_return += mult
    return total_return / rounds


# ----------------------------------------------------------------- rulet
ROULETTE_RED_NUMBERS = {1, 3, 5, 7, 9, 12, 14, 16, 18, 20, 22, 24, 26, 28,
                        30, 32, 34, 36}


def run_roulette(rng, rounds, pockets):
    rnd = rng.random
    total_return = 0.0
    reds = ROULETTE_RED_NUMBERS
    for _ in range(rounds):
        n = int(rnd() * pockets)
        if n in reds:
            total_return += 2.0
    return total_return / rounds


# ------------------------------------------------------------------- hilo
# Tek adimlik Hi-Lo: acik kart sonraki tahmin icin bilinir, tahmin yonundeki
# kart sayisi p_win, esit kart sayisi 3/51.
#   Esitlikte ev kazanir (%5 avantaj): odeme = 0.95 / p_win
#   Esitlikte bahis iade (0 avantaj): odeme = (1 - 3/51) / p_win
# Zincir oynamada her adim avantaj carpanini yeniden uygular:


def hilo_counts(open_rank):
    higher = (13 - open_rank) * 4
    lower = (open_rank - 1) * 4
    tie = 3
    return higher, lower, tie


def hilo_payout(open_rank, tie_rule):
    higher, lower, _tie = hilo_counts(open_rank)
    p_win = max(higher, lower) / 51.0
    if tie_rule == "house":
        return round(0.95 / p_win, 2)
    return round((1.0 - 3.0 / 51.0) / p_win, 2)


def hilo_theoretical_rtp(tie_rule):
    total = 0.0
    for rank in range(1, 14):
        higher, lower, tie = hilo_counts(rank)
        p_win = max(higher, lower) / 51.0
        payout = hilo_payout(rank, tie_rule)
        if tie_rule == "house":
            total += p_win * payout
        else:
            total += p_win * payout + (tie / 51.0) * 1.0
    return total / 13.0


def run_hilo(rng, rounds, tie_rule):
    rnd = rng.random
    randint = rng.randint
    total_return = 0.0
    for _ in range(rounds):
        open_rank = randint(1, 13)
        higher, lower, tie = hilo_counts(open_rank)
        guess_high = higher >= lower
        p_win_cards = higher if guess_high else lower
        # 51 karttan cekilis: yuksek bolge, dusuk bolge, esit bolge
        draw = int(rnd() * 51)
        if guess_high:
            won = draw < p_win_cards
            tied = (not won) and draw < p_win_cards + tie
        else:
            won = draw >= 51 - p_win_cards
            tied = (not won) and draw >= 51 - p_win_cards - tie
        if won:
            total_return += hilo_payout(open_rank, tie_rule)
        elif tied and tie_rule == "push":
            total_return += 1.0
    return total_return / rounds


# ------------------------------------------------------------ sokak barbut
# Iki zar toplami: 7 alti 15/36, 7 esit 6/36, 7 ustu 15/36.
# Odeme toplam donus 2.00 (net +1). Iki kural: 7'de ev kazanir / yaris iade.
def run_street_craps(rng, rounds):
    randint = rng.randint
    under = 0
    seven = 0
    for _ in range(rounds):
        s = randint(1, 6) + randint(1, 6)
        if s < 7:
            under += 1
        elif s == 7:
            seven += 1
    over = rounds - under - seven
    # Oyuncu tek yon tahmin eder (ornegin 7 alti); ust taraf da simetriktir.
    win = under
    rtp_house = (win * 2.0) / rounds
    rtp_half = (win * 2.0 + seven * 0.5) / rounds
    return rtp_house, rtp_half, seven / rounds


# -------------------------------------------------------------- blackjack
# Basitlestirilmis kural seti: 6 deste, dealer soft 17'de durur, surrender
# yok, split yok ( Dalga 1 kural seti; split yoklugunun bedeli yaklasik
# %0,09 ev avantaji ). Double yalnizca ilk iki karda, temel stratejiye gore.
BJ_CARD_VALUES = [2, 3, 4, 5, 6, 7, 8, 9, 10, 10, 10, 10, 11]


def bj_hand_value(cards):
    total = sum(cards)
    aces = 0
    for c in cards:
        if c == 11:
            aces += 1
    while total > 21 and aces > 0:
        total -= 10
        aces -= 1
    is_soft = aces > 0 and total <= 21
    return total, is_soft


class Shoe:
    def __init__(self, rng, decks=6):
        self.rng = rng
        self.decks = decks
        self.cards = []
        self.pos = 0
        self.reshuffle()

    def reshuffle(self):
        cards = []
        for _ in range(self.decks):
            for v in BJ_CARD_VALUES:
                cards.extend([v] * 4)
        self.rng.shuffle(cards)
        self.cards = cards
        self.pos = 0

    def draw(self):
        if self.pos > len(self.cards) - 40:
            self.reshuffle()
        c = self.cards[self.pos]
        self.pos += 1
        return c


def bj_decide(cards, dealer_up, can_double):
    """Temel stratejiye yaklasik karar: 'S' dur, 'H' cek, 'D' iki kat."""
    total, soft = bj_hand_value(cards)
    if soft:
        if total >= 19:
            return "S"
        if total == 18:
            if 3 <= dealer_up <= 6:
                return "D" if can_double else "H"
            if dealer_up in (2, 7, 8):
                return "S"
            return "H"
        if total in (13, 14, 15):
            return "D" if (can_double and dealer_up in (5, 6)) else "H"
        if total in (16, 17):
            return "D" if (can_double and dealer_up in (4, 5, 6)) else "H"
        return "H"  # soft 12-17 kapsami
    if total >= 17:
        return "S"
    if total >= 13:
        return "S" if 2 <= dealer_up <= 6 else "H"
    if total == 12:
        return "S" if 4 <= dealer_up <= 6 else "H"
    if total == 11:
        return "D" if can_double else "H"
    if total == 10:
        return "D" if (can_double and dealer_up <= 9) else "H"
    if total == 9:
        return "D" if (can_double and 3 <= dealer_up <= 6) else "H"
    return "H"


def run_blackjack(rng, hands, bj_profit):
    shoe = Shoe(rng)
    total_profit = 0.0
    for _ in range(hands):
        player = [shoe.draw(), shoe.draw()]
        dealer = [shoe.draw(), shoe.draw()]
        dealer_up = dealer[0]
        p_total, _ = bj_hand_value(player)
        d_total, _ = bj_hand_value(dealer)
        player_bj = p_total == 21 and len(player) == 2
        dealer_bj = d_total == 21 and len(dealer) == 2
        if player_bj and dealer_bj:
            continue
        if player_bj:
            total_profit += bj_profit
            continue
        if dealer_bj:
            total_profit -= 1.0
            continue
        bet = 1.0
        can_double = True
        while True:
            action = bj_decide(player, dealer_up, can_double)
            if action == "D":
                bet = 2.0
                player.append(shoe.draw())
                break
            if action == "H":
                player.append(shoe.draw())
                can_double = False
                p_total, _ = bj_hand_value(player)
                if p_total >= 21:
                    break
                continue
            break  # S
        p_total, _ = bj_hand_value(player)
        if p_total > 21:
            total_profit -= bet
            continue
        # Dealer soft 17'de durur
        while True:
            d_total, _ = bj_hand_value(dealer)
            if d_total < 17:
                dealer.append(shoe.draw())
            else:
                break
        d_total, _ = bj_hand_value(dealer)
        if d_total > 21 or p_total > d_total:
            total_profit += bet
        elif p_total < d_total:
            total_profit -= bet
    # Toplam donus = koyulan ana bahis + profit (100 basina)
    return 1.0 + total_profit / hands


# ------------------------------------------------------------- video poker
CARD_RANK = [(c % 13) + 2 for c in range(52)]  # 2..14 (11 J, 12 Q,13 K,14 A)
CARD_SUIT = [c // 13 for c in range(52)]
VP_BASE_TABLE = dict(royal=800, straightFlush=50, fourKind=25, straight=4,
                     threeKind=3, twoPair=2, jacksOrBetter=1)
VP_TABLES = {
    "9/6": dict(VP_BASE_TABLE, fullHouse=9, flush=6),
    "8/5": dict(VP_BASE_TABLE, fullHouse=8, flush=5),
    "6/5": dict(VP_BASE_TABLE, fullHouse=6, flush=5),
}
# Bilinen optimal strateji RTP'lari (royal 4000 ile). Bizim olcum 800'luk
# royal tablosuyladir; fark = 3200 * P(royal) ~= %0,493.
VP_REFERENCE_RTP_4000 = {"9/6": 0.9954, "8/5": 0.9729, "6/5": 0.9500}
VP_ROYAL_800_ADJUSTMENT = 3200.0 / 649740.0  # ~= 0.00493


def vp_evaluate(cards):
    ranks = sorted(CARD_RANK[c] for c in cards)
    suits = [CARD_SUIT[c] for c in cards]
    flush = suits[0] == suits[1] == suits[2] == suits[3] == suits[4]
    freq = {}
    for r in ranks:
        freq[r] = freq.get(r, 0) + 1
    counts = sorted(freq.values(), reverse=True)
    distinct = len(freq)
    straight = False
    if distinct == 5:
        if ranks[-1] - ranks[0] == 4:
            straight = True
        elif ranks == [2, 3, 4, 5, 14]:
            straight = True
    if flush and straight and ranks[0] == 10:
        return "royal"
    if flush and straight:
        return "straightFlush"
    if counts[0] == 4:
        return "fourKind"
    if counts == [3, 2]:
        return "fullHouse"
    if flush:
        return "flush"
    if straight:
        return "straight"
    if counts[0] == 3:
        return "threeKind"
    if counts[:2] == [2, 2]:
        return "twoPair"
    if counts[0] == 2:
        pair_rank = [r for r, n in freq.items() if n == 2][0]
        if pair_rank >= 11:
            return "jacksOrBetter"
    return "none"


def vp_category_payoff(category, table):
    if category == "none":
        return 0
    return table[category]


def _vp_four_to_royal(hand):
    for suit in range(4):
        suited = [c for c in hand if CARD_SUIT[c] == suit and CARD_RANK[c] >= 10]
        if len(suited) == 4:
            return suited
    return None


def _vp_three_to_royal(hand):
    for suit in range(4):
        suited = [c for c in hand if CARD_SUIT[c] == suit and CARD_RANK[c] >= 10]
        if len(suited) == 3:
            return suited
    return None


def _vp_suited_subset(hand, want):
    """Ayni renkten `want` kartlik ardisik (acik uclu olabilir) grup."""
    for suit in range(4):
        cards = [c for c in hand if CARD_SUIT[c] == suit]
        ranks = sorted(set(CARD_RANK[c] for c in cards))
        if len(ranks) < want:
            continue
        # want ardisik siradaki en uzun kosu
        best = []
        run = [ranks[0]]
        for r in ranks[1:]:
            if r == run[-1] + 1:
                run.append(r)
            else:
                run = [r]
            if len(run) > len(best):
                best = run[:]
        if len(best) >= want:
            chosen = []
            for c in cards:
                if CARD_RANK[c] in best[:want]:
                    chosen.append(c)
                    if len(chosen) == want:
                        break
            return chosen
    return None


def vp_decide_hold(hand):
    """Oncelik sirali, optimuma yaklasik JoB stratejisi (tutar listesi)."""
    cat = vp_evaluate(hand)
    if cat in ("royal", "straightFlush", "fourKind"):
        return hand[:]
    royal4 = _vp_four_to_royal(hand)
    if royal4 is not None:
        return royal4
    freq = {}
    for c in hand:
        r = CARD_RANK[c]
        freq[r] = freq.get(r, 0) + 1
    trips = [r for r, n in freq.items() if n == 3]
    if trips and trips[0] == 14:
        return [c for c in hand if CARD_RANK[c] == 14]
    if cat in ("fullHouse", "flush", "straight"):
        return hand[:]
    sf4 = _vp_suited_subset(hand, 4)
    if sf4 is not None:
        # Acik uclu ya da yuksek kartli 4'lu SF cekilisi
        ranks4 = sorted(CARD_RANK[c] for c in sf4)
        if ranks4[-1] - ranks4[0] <= 4:
            return sf4
    royal3 = _vp_three_to_royal(hand)
    if royal3 is not None:
        return royal3
    if trips:
        tr = trips[0]
        return [c for c in hand if CARD_RANK[c] == tr]
    four_flush = None
    for suit in range(4):
        suited = [c for c in hand if CARD_SUIT[c] == suit]
        if len(suited) == 4:
            four_flush = suited
            break
    if four_flush is not None:
        pair_high = [r for r, n in freq.items() if n == 2 and r >= 11]
        if not pair_high:
            return four_flush
    pairs = [r for r, n in freq.items() if n == 2]
    if len(pairs) == 2:
        return [c for c in hand if CARD_RANK[c] in pairs]
    high_pairs = [r for r in pairs if r >= 11]
    if high_pairs:
        return [c for c in hand if CARD_RANK[c] == high_pairs[0]]
    sf3 = _vp_suited_subset(hand, 3)
    if sf3 is not None:
        ranks3 = sorted(CARD_RANK[c] for c in sf3)
        if max(CARD_RANK[c] for c in sf3) >= 11:
            return sf3
    # 4'e acik sira cekilisi: ardisik 4 ranktan birer kart tut
    present = sorted(freq.keys())
    for start_rank in present:
        run_ranks = [start_rank, start_rank + 1, start_rank + 2, start_rank + 3]
        if all(r in freq for r in run_ranks):
            chosen = []
            for r in run_ranks:
                for c in hand:
                    if CARD_RANK[c] == r:
                        chosen.append(c)
                        break
            return chosen
    if pairs:
        return [c for c in hand if CARD_RANK[c] == pairs[0]]
    if sf3 is not None:
        return sf3
    high = [c for c in hand if CARD_RANK[c] >= 11]
    if high:
        return high
    return []


def run_video_poker(rng, hands, table_key):
    table = VP_TABLES[table_key]
    deck = list(range(52))
    sample = rng.sample
    total = 0
    for _ in range(hands):
        hand = sample(deck, 5)
        hold = vp_decide_hold(hand)
        need = 5 - len(hold)
        if need:
            remaining = [c for c in deck if c not in hand]
            drawn = sample(remaining, need)
            final = hold + drawn
        else:
            final = hand
        cat = vp_evaluate(final)
        total += table.get(cat, 0)
    return total / hands


# ------------------------------------------------------------------- main
def fmt_pct(x):
    return "%.2f%%" % (x * 100.0)


def main():
    parser = argparse.ArgumentParser(description="House Edge mini oyun Monte Carlo")
    parser.add_argument("--seed", type=int, default=20261214)
    parser.add_argument("--rounds", type=int, default=1000000)
    parser.add_argument("--hands", type=int, default=200000)
    parser.add_argument("--games", type=str, default="all")
    parser.add_argument("--quick", action="store_true")
    args = parser.parse_args()

    rounds = 20000 if args.quick else args.rounds
    hands = 20000 if args.quick else args.hands
    wanted = args.games.split(",") if args.games != "all" else None

    def wanted_game(name):
        return wanted is None or name in wanted

    start = time.time()
    print("House Edge mini oyun Monte Carlo")
    print("seed=%d  tur=%d  el=%d" % (args.seed, rounds, hands))
    print("-" * 72)
    results = []

    if wanted_game("slot"):
        for preset, weights in SLOT_WEIGHT_PRESETS.items():
            theo = slot_theoretical_rtp(weights)
            contrib = ", ".join(
                "%s:%.3f" % (s, (w / 100.0) ** 3 * p)
                for s, w, p in zip(SLOT_SYMBOLS, weights, SLOT_PAYOUTS))
            print("slot preset %d agirlik=%s teorik RTP=%s"
                  % (preset, weights, fmt_pct(theo)))
            print("  katki (kesir): " + contrib)
        rng = random.Random(args.seed)
        t0 = time.time()
        measured = run_slot(rng, rounds)
        theo = slot_theoretical_rtp(SLOT_WEIGHT_PRESETS[SLOT_DEFAULT_PRESET])
        results.append(("slot (RTP90 preset)", theo, measured))
        print("slot olculen RTP=%s (teorik %s) [%.1fs]"
              % (fmt_pct(measured), fmt_pct(theo), time.time() - t0))

    if wanted_game("wheel"):
        for preset, slices in WHEEL_PRESETS.items():
            print("cark preset %d teorik RTP=%s dilimler=%s"
                  % (preset, fmt_pct(wheel_theoretical_rtp(slices)), slices))
        rng = random.Random(args.seed)
        t0 = time.time()
        measured = run_wheel(rng, rounds)
        theo = wheel_theoretical_rtp(WHEEL_PRESETS[WHEEL_DEFAULT_PRESET])
        results.append(("carkifelek (RTP90 preset)", theo, measured))
        print("carkifelek olculen RTP=%s (teorik %s) [%.1fs]"
              % (fmt_pct(measured), fmt_pct(theo), time.time() - t0))

    if wanted_game("crash"):
        print("crash: R=%.2f  P(crash>=x)=R/x  hedef cikis %.1fx  cap %.0fx"
              % (CRASH_RTP_DEFAULT, CRASH_CASHOUT_TARGET, CRASH_CAP))
        for x in (1.5, 2.0, 3.0, 5.0, 10.0):
            print("  P(crash >= %.1f) teorik = %.4f" % (x, CRASH_RTP_DEFAULT / x))
        rng = random.Random(args.seed)
        t0 = time.time()
        measured, p10 = run_crash(rng, rounds)
        results.append(("crash (cikis 2.00x)", CRASH_RTP_DEFAULT, measured))
        print("crash olculen RTP=%s (teorik %s)  P(>=10) olculen %.4f "
              "teorik %.4f [%.1fs]"
              % (fmt_pct(measured), fmt_pct(CRASH_RTP_DEFAULT), p10,
                 CRASH_RTP_DEFAULT / 10.0, time.time() - t0))

    if wanted_game("mines"):
        print("mines carpan tablosu (RTP %.0f carpaniyla):"
              % (MINES_RTP_DEFAULT * 100))
        for m in (3, 5, 10):
            row = []
            for k in (1, 3, 5, 8, 10):
                row.append("k=%d:%.2f" % (k, mines_applied_multiplier(m, k)))
            print("  mayin=%d  %s" % (m, "  ".join(row)))
        rng = random.Random(args.seed)
        t0 = time.time()
        measured = run_mines(rng, rounds)
        results.append(("mines (5 mayin, k=5 cikis)", MINES_RTP_DEFAULT, measured))
        print("mines olculen RTP=%s (teorik %s) [%.1fs]"
              % (fmt_pct(measured), fmt_pct(MINES_RTP_DEFAULT), time.time() - t0))

    if wanted_game("roulette"):
        rng = random.Random(args.seed)
        t0 = time.time()
        m_eu = run_roulette(rng, rounds, 37)
        results.append(("rulet Avrupa (kirmizi)", 36.0 / 37.0, m_eu))
        print("rulet Avrupa olculen RTP=%s (teorik %.2f%%) [%.1fs]"
              % (fmt_pct(m_eu), 36.0 / 37.0 * 100, time.time() - t0))
        rng = random.Random(args.seed)
        t0 = time.time()
        m_us = run_roulette(rng, rounds, 38)
        results.append(("rulet Amerikan (kirmizi)", 36.0 / 38.0, m_us))
        print("rulet Amerikan olculen RTP=%s (teorik %.2f%%) [%.1fs]"
              % (fmt_pct(m_us), 36.0 / 38.0 * 100, time.time() - t0))

    if wanted_game("hilo"):
        print("Hi-Lo ornek carpalar (acik kart: kural evde / iade):")
        for rank in (1, 3, 7, 10, 13):
            print("  acik=%2d  ev kazanir: %.2f   iade: %.2f"
                  % (rank, hilo_payout(rank, "house"), hilo_payout(rank, "push")))
        for rule, label in (("house", "esitlikte ev kazanir"), ("push", "esitlikte iade")):
            rng = random.Random(args.seed)
            t0 = time.time()
            measured = run_hilo(rng, rounds, rule)
            theo = hilo_theoretical_rtp(rule)
            results.append(("Hi-Lo (%s)" % label, theo, measured))
            print("Hi-Lo %-18s olculen RTP=%s (teorik yuvarlatmis carpalarla %s) [%.1fs]"
                  % (label, fmt_pct(measured), fmt_pct(theo), time.time() - t0))

    if wanted_game("craps"):
        rng = random.Random(args.seed)
        t0 = time.time()
        rtp_h, rtp_half, p7 = run_street_craps(rng, rounds)
        results.append(("sokak barbutu (7'de ev)", 30.0 / 36.0, rtp_h))
        results.append(("sokak barbutu (7'de yari iade)", 33.0 / 36.0, rtp_half))
        print("sokak barbutu olculen: ev RTP=%s (teorik 83.33%%), "
              "yari iade RTP=%s (teorik 91.67%%), P(7)=%.4f (teorik 0.1667) [%.1fs]"
              % (fmt_pct(rtp_h), fmt_pct(rtp_half), p7, time.time() - t0))

    if wanted_game("blackjack"):
        for label, payoff in (("3:2", 1.5), ("6:5", 1.2)):
            rng = random.Random(args.seed)
            t0 = time.time()
            measured = run_blackjack(rng, hands, payoff)
            ref = 0.994 if payoff == 1.5 else 0.980
            results.append(("blackjack %s (no-split/no-surrender)" % label,
                              ref, measured))
            print("blackjack %s olculen RTP=%s (basvuru yaklasik %s) [%.1fs]"
                  % (label, fmt_pct(measured), fmt_pct(ref), time.time() - t0))

    if wanted_game("videopoker"):
        print("video poker odeme tablolari (royal=800, max bahis bonusu yok):")
        for key, table in VP_TABLES.items():
            ref800 = VP_REFERENCE_RTP_4000[key] - VP_ROYAL_800_ADJUSTMENT
            print("  %s: %s  basvuru RTP(800 royal) ~%s"
                  % (key, table, fmt_pct(ref800)))
        for key in ("9/6", "8/5", "6/5"):
            rng = random.Random(args.seed)
            t0 = time.time()
            measured = run_video_poker(rng, hands, key)
            ref800 = VP_REFERENCE_RTP_4000[key] - VP_ROYAL_800_ADJUSTMENT
            results.append(("video poker %s (800 royal)" % key, ref800, measured))
            print("video poker %s olculen RTP=%s (basvuru %s) [%.1fs]"
                  % (key, fmt_pct(measured), fmt_pct(ref800), time.time() - t0))

    print("-" * 72)
    print("OZET TABLO (teorik/basvuru vs olculen)")
    print("%-42s %10s %10s %10s" % ("Oyun", "Hedef RTP", "Olculen", "Fark (pp)"))
    for name, theo, measured in results:
        print("%-42s %10s %10s %+10.2f"
              % (name, fmt_pct(theo), fmt_pct(measured), (measured - theo) * 100))
    print("toplam sure: %.1fs" % (time.time() - start))


if __name__ == "__main__":
    main()
