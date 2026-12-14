# -*- coding: utf-8 -*-
"""D-03 ornek gecesi: 1. basamak, 2 Hi-Lo masasi, 2 krupiye, itibar 40.

MASTER.md'deki eski ornek gece -$101 ile kapaniyordu ve D-03 bunu gecersiz
saydi. Bu script BALANCE.md'deki guncel sabitlerle ayni hesabi adim adim
yazar ve net karin $20-$60 araliginda oldugunu gosterir.

Calistirma: python tools/balance/example_night.py
"""
import balance_config as cfg


def main():
    tier = 1
    reputation = 40
    tables = 2
    dealer_skill = 1
    dealer_salary = cfg.dealerSalaryBySkill[dealer_skill]  # 30
    house_edge = cfg.ITEMS["hiLoTable"]["houseEdgeDefault"]  # %5
    handle_factor = cfg.ITEMS["hiLoTable"]["handleFactor"]  # 1.2

    attraction = tables * cfg.ITEMS["hiLoTable"]["attraction"]
    demand_factor = 1.0 + attraction * cfg.attractionDemandPerPoint
    demand_raw = (cfg.baseCustomersByTier[tier]
                  * (0.5 + reputation / 100.0) * demand_factor)
    total_capacity = tables * cfg.ITEMS["hiLoTable"]["capacity"]
    customers = int(min(demand_raw, total_capacity) + 0.5)
    customers = min(customers, total_capacity)

    # Arsotip karisimi basamak 1: esnaf %35, turist %25, kumarbaz %40
    mix = cfg.archetypeMixByTier[tier]
    handle_no_neighborhood = sum(
        share * cfg.expected_budget_times_risk(key) for key, share in mix.items())
    budget_mult = cfg.venueBudgetMultiplier[tier]
    handle_per_customer = handle_no_neighborhood * budget_mult * handle_factor

    total_handle = customers * handle_per_customer
    dealer_loss = cfg.dealerLossRateBySkill[dealer_skill]
    gross_revenue = total_handle * house_edge * (1.0 - dealer_loss)

    rent = cfg.venueBaseRentPerNight[tier]
    salaries = tables * dealer_salary
    operating = tables * cfg.ITEMS["hiLoTable"]["nightlyOperatingCost"]
    expenses = rent + salaries + operating
    net = gross_revenue - expenses

    print("D-03 ORNEK GECESI (1. basamak, 2 Hi-Lo masasi, itibar 40)")
    print("-" * 64)
    print("Adim 1 - Talep:")
    print("  taban musteri (basamak 1)      = %d" % cfg.baseCustomersByTier[tier])
    print("  itibar carpani 0.5+40/100      = %.2f" % (0.5 + reputation / 100.0))
    print("  cazibe puani (2 masa x +2)     = %d" % attraction)
    print("  cazibe carpani 1+4x%.2f       = %.2f"
          % (cfg.attractionDemandPerPoint, demand_factor))
    print("  ham talep                      = %.2f" % demand_raw)
    print("  kapasite (2 masa x 4)          = %d" % total_capacity)
    print("  gelen musteri                  = %d" % customers)
    print("Adim 2 - Musteri basina bahis hacmi:")
    for key, share in mix.items():
        a = cfg.ARCHETYPES[key]
        mean_budget = (a["budgetMin"] + a["budgetMax"]) / 2.0
        print("  %-10s pay %.0f%%  ort butce $%.0f x risk %.1f = $%.0f"
              % (key, share * 100, mean_budget, a["riskAppetite"],
                 cfg.expected_budget_times_risk(key)))
    print("  agirlikli ortalama (butce x risk) = $%.0f" % handle_no_neighborhood)
    print("  Liman butce carpani %.2f              = $%.0f"
          % (budget_mult, handle_no_neighborhood * budget_mult))
    print("  Hi-Lo hacim carpani %.1f            = $%.0f / musteri"
          % (handle_factor, handle_per_customer))
    print("  toplam bahis hacmi             = %d x $%.0f = $%.0f"
          % (customers, handle_per_customer, total_handle))
    print("Adim 3 - Gelir:")
    print("  ev avantaji (esit kartta ev)   = %%%.0f" % (house_edge * 100))
    print("  krupiye kaybi (yetenek %d)     = %%%.0f"
          % (dealer_skill, dealer_loss * 100))
    print("  brut gelir = $%.0f x %%%.0f x %.2f = $%.2f"
          % (total_handle, house_edge * 100, 1.0 - dealer_loss, gross_revenue))
    print("Adim 4 - Gider:")
    print("  kira (basamak 1 taban)         = $%d" % rent)
    print("  maas (2 krupiye x $%d)        = $%d" % (dealer_salary, salaries))
    print("  isletme gideri (Hi-Lo masasi)  = $%d" % operating)
    print("  toplam gider                   = $%.0f" % expenses)
    print("-" * 64)
    print("NET KAR = $%.2f - $%.0f = $%.2f" % (gross_revenue, expenses, net))
    inside = 20.0 <= net <= 60.0
    print("D-03 araligi ($20-$60): %s" % ("ICINDE" if inside else "DISINDA"))


if __name__ == "__main__":
    main()
