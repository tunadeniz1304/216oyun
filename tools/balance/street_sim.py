# -*- coding: utf-8 -*-
"""House Edge sokak fazi simulasyonu (D-28): durust ve hileli profiller.

Iki profil de $200 kasayla baslar; olcu, $500 sehir haritasi esigine
kac gecede ulasildigidir (60 gece ufku). Unity oturumlarinin gercek
odemelerini modeller:

- Hi-Lo (sokak varyanti, esitlikte ev): acik kart desteden, kalan
  karttan cogunluk yonu tahmin edilir. BAL18-01: en fazla
  --hilo-steps (varsayilan 2) adim oynanir ve 2. dogru tahminde zorunlu
  Cash Out yapilir; adim kenari 1 - sqrt(1,05) (iki adimda RTP %105).
- Barbut (sokak): alt/ust 7 tahmini, kazanan 2,00x; yedi gelirse bahis
  streetCrapsSevenRefundFraction kadar iade edilir.
- Uc kagit: dogru kupa streetShellPayoutMultiplier oder (3,15x).
- Yuksek kart: oyuncu karti 2..14, cekilis 2..14 (beraberlik bahsi
  iade eder); cogunluk yonu, odeme (1 - kenar - 1/13) / pKazanma.

Bahis tavani canli oyundaki gibidir: kasanin streetBetFractionOfBankroll
kati (en az min bahis tabani kasaya uygunsa), Sogukkanlilik basina
$50 (profilde Cool=2), streetBetMax. Gece: streetHandsPerNight toplam
el, oyun basina 4 el (StreetGameRules.MaxHandsPerGamePerNight).

Durust profil (D-28 hedefin olculdugu oyuncu): hile yok; her gece el
tavaninin tamami oynanir, oyun sirasi teorik RTP'ye gore (Hi-Lo ->
Uc kagit -> Yuksek kart -> Barbut; esitlikte bu sira); bahis kasanin
%5'i (en az $10). BAL18-03: Necmi'nin ufak isleri kademelidir
(el basina $5; streetNightStipendCash tavanina streetNightStipendMinHands
elde ulasilir; 4 el=$20, 6 el=$30).

Hileli profil: her elde hile denenir; refleks basarisi %55 (D-27
simulasyon varsayimi, acemi oyuncu). Basarili refleks eli garanti
kazandirir (barbut 2,00x, uc kagit 3,15x, Hi-Lo/Yuksek kart cogunluk
carpani); basarisiz refleksde el durust oynanir. Yakalanma riski her
denemede BALANCE Bolum 3 + BAL18-04 formuluyledir (taban x odemeOlcegi
(Shell x1,2875) x (1 + bahis/250) x kalite x 1,15 beceri1; basarili =
Good x1,15, basarisiz = Poor x2,2 + 0,06). Yakalaninca ceza = O GECENIN
TUM sokak kazancinin iadesi + bahsin %25'i ve nokta o gece kapanir.
Bahis tavanin tamami. Sira: Uc kagit -> Barbut -> Hi-Lo -> Yuksek kart
(garanti kazanc buyuklugune gore).

Iflas olcutu: $500'e ulasmadan once kasa gece sonunda (odemeden sonra)
min bahsin ($10) altina duserse kosu "iflas (IOU tetiklenir)" sayilir
ve durdurulur; sonraki IOU toparlanmasi sayilmaz.

Calistirma:
    python tools/balance/street_sim.py                 (1000 kosu, iki profil)
    python tools/balance/street_sim.py --runs 200 --seed 7
    python tools/balance/street_sim.py --stipend 0 --hilo-edge 0.05   (D-27 oncesi taban)
"""
import argparse
import math
import random

import balance_config as cfg


def round_gross(value):
    return int(math.floor(value + 0.5)) if value > 0 else 0


def game_cap(cash, p):
    """StreetNightFlow.GetMaxBet (profil Cool degeri ile)."""
    cap = p["bet_per_cool"] * max(1, min(5, p["cool"]))
    bankroll_cap = int(math.floor(max(0, cash) * p["bet_fraction"]))
    if cash >= p["bet_min"] and bankroll_cap < p["bet_min"]:
        bankroll_cap = p["bet_min"]
    cap = min(cap, bankroll_cap, p["bet_max"])
    return max(0, cap)


