# -*- coding: utf-8 -*-
"""House Edge 60 gecelik tempo simulasyonu.

Akis (D-29 / D-30): oyuncu $3.000 ile sehir haritasindan baslar, 1. geceden once
Liman'i ($1.500) ve tek Hi-Lo masasini ($400) alir. Oda temiz gelir (ek bedel yok).
1. basamakta yalniz Hi-Lo ve barbut alinabilir (esyalarin minTier degeri).

Varsayilan oyuncu stratejisi:
- Ilk iki gece yalniz acilis masasi calisir; genisleme alimlari 3. geceden baslar.
- 1. basamakta once barbut icin birikir, sonra boya ve yeni masalar alir; her alimdan
  sonra gecelik sabit giderin %75'i kadar yedek kalir.
- Isi 70'i bulunca onleyici ruzvet oder; tasinma esigini astigi ilk gecede tasinir.
  2->3 tasinmasinda mudur atayip eski mekani elde tutar.

Calistirma:
    python -I tools/balance/night_sim.py             (200 kosu + ilk kosu izi)
    python -I tools/balance/night_sim.py --runs 200 --seed 7
    python -I tools/balance/night_sim.py --runs 200 --seed 7 --apprentice-salary 25

D-30 B: ilk masanin krupiyesi ucretsiz ciraktir (Yetenek 1, maas --apprentice-salary;
varsayilan cfg.apprenticeSalary). Bir esyanin "alindigi gece", ilk calistigi gecedir
(alim o gecenin plan fazinda yapilir).
"""
import argparse
import math
import os
import random
import sys

# python -I (isolated) betik klasorunu sys.path'e eklemez; balance_config yanindadir.
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import balance_config as cfg  # noqa: E402


def clamp(x, lo, hi):
    return lo if x < lo else hi if x > hi else x


# Tasinma birikimi: esige en fazla bu kadar kala yeni alim durur. Esik kuculurse
# pencere esigin yarisini gecmez; yoksa ucuz bir 2. basamak alimlari bastan kilitlerdi.
SAVING_WINDOW_CASH = 2500.0
SAVING_WINDOW_MAX_FRACTION = 0.5
EARLY_NIGHTS = 3  # M05 kabulu: ilk 3 gecede iflas ve tikanma yok
GAME_NAMES = {"hiLoTable": "Hi-Lo", "streetCrapsTable": "barbut"}


def tier_games(tier):
    """Bu basamakta alinabilen oyunlar (kapasitesi olan esyalar)."""
    return [key for key, spec in cfg.ITEMS.items()
            if spec["capacity"] > 0 and spec["minTier"] <= tier]


class VenueNightRun:
    def __init__(self, rng, apprentice_salary=None):
        self.rng = rng
        self.apprentice_salary = (cfg.apprenticeSalary if apprentice_salary is None
                                  else apprentice_salary)
        self.first_night_net = None  # 1. gecenin net kari (D-03 kontrolu)
        self.cash_after_venue = None
        self.cash = float(cfg.startingCash)
        self.reputation = float(cfg.startingReputation)
        self.heat = float(cfg.startingHeat)
        self.trust = float(cfg.startingCustomerTrust)
        self.credit_score = int(cfg.startingCreditScore)
        self.tier = 1
        self.items = []          # dict: key, durability, dealerSkill, dealerSalary
        self.rooms = set()
        self.renovations = set()
        self.staff = []          # dict: role, skill, salary
        self.passive_venues = []
        self.loans = []
        self.game_over_reason = None
        self.game_over_night = None
        self.milestones = {}
        self.min_cash_before_loan = self.cash
        self.loans_taken = 0
        self.last7_gross = []    # pasif mekan hesabina taban icin
        self.history = []
        self.venue_nights_played = 0

    # ---------------------------------------------------------- yardimcilar
    def item_count(self, key):
        return sum(1 for it in self.items if it["key"] == key)

    def staff_count(self, role):
        return sum(1 for s in self.staff if s["role"] == role)

    def staff_skill(self, role):
        for s in self.staff:
            if s["role"] == role:
                return s["skill"]
        return 0

    def room_rent(self):
        total = 0
        for key in self.rooms:
            if key == "facade":
                continue  # temel cephe kirasi taban kiraya dahildir (ornek gece)
            room = cfg.ROOMS[key]
            if "rentIncreasePerNightByTier" in room:
                total += room["rentIncreasePerNightByTier"][self.tier]
            else:
                total += room.get("rentIncreasePerNight", 0)
        return total

    def nightly_fixed_costs(self):
        rent = cfg.venueBaseRentPerNight[self.tier] + self.room_rent()
        salaries = sum(s["salary"] for s in self.staff)
        salaries += sum(it.get("dealerSalary", 0) for it in self.items)
        operating = sum(cfg.ITEMS[it["key"]]["nightlyOperatingCost"]
                        for it in self.items)
        return rent, salaries, operating

    def venue_scores(self, open_items):
        attraction = 0
        comfort = 0
        security = cfg.venueBaseSecurity[self.tier]
        privacy = cfg.venueBasePrivacy[self.tier]
        for it in self.items:
            spec = cfg.ITEMS[it["key"]]
            attraction += spec["attraction"]
            comfort += spec["comfort"]
            security += spec["security"]
            privacy += spec["privacy"]
        for key in self.rooms:
            room = cfg.ROOMS[key]
            comfort += room.get("comfort", 0)
            security += room.get("security", 0)
            attraction += room.get("attraction", 0)
            if "privacyByTier" in room:
                privacy += room["privacyByTier"][self.tier]
            else:
                privacy += room.get("privacy", 0)
        for key in self.renovations:
            reno = cfg.RENOVATIONS[key]
            comfort += reno.get("comfort", 0)
            attraction += reno.get("attraction", 0)
        if self.staff_count("cleaner"):
            comfort += self.staff_skill("cleaner")
        if self.staff_count("security"):
            security += self.staff_skill("security") * 2
        if self.staff_count("doorman"):
            security += self.staff_skill("doorman") * 2
        if self.staff_count("performer") and "stage" in self.rooms:
            attraction += cfg.performerAttractionPerNight
        return attraction, comfort, security, privacy

    def effective_mix(self):
        mix = dict(cfg.archetypeMixByTier[self.tier])
        if "vipRoom" not in self.rooms:
            mix.pop("whale", None)
        elif self.tier == 2:
            mix["whale"] = 0.04
        total = sum(mix.values())
        return {k: v / total for k, v in mix.items()}

    # ---------------------------------------------------------- acilislar
    def buy_item(self, key, night, dealer_skill=None):
        spec = cfg.ITEMS[key]
        self.cash -= spec["price"]
        item = {"key": key, "durability": 100, "dealerSkill": 0,
                "dealerSalary": 0}
        if spec["requiresDealer"]:
            skill = dealer_skill if dealer_skill else 2
            item["dealerSkill"] = skill
            item["dealerSalary"] = cfg.dealerSalaryBySkill[skill]
        self.items.append(item)
        self.milestones.setdefault(key + "Night", night)
        return item

    def open_first_venue(self, night):
        self.cash -= cfg.venueAcquisitionPrice[1]
        self.cash_after_venue = self.cash
        self.rooms = {"mainHall", "facade"}
        self.renovations = set()
        # D-30 B: ilk masanin krupiyesi ucretsiz cirak (ise alim bedeli yok).
        item = self.buy_item("hiLoTable", night, dealer_skill=cfg.apprenticeSkill)
        item["dealerSalary"] = self.apprentice_salary
        self.milestones["firstVenueNight"] = night

    def hire_staff(self, role):
        skill, salary = cfg.defaultStaffHires[role]
        self.staff.append({"role": role, "skill": skill, "salary": salary})

    # ------------------------------------------------------------- tasinma
    def moving_cost(self):
        return 0.10 * sum(cfg.ITEMS[it["key"]]["price"] for it in self.items)

    def relocation_threshold(self):
        if self.tier == 1:
            sale = cfg.earlyRelocationSaleFraction * cfg.venueAcquisitionPrice[1]
            return cfg.venueAcquisitionPrice[2] - sale + self.moving_cost() + 250
        # 2 -> 3: mudur tutma stratejisi, satis geliri hesaba katilmaz
        return cfg.venueAcquisitionPrice[3] + self.moving_cost() + 500

    def relocate(self, night):
        old_tier = self.tier
        new_tier = old_tier + 1
        sale_proceeds = 0.0
        if old_tier == 1:
            sale_proceeds = (cfg.earlyRelocationSaleFraction
                             * cfg.venueAcquisitionPrice[old_tier])
        elif old_tier == 2:
            self._create_passive_venue()
            if self.staff_count("manager") == 0:
                self.hire_staff("manager")
        net_cost = (cfg.venueAcquisitionPrice[new_tier] - sale_proceeds
                    + self.moving_cost())
        self.cash -= net_cost
        self.tier = new_tier
        self.rooms = {"mainHall", "facade"}
        self.renovations = set()
        self.heat *= cfg.relocationHeatHalving
        self.milestones["tier%dRelocationNight" % new_tier] = night
        self.milestones["tier%dFirstNight" % new_tier] = night

    def _create_passive_venue(self):
        divisor = max(1, len(self.last7_gross))
        avg_gross = sum(self.last7_gross) / divisor if self.last7_gross else 0.0
        rent, salaries, operating = self.nightly_fixed_costs()
        self.passive_venues.append({
            "tier": self.tier,
            "avgGross": avg_gross,
            "rent": rent,
            "wages": salaries,
            "upkeep": operating,
        })

    def passive_nightly_net(self):
        total = 0.0
        for pv in self.passive_venues:
            total += (pv["avgGross"] * cfg.passiveVenueEfficiency
                      - pv["rent"] * cfg.passiveVenueRentFraction
                      - pv["upkeep"] * cfg.passiveVenueUpkeepFraction
                      - pv["wages"] * cfg.passiveVenueWageFraction)
        return total

    # ------------------------------------------------------- borc (acil)
    def process_loan_payments(self):
        finished = []
        for loan in self.loans:
            if self.cash >= loan["installment"]:
                self.cash -= loan["installment"]
                self.credit_score = clamp(self.credit_score
                                          + cfg.creditScoreOnTimePayment, 0, 100)
                loan["missedStreak"] = 0
            else:
                self.cash -= loan["installment"]
                self.credit_score = clamp(self.credit_score
                                          + cfg.creditScoreOnMissedPayment, 0, 100)
                loan["missedStreak"] += 1
                if loan["missedStreak"] >= cfg.missedInstallmentsBeforeSeizure:
                    self._seize_most_expensive_item()
                    loan["missedStreak"] = 0
                    if self.game_over_reason:
                        return
            loan["paymentsLeft"] -= 1
            if loan["paymentsLeft"] <= 0:
                finished.append(loan)
        for loan in finished:
            self.loans.remove(loan)

    def _seize_most_expensive_item(self):
        if not self.items:
            self.game_over_reason = "haciz (kalan esya yok)"
            return
        victim = max(self.items, key=lambda it: cfg.ITEMS[it["key"]]["price"])
        self.items.remove(victim)

    def emergency_loan_if_needed(self):
        if self.cash >= 0:
            return
        self.min_cash_before_loan = min(self.min_cash_before_loan, self.cash)
        need = int(math.ceil((-self.cash + 200) / 100.0)) * 100
        venue_value = (cfg.venueAcquisitionPrice[self.tier]
                       + sum(cfg.ITEMS[it["key"]]["price"] for it in self.items))
        bank_limit = (venue_value * cfg.bankLoanMaxFractionOfVenueValue
                      * (cfg.bankLimitCreditScoreBase + self.credit_score / 100.0))
        booked = sum(loan["principal"] for loan in self.loans)
        if need <= bank_limit - booked:
            rate, term, kind = cfg.bankLoanInterestRatePerTerm, cfg.bankLoanTermNights, "banka"
        else:
            rate, term, kind = cfg.loanSharkInterestRatePerTerm, cfg.loanSharkTermNights, "tefeci"
        total_due = need * (1.0 + rate)
        self.loans.append({
            "principal": need, "installment": total_due / term,
            "paymentsLeft": term, "missedStreak": 0, "kind": kind,
        })
        self.loans_taken += 1
        self.cash += need

    # ---------------------------------------------------------- alim sirasi
    def wishlist(self):
        """Kalan alimlar: (tur, anahtar, ek_bilgi)."""
        seq = []
        t = self.tier

        def item(key, max_count, dealer_skill=None):
            if cfg.ITEMS[key]["minTier"] <= t and self.item_count(key) < max_count:
                seq.append(("item", key, dealer_skill))

        def room(key):
            if key not in self.rooms:
                seq.append(("room", key, None))

        def reno(key):
            if key not in self.renovations:
                seq.append(("renovation", key, None))

        def staff(role):
            if self.staff_count(role) == 0:
                seq.append(("staff", role, None))

        if t == 1:
            # D-30 C ve Ek 4: oyunlar yalniz Hi-Lo ve barbut; barbut ilk buyume adimidir,
            # alinana kadar baska alim yapilmaz. Kalan para tasinmaya birikir: bu basamakta
            # musteri sayisini kapasite sinirlar, dekor kendini cikarmaz.
            item("streetCrapsTable", 1, dealer_skill=2)
            if seq:
                return seq
            reno("paintAndSign")
            item("hiLoTable", 2, dealer_skill=2)
            item("streetCrapsTable", 2, dealer_skill=2)
            item("hiLoTable", 3, dealer_skill=2)
        elif t == 2:
            # Bar / VIP / kasa odasi gibi buyuk harcamalar 3. basamaga birakilir;
            # varsayilan strateji once oyun geliri ve tasinma birikimine bakar.
            reno("electrical")
            item("blackjackTable", 1, dealer_skill=3)
            item("rouletteTable", 1, dealer_skill=3)
            item("crashMachine", 1)
            item("minesMachine", 1)
            reno("paintAndSign")
            reno("flooring")
            staff("technician")
            item("slotMachine", 4)
            item("wheelOfFortune", 2)
            item("crashMachine", 2)
            item("minesMachine", 2)
        else:
            reno("electrical")
            item("videoPokerMachine", 1)
            room("stage")
            staff("performer")
            staff("technician")
            staff("security")
            staff("accountant")
            staff("cleaner")
            staff("doorman")
            room("hiddenEntrance")
            room("bar")
            item("barCounter", 1)
            staff("bartender")
            staff("waiter")
            room("slotSalon")
            room("cashOffice")
            room("vipRoom")
            item("videoPokerMachine", 3)
            item("rouletteTable", 2, dealer_skill=3)
            item("blackjackTable", 2, dealer_skill=3)
            item("slotMachine", 5)
        return seq

    def execute_wishlist(self, night):
        # Ilk iki mekan gecesi yalnizca acilis masalari calisir (D-03:
        # kucuk karla baslangic); genisleme alimlari 3. gecede baslar.
        if self.venue_nights_played < 2:
            return
        rent, salaries, operating = self.nightly_fixed_costs()
        reserve = max(80.0, (rent + salaries + operating) * 0.75)
        # Tasinma birikim modu: esige SAVING_WINDOW_CASH kala yeni alim durur
        # (yalnizca elektrik tadilati gibi sinir kaldiran isler surer).
        saving_mode = False
        if self.tier < 3:
            threshold = self.relocation_threshold()
            window = min(SAVING_WINDOW_CASH, threshold * SAVING_WINDOW_MAX_FRACTION)
            saving_mode = threshold - window <= self.cash < threshold
        for kind, key, extra in self.wishlist():
            if saving_mode and not (kind == "renovation" and key == "electrical"):
                continue
            if kind == "item":
                spec = cfg.ITEMS[key]
                if spec["requiresDealer"]:
                    # Masada kapasite baskisi yoksa ucuncu masa/motor alimini ertele
                    dealer_skill = extra if extra else 2
                    salary = cfg.dealerSalaryBySkill[dealer_skill]
                    if salary > 0 and self.tier == 1 and key == "hiLoTable" \
                            and self.item_count(key) >= 2:
                        attraction, _c, _s, _p = self.venue_scores(self.items)
                        demand = (cfg.baseCustomersByTier[self.tier]
                                  * (0.5 + self.reputation / 100.0)
                                  * min(cfg.attractionDemandFactorCap,
                                        1 + attraction * cfg.attractionDemandPerPoint))
                        cap = sum(cfg.ITEMS[it["key"]]["capacity"] for it in self.items)
                        if demand < cap * 0.95:
                            continue
                    if self.cash - spec["price"] >= reserve:
                        self.buy_item(key, night, dealer_skill=extra)
                else:
                    if key == "barCounter" and "bar" not in self.rooms:
                        continue
                    if self.cash - spec["price"] >= reserve:
                        self.buy_item(key, night)
            elif kind == "room":
                room = cfg.ROOMS[key]
                if "setupCostByTier" in room:
                    continue  # facade acilista geldi sayilir
                cost = room["setupCost"]
                if cost and self.cash - cost >= reserve:
                    self.cash -= cost
                    self.rooms.add(key)
            elif kind == "renovation":
                cost = cfg.RENOVATIONS[key]["cost"]
                if self.cash - cost >= reserve:
                    self.cash -= cost
                    self.renovations.add(key)
            elif kind == "staff":
                _skill, salary = cfg.defaultStaffHires[key]
                if key in ("bartender", "waiter") and "bar" not in self.rooms:
                    continue
                if key == "performer" and "stage" not in self.rooms:
                    continue
                if key == "technician" and sum(
                        1 for it in self.items
                        if it["key"] in cfg.machineItemKeys) < 2:
                    continue
                if key == "cleaner" and len(self.items) < 4:
                    continue
                if key == "security" and self.tier < 2:
                    continue
                # Pahali roller yalnizca kasa gucluysa alinir; erken oyunda
                # maas faturasi kari yutar (varsayilan strateji ikinci kural).
                min_cash = {"cleaner": 1500, "security": 2500, "waiter": 2000,
                            "bartender": 1000, "technician": 2500,
                            "doorman": 3000, "accountant": 3500,
                            "performer": 4000}.get(key, 1200)
                if self.cash >= max(reserve + salary * 3, min_cash):
                    self.hire_staff(key)

    # ------------------------------------------------------------ gece
    def preventive_bribe(self):
        if self.heat < cfg.preventiveBribeHeatTrigger:
            return 0
        if self.cash < 900:
            return 0
        remove = 20
        cost = (remove / 5.0) * cfg.heatBribeCashPerFiveHeat
        self.cash -= cost
        self.heat = max(0.0, self.heat - remove)
        return cost

    def venue_night(self, night):
        rng = self.rng
        self.preventive_bribe()
        self.process_loan_payments()
        if self.game_over_reason:
            return
        if self.tier < 3 and self.cash >= self.relocation_threshold():
            self.relocate(night)
        self.execute_wishlist(night)

        # Arza rulu: dayanikliligi dusen makine kapanir, tamiri ertesi plan
        # fazinda otomatik odenir (Endirim teknisyen varsa).
        repair_bill = 0.0
        broken_keys = set()
        technician = self.staff_count("technician") > 0
        for idx, it in enumerate(self.items):
            spec = cfg.ITEMS[it["key"]]
            if not spec["breakable"]:
                continue
            it["durability"] -= cfg.durabilityDecayPerNight["standard"]
            threshold = cfg.breakageThresholdDurability
            if it["durability"] < threshold:
                chance = (threshold - it["durability"]) * 0.008
                if technician:
                    chance *= 0.4
                if rng.random() < chance or it["durability"] <= 0:
                    broken_keys.add(idx)
                    cost = spec["price"] * cfg.repairCostFractionOfPrice
                    if technician:
                        cost *= 0.8
                    repair_bill += cost
                    it["durability"] = 70
        open_items = []
        machine_open = 0
        for idx, it in enumerate(self.items):
            if idx in broken_keys:
                continue
            spec = cfg.ITEMS[it["key"]]
            if spec["capacity"] == 0:
                continue
            if spec["requiresDealer"] and it["dealerSkill"] == 0:
                continue
            if it["key"] in cfg.machineItemKeys and "electrical" not in self.renovations:
                if machine_open >= cfg.machineLimitWithoutElectrical:
                    continue
                machine_open += 1
            open_items.append(it)

        attraction, comfort, security, privacy = self.venue_scores(open_items)
        total_capacity = sum(cfg.ITEMS[it["key"]]["capacity"] for it in open_items)
        demand_raw = (cfg.baseCustomersByTier[self.tier]
                      * (0.5 + self.reputation / 100.0)
                      * min(cfg.attractionDemandFactorCap,
                            1.0 + attraction * cfg.attractionDemandPerPoint))
        customers = int(min(demand_raw, total_capacity) + 0.5) if total_capacity else 0
        customers = min(customers, total_capacity)

        mix = self.effective_mix()
        mix_keys = list(mix.keys())
        mix_cum = []
        acc = 0.0
        for k in mix_keys:
            acc += mix[k]
            mix_cum.append(acc)
        cap_cum = []
        acc_cap = 0
        for it in open_items:
            acc_cap += cfg.ITEMS[it["key"]]["capacity"]
            cap_cum.append(acc_cap)

        comfort_bonus = min(cfg.comfortBonusCap, comfort * cfg.comfortBonusPerPoint)
        bar_open = ("bar" in self.rooms and self.item_count("barCounter") > 0
                    and self.staff_count("bartender") > 0)
        service_bonus = 2.0 if bar_open else 0.0

        gross = 0.0
        satisfaction_total = 0.0
        budget_mult = cfg.venueBudgetMultiplier[self.tier]
        for _ in range(customers):
            r = rng.random()
            arch_key = mix_keys[-1]
            for i, c in enumerate(mix_cum):
                if r < c:
                    arch_key = mix_keys[i]
                    break
            arch = cfg.ARCHETYPES[arch_key]
            budget = rng.uniform(arch["budgetMin"], arch["budgetMax"]) * budget_mult
            r2 = rng.random() * acc_cap if acc_cap else 0
            chosen = open_items[-1]
            for i, c in enumerate(cap_cum):
                if r2 < c:
                    chosen = open_items[i]
                    break
            spec = cfg.ITEMS[chosen["key"]]
            edge = spec["houseEdgeDefault"]
            handle = budget * arch["riskAppetite"] * spec["handleFactor"]
            cap_handle = cfg.handleCapPerCustomer.get(chosen["key"], 0)
            if cap_handle:
                handle = min(handle, cap_handle)
            dealer_factor = 1.0
            skill_bonus = 0.0
            if spec["requiresDealer"]:
                skill = chosen["dealerSkill"]
                dealer_factor = 1.0 - cfg.dealerLossRateBySkill[skill]
                skill_bonus = (skill - 3) * cfg.dealerSkillSatisfactionBonusPerPoint
            gross += handle * edge * dealer_factor
            edge_pp = edge * 100.0
            excess_pp = max(0.0, edge_pp - arch["tolerancePercent"])
            generosity_pp = max(0.0, arch["tolerancePercent"] - edge_pp)
            generosity_bonus = min(cfg.generosityBonusCap,
                                   generosity_pp * cfg.generosityBonusPerPercentPoint)
            satisfaction = clamp(cfg.satisfactionBase + comfort_bonus
                                 + generosity_bonus + skill_bonus + service_bonus
                                 - excess_pp * arch["sensitivityPerPercentPoint"],
                                 cfg.satisfactionFloor, cfg.satisfactionCeiling)
            satisfaction_total += satisfaction

        bar_net = 0.0
        if bar_open and customers:
            bar_net = customers * cfg.barGrossSpendPerCustomer * cfg.barNetMarginFraction
            if self.staff_count("waiter"):
                bar_net *= cfg.waiterBarMultiplier

        # Olaylar: kavga ve soygun (basitlestirilmis)
        fight_heat = 0.0
        fight_rep_penalty = 0.0
        fight_chance = clamp(0.06 + customers * 0.001 - security * 0.002, 0.01, 0.25)
        if rng.random() < fight_chance:
            fight_heat = rng.uniform(5, 15)
            fight_rep_penalty = 2.0
            gross = max(0.0, gross - cfg.fightDamageCash)
        robbery_loss = 0.0
        if self.cash > 1000 and security < 20 and rng.random() < 0.015:
            robbery_loss = self.cash * 0.10
            if self.item_count("steelSafe"):
                robbery_loss *= 0.5

        rent, salaries, operating = self.nightly_fixed_costs()
        if self.staff_count("accountant"):
            discountable = (rent + operating) * cfg.accountantExpenseDiscountFraction
        else:
            discountable = 0.0
        passive_net = self.passive_nightly_net()
        expenses = rent + salaries + operating - discountable + repair_bill
        net = gross + bar_net + passive_net - expenses - robbery_loss
        self.cash += net

        avg_satisfaction = (satisfaction_total / customers) if customers else 50.0
        rep_change = (avg_satisfaction - 50.0) / cfg.reputationChangeDivisor
        rep_change -= fight_rep_penalty
        self.reputation = clamp(self.reputation + rep_change, 0.0, 100.0)
        self.trust = clamp(self.trust + (avg_satisfaction - 70.0) * 0.1, 0.0, 100.0)

        # Isi hesabi
        privacy_reduction = clamp(privacy * cfg.privacyHeatReductionPerPoint,
                                  0.0, cfg.privacyHeatReductionCap)
        heat_gain = cfg.heatTierBasePerNight[self.tier] \
            * cfg.venueHeatMultiplier[self.tier] * (1.0 - privacy_reduction)
        heat_gain += max(0.0, net) / 1000.0 * cfg.heatPerThousandProfit
        if fight_heat == 0.0:
            heat_gain += cfg.cleanNightHeatDecay
        if self.staff_count("doorman"):
            heat_gain *= 0.9
        passive_heat = 0.0
        for pv in self.passive_venues:
            passive_heat += (cfg.heatTierBasePerNight[pv["tier"]]
                             * cfg.venueHeatMultiplier[pv["tier"]]
                             * cfg.passiveVenueHeatFraction
                             * (1.0 - privacy_reduction))
        self.heat = clamp(self.heat + heat_gain + fight_heat + passive_heat, 0.0, 100.0)

        self.last7_gross.append(gross + bar_net)
        if len(self.last7_gross) > 7:
            self.last7_gross.pop(0)
        self.venue_nights_played += 1
        if self.first_night_net is None:
            self.first_night_net = net

        self.history.append({
            "night": night, "tier": self.tier, "cash": round(self.cash),
            "net": round(net), "gross": round(gross + bar_net),
            "customers": customers, "reputation": round(self.reputation, 1),
            "heat": round(self.heat, 1), "items": len(self.items),
        })

        # Baskin
        if self.heat >= cfg.raidHeatThreshold:
            if "hiddenEntrance" in self.rooms:
                self.reputation = clamp(self.reputation - 5.0, 0.0, 100.0)
                self.heat = 60.0
            elif self.cash > 500:
                self.cash *= (1.0 - cfg.raidBribeCashFraction)
                self.heat = 60.0
            else:
                self.game_over_reason = "baskin (isi 100)"

        if self.cash < 0 and not self.game_over_reason:
            self.emergency_loan_if_needed()
        if self.cash < 0:
            self.min_cash_before_loan = min(self.min_cash_before_loan, self.cash)

    # ------------------------------------------------------------- kosu
    def run_all(self):
        self.open_first_venue(1)
        for night in range(1, cfg.totalNights + 1):
            self.venue_night(night)
            if self.game_over_reason:
                self.game_over_night = night
                break
        return self