def place_bet(cash, p, fraction):
    cap = game_cap(cash, p)
    bet = int(math.floor(cash * fraction))
    bet = max(bet, p["bet_min"]) if cash >= p["bet_min"] else bet
    return min(bet, cap, int(cash))


def hilo_open(rng):
    rank = rng.randint(1, 13)
    higher = (13 - rank) * 4
    lower = (rank - 1) * 4
    p_major = max(higher, lower) / 51.0
    return max(higher, lower), lower, p_major


def make_deck(rng):
    deck = []
    for rank in range(1, 14):
        deck.extend([rank, rank, rank, rank])
    rng.shuffle(deck)
    return deck


def hilo_honest_net(rng, bet, edge, steps=2):
    """Sokak Hi-Lo (cogunluk yonu); en fazla `steps` dogru tahmin (BAL18-01)."""
    if steps <= 1:
        win_slots, _lose_slots, p_major = hilo_open(rng)
        if rng.randrange(51) < win_slots:
            return round_gross(bet * (1.0 - edge) / p_major) - bet
        return -bet  # yanlis yon veya esitlik (ev kazanir)
    deck = make_deck(rng)
    current = deck.pop()
    multiplier = 1.0
    for _ in range(steps):
        higher = sum(1 for c in deck if c > current)
        lower = sum(1 for c in deck if c < current)
        total = len(deck)
        if total == 0 or (higher == 0 and lower == 0):
            break
        go_high = higher >= lower
        p_major = (higher if go_high else lower) / total
        if p_major <= 0:
            return -bet
        nxt = deck.pop()
        if nxt == current:
            return -bet  # esitlikte ev kazanir
        if (nxt > current) if go_high else (nxt < current):
            multiplier *= (1.0 - edge) / p_major
            current = nxt
        else:
            return -bet
    return round_gross(bet * multiplier) - bet


def hilo_rigged_net(rng, bet, edge):
    # Hile tek cekilisi kilitler; oyuncu ilk dogru tahminden sonra nakde cevirir.
    _win, _lose, p_major = hilo_open(rng)
    return round_gross(bet * (1.0 - edge) / p_major) - bet


def craps_honest_net(rng, bet, p):
    total = rng.randint(1, 6) + rng.randint(1, 6)
    if total < 7:
        return round_gross(bet * p["craps_win_mult"]) - bet
    if total == 7:
        return round_gross(bet * p["craps_seven_refund"]) - bet
    return -bet


def shell_net(rng, bet, p, rigged=False):
    if rigged or rng.randrange(3) == 0:
        return round_gross(bet * p["shell_mult"]) - bet
    return -bet


def highcard_honest_net(rng, bet, edge):
    rank = rng.randint(2, 14)
    if (14 - rank) >= (rank - 2):
        p_win = (14 - rank) / 13.0
        guess_high = True
    else:
        p_win = (rank - 2) / 13.0
        guess_high = False
    drawn = rng.randint(2, 14)
    if drawn == rank:
        return 0
    won = drawn > rank if guess_high else drawn < rank
    if not won:
        return -bet
    mult = max(0.0, (1.0 - edge - 1.0 / 13.0) / p_win)
    return round_gross(bet * mult) - bet


def highcard_rigged_net(rng, bet, edge):
    rank = rng.randint(2, 14)
    p_win = max(14 - rank, rank - 2) / 13.0
    mult = max(0.0, (1.0 - edge - 1.0 / 13.0) / p_win)
    return round_gross(bet * mult) - bet


def honest_net(rng, game, bet, p):
    if game == "hilo":
        return hilo_honest_net(rng, bet, p["hilo_edge"], p["hilo_steps"])
    if game == "craps":
        return craps_honest_net(rng, bet, p)
    if game == "shell":
        return shell_net(rng, bet, p)
    return highcard_honest_net(rng, bet, p["highcard_edge"])


def rigged_net(rng, game, bet, p):
    if game == "hilo":
        return hilo_rigged_net(rng, bet, p["hilo_edge"])
    if game == "craps":
        return round_gross(bet * p["craps_win_mult"]) - bet
    if game == "shell":
        return shell_net(rng, bet, p, rigged=True)
    return highcard_rigged_net(rng, bet, p["highcard_edge"])


def theoretical_rtps(p):
    return {
        "hilo": 1.0 - p["hilo_edge"],
        "craps": (15.0 / 36.0) * p["craps_win_mult"] + (6.0 / 36.0) * p["craps_seven_refund"],
        "shell": p["shell_mult"] / 3.0,
        "highcard": 1.0 - p["highcard_edge"],
    }