def percentile(sorted_values, q):
    if not sorted_values:
        return None
    idx = int(round(q * (len(sorted_values) - 1)))
    return sorted_values[max(0, min(idx, len(sorted_values) - 1))]


def summarize(values):
    vals = sorted(v for v in values if v is not None)
    if not vals:
        return "veri yok"
    return ("ort %.1f  medyan %.0f  p25 %.0f  p75 %.0f  min %.0f  maks %.0f"
            % (sum(vals) / len(vals), percentile(vals, 0.5),
               percentile(vals, 0.25), percentile(vals, 0.75), vals[0], vals[-1]))


def reach_line(nights):
    """Bir geceye ulasma dagilimi. Ulasamayan kosular da sayilir (son geceden sonra)."""
    vals = sorted(cfg.totalNights + 1 if v is None else v for v in nights)

    def text(q):
        v = percentile(vals, q)
        return "%d+" % cfg.totalNights if v > cfg.totalNights else "%d" % v

    reached = sum(1 for v in nights if v is not None)
    return ("medyan %s  p10 %s  p90 %s  (ulasan kosu %d / %d)"
            % (text(0.5), text(0.1), text(0.9), reached, len(nights)))


def within(values, lo, hi):
    """Araliktaki kosu yuzdesi; degeri olmayan kosular aralik disi sayilir."""
    if not values:
        return 0.0
    return 100.0 * sum(1 for v in values if v is not None and lo <= v <= hi) / len(values)


def main():
    parser = argparse.ArgumentParser(description="House Edge gece tempo simulasyonu")
    parser.add_argument("--runs", type=int, default=200)
    parser.add_argument("--seed", type=int, default=20261214)
    parser.add_argument("--show-first", action="store_true",
                        help="ilk kosunun gece gece izini de yaz")
    parser.add_argument("--apprentice-salary", type=float, default=None,
                        help="ucretsiz cirak krupiyenin gecelik maasi ($); "
                             "varsayilan cfg.apprenticeSalary (30 = eski davranis)")
    args = parser.parse_args()
    if args.runs < 1:
        parser.error("--runs en az 1 olmali")
    apprentice_salary = (cfg.apprenticeSalary if args.apprentice_salary is None
                         else args.apprentice_salary)

    craps_nights = []
    tier2_nights = []
    tier3_nights = []
    final_cash = []
    first_night_nets = []
    first_run = None
    game_over_count = 0
    early_game_over = 0
    early_idle = 0
    loan_runs = 0
    negative_runs = 0

    for i in range(args.runs):
        rng = random.Random(args.seed + i)
        run = VenueNightRun(rng, apprentice_salary).run_all()
        m = run.milestones
        craps_nights.append(m.get("streetCrapsTableNight"))
        tier2_nights.append(m.get("tier2FirstNight"))
        tier3_nights.append(m.get("tier3FirstNight"))
        final_cash.append(run.cash)
        first_night_nets.append(run.first_night_net)
        if run.game_over_reason:
            game_over_count += 1
        if run.loans_taken:
            loan_runs += 1
        if run.min_cash_before_loan < 0:
            negative_runs += 1
        if run.game_over_night is not None and run.game_over_night <= EARLY_NIGHTS:
            early_game_over += 1
        if any(row["customers"] == 0 for row in run.history[:EARLY_NIGHTS]):
            early_idle += 1
        if i == 0:
            first_run = run

    print("House Edge tempo simulasyonu: %d kosu, seed=%d" % (args.runs, args.seed))
    print("-" * 72)
    print("Baslangic nakdi: $%.0f" % cfg.startingCash)
    print("Liman alindiktan sonra kalan nakit: $%.0f" % first_run.cash_after_venue)
    games = tier_games(1)
    print("1. basamakta alinabilir oyunlar: {%s}"
          % ", ".join(GAME_NAMES.get(key, key) for key in games))
    both = sum(cfg.ITEMS[key]["price"] for key in games)
    print("  hepsi birden $%.0f: baslangicta birlikte alinabilir mi: %s"
          % (both, "evet" if both <= first_run.cash_after_venue else "hayir"))
    print("Barbutun ilk alindigi gece: " + reach_line(craps_nights))
    print("Ilk %d gecede iflas orani: %%%.1f (%d / %d kosu)"
          % (EARLY_NIGHTS, 100.0 * early_game_over / args.runs, early_game_over, args.runs))
    print("Ilk %d gecede musterisiz (tikanan) gecesi olan kosu: %d / %d"
          % (EARLY_NIGHTS, early_idle, args.runs))
    print("Basamak 2 ilk gecesi: " + reach_line(tier2_nights))
    print("  18-24 araliginda olma orani: %.1f" % within(tier2_nights, 18, 24))
    print("Basamak 3 ilk gecesi: " + reach_line(tier3_nights))
    print("  34-40 araliginda olma orani: %.1f" % within(tier3_nights, 34, 40))
    nets = sorted(v for v in first_night_nets if v is not None)
    lo, hi = cfg.firstNightNetTargetMin, cfg.firstNightNetTargetMax
    print("Cirak maasi: $%g/gece (Yetenek %d, ise alim bedeli yok)"
          % (apprentice_salary, cfg.apprenticeSkill))
    if nets:
        print("1. gece net kar: medyan %.0f  p10 %.0f  p90 %.0f  (%d kosu)"
              % (percentile(nets, 0.5), percentile(nets, 0.1), percentile(nets, 0.9),
                 len(nets)))
        print("  D-03 araligi ($%d-%d) icinde kalan kosu orani: %.1f"
              % (lo, hi, within(nets, lo, hi)))
    else:
        print("1. gece net kar: veri yok")
    print("60. gece sonunda kasadaki para: " + summarize(final_cash))
    print("Iflas/oyun sonu kosu sayisi: %d / %d" % (game_over_count, args.runs))
    print("Negatif kasaya dusup borc alan kosu sayisi: %d" % loan_runs)
    print("Borctan once kasasi eksiye dusen kosu sayisi: %d" % negative_runs)

    if args.show_first:
        history, milestones, reason = (first_run.history, first_run.milestones,
                                       first_run.game_over_reason)
        print("-" * 72)
        print("Ilk kosu izi (seed=%d): %s  neden=%s"
              % (args.seed, milestones, reason))
        print("%4s %5s %9s %8s %8s %6s %7s %6s %6s"
              % ("gece", "tier", "kasa", "net", "brut", "must", "itibar", "isi", "esya"))
        for row in history:
            print("%4d %5d %9d %8d %8d %6d %7.1f %6.1f %6d"
                  % (row["night"], row["tier"], row["cash"], row["net"],
                     row["gross"], row["customers"], row["reputation"],
                     row["heat"], row["items"]))


if __name__ == "__main__":
    if "--show-first" not in sys.argv:
        sys.argv.append("--show-first")
    main()