def catch_risk(game, bet, reflex_ok):
    base = p_catch_base(game)
    quality = 1.15 if reflex_ok else 2.2
    payout_scale = cfg.streetCatchShellPayoutScale if game == "shell" else 1.0
    risk = base * payout_scale * (1.0 + bet / 250.0) * quality * 1.15  # beceri 1 katsayisi
    if not reflex_ok:
        risk += 0.06
    return max(0.01, min(0.85, risk))


def necmi_stipend(hands, p):
    """BAL18-03: el basina $5, 6 elde tavan (StreetGameRules.CalculateNecmiOddJobCash)."""
    if hands <= 0 or p["stipend"] <= 0:
        return 0
    capped = min(hands, p["stipend_min_hands"])
    return min(p["stipend"], p["stipend"] * capped // p["stipend_min_hands"])


def p_catch_base(game):
    return {
        "hilo": cfg.streetCheatCatchChanceByGame["hiLo"],
        "craps": cfg.streetCheatCatchChanceByGame["streetCraps"],
        "shell": cfg.streetCheatCatchChanceByGame["threeCard"],
        "highcard": cfg.streetCheatCatchChanceByGame["highCardFlip"],
    }[game]


def run_honest(rng, p, order):
    cash = float(cfg.startingCash)
    for night in range(1, 61):
        hands = 0
        for game in order:
            for _ in range(cfg.streetMaxHandsPerGame):
                if hands >= p["hands_per_night"] or cash < p["bet_min"]:
                    break
                bet = place_bet(cash, p, p["honest_bet_fraction"])
                if bet < p["bet_min"]:
                    break
                cash += honest_net(rng, game, bet, p)
                hands += 1
                if cash >= p["target"]:
                    return night, False
            if hands >= p["hands_per_night"]:
                break
        pay = necmi_stipend(hands, p)
        if pay > 0:
            cash += pay
            if cash >= p["target"]:
                return night, False
        if cash < p["bet_min"]:
            return None, True
    return None, False


def run_cheater(rng, p, order):
    cash = float(cfg.startingCash)
    for night in range(1, 61):
        hands = 0
        net_by_game = {game: 0 for game in order}
        for game in order:
            for _ in range(cfg.streetMaxHandsPerGame):
                if hands >= p["hands_per_night"] or cash < p["bet_min"]:
                    break
                bet = place_bet(cash, p, p["bet_fraction"])
                if bet < p["bet_min"]:
                    break
                reflex_ok = rng.random() < p["reflex_success"]
                risk = catch_risk(game, bet, reflex_ok)
                if rng.random() < risk:
                    # BAL18-04: ceza o gecenin tum sokak netini kapsar.
                    won_tonight = sum(max(0, v) for v in net_by_game.values())
                    penalty = won_tonight + round_gross(bet * cfg.streetCatchPenaltyStakeFraction)
                    cash -= penalty
                    for key in net_by_game:
                        net_by_game[key] = 0
                    break  # nokta bu gece kapanir
                net = rigged_net(rng, game, bet, p) if reflex_ok else honest_net(rng, game, bet, p)
                cash += net
                net_by_game[game] += net
                hands += 1
                if cash >= p["target"]:
                    return night, False
            if hands >= p["hands_per_night"]:
                break
        pay = necmi_stipend(hands, p)
        if pay > 0:
            cash += pay
            if cash >= p["target"]:
                return night, False
        if cash < p["bet_min"]:
            return None, True
    return None, False


def percentile(sorted_values, q):
    if not sorted_values:
        return None
    idx = int(round(q * (len(sorted_values) - 1)))
    return sorted_values[max(0, min(idx, len(sorted_values) - 1))]


def summarize(label, nights, ruins, runs):
    reached = sorted(nights)
    by13 = 100.0 * sum(1 for n in reached if n <= 13) / runs
    if reached:
        print("%s: ulasma %d/%d (%%%.1f)  medyan %s  p90 %s  13. geceye kadar %%%.1f  iflas %%%.1f"
              % (label, len(reached), runs, 100.0 * len(reached) / runs,
                 percentile(reached, 0.5), percentile(reached, 0.9), by13,
                 100.0 * ruins / runs))
    else:
        print("%s: ulasma 0/%d  iflas %%%.1f" % (label, runs, 100.0 * ruins / runs))


def evaluate(runner, order, p, runs, seed):
    nights = []
    ruins = 0
    for i in range(runs):
        rng = random.Random(seed + i)
        night, ruined = runner(rng, p, order)
        if night is not None:
            nights.append(night)
        elif ruined:
            ruins += 1
    return nights, ruins


def main():
    parser = argparse.ArgumentParser(description="House Edge sokak fazi simulasyonu (D-28)")
    parser.add_argument("--runs", type=int, default=1000)
    parser.add_argument("--seed", type=int, default=20261214)
    parser.add_argument("--cool", type=int, default=2)
    parser.add_argument("--honest-bet-fraction", type=float, default=0.05)
    parser.add_argument("--bet-fraction", type=float, default=None, help="varsayilan cfg.streetBetFractionOfBankroll")
    parser.add_argument("--hands", type=int, default=None)
    parser.add_argument("--stipend", type=int, default=None)
    parser.add_argument("--hilo-steps", type=int, default=2,
                        help="sokak Hi-Lo adim tavani (BAL18-01: 2)")
    parser.add_argument("--hilo-edge", type=float, default=None)
    parser.add_argument("--highcard-edge", type=float, default=None)
    parser.add_argument("--shell-mult", type=float, default=None)
    parser.add_argument("--craps-seven-refund", type=float, default=None)
    args = parser.parse_args()

    p = {
        "bet_fraction": cfg.streetBetFractionOfBankroll if args.bet_fraction is None else args.bet_fraction,
        "honest_bet_fraction": args.honest_bet_fraction,
        "bet_min": cfg.streetBetMin,
        "bet_max": cfg.streetBetMax,
        "bet_per_cool": cfg.streetBetPerCoolPoint,
        "cool": args.cool,
        "hands_per_night": cfg.streetHandsPerNight if args.hands is None else args.hands,
        "hilo_edge": cfg.streetHiLoHouseEdge if args.hilo_edge is None else args.hilo_edge,
        "hilo_steps": max(1, args.hilo_steps),
        "highcard_edge": cfg.streetHighCardHouseEdge if args.highcard_edge is None else args.highcard_edge,
        "shell_mult": cfg.streetShellPayoutMultiplier if args.shell_mult is None else args.shell_mult,
        "craps_win_mult": 2.0,
        "craps_seven_refund": cfg.streetCrapsSevenRefundFraction if args.craps_seven_refund is None else args.craps_seven_refund,
        "stipend": cfg.streetNightStipendCash if args.stipend is None else args.stipend,
        "stipend_min_hands": cfg.streetNightStipendMinHands,
        "reflex_success": 0.55,
        "target": cfg.cityMapUnlockCash,
    }
    rtps = theoretical_rtps(p)
    honest_order = sorted(rtps, key=lambda g: -rtps[g])
    rigged = {"shell": p["shell_mult"] - 1.0, "craps": p["craps_win_mult"] - 1.0,
              "hilo": 0.7, "highcard": 0.6}
    cheat_order = sorted(rigged, key=lambda g: -rigged[g])

    print("Sokak simulasyonu: %d kosu, seed=%d, Cool=%d, hedef $%d"
          % (args.runs, args.seed, p["cool"], p["target"]))
    print("RTP: Hi-Lo %%%.1f · Uc kagit %%%.1f · Yuksek kart %%%.1f · Barbut %%%.1f"
          % (rtps["hilo"] * 100, rtps["shell"] * 100, rtps["highcard"] * 100, rtps["craps"] * 100))
    print("Bahis tavani kasanin %%%.0f'i; durust profil kasanin %%%.0f'i ile oynar; gece %d el; HiLo adim %d; Necmi isi $%d tavan (>=%d el, el basi $5)"
          % (p["bet_fraction"] * 100, p["honest_bet_fraction"] * 100, p["hands_per_night"],
             p["hilo_steps"], p["stipend"], p["stipend_min_hands"]))
    print("-" * 72)
    nights, ruins = evaluate(run_honest, honest_order, p, args.runs, args.seed)
    summarize("Durust   ", nights, ruins, args.runs)
    nights, ruins = evaluate(run_cheater, cheat_order, p, args.runs, args.seed)
    summarize("Hileli   ", nights, ruins, args.runs)


if __name__ == "__main__":
    main()
