# -*- coding: utf-8 -*-
"""House Edge denge sabitleri.

Bu dosya docs/BALANCE.md tablolarinin Python karsiligidir.
Iki taraf da ayni sayilari tutmalidir; birini degistirirken digerini de
guncelleyin. Unity tarafinda bu sabitler BalanceConfig ScriptableObject'ine
ayni camelCase anahtar adlariyla tasinir.
"""

# ---------------------------------------------------------------- genel
totalNights = 60
startingCash = 200
startingReputation = 20
startingHeat = 0
startingCustomerTrust = 50
startingCreditScore = 50

# ------------------------------------------------------------ mekanlar
# D-04: taban musteri 8 / 14 / 22
baseCustomersByTier = {1: 8, 2: 14, 3: 22}
maxRoomsByTier = {1: 3, 2: 6, 3: 9}
venueAcquisitionPrice = {1: 1500, 2: 6000, 3: 15000}
venueBaseRentPerNight = {1: 20, 2: 90, 3: 220}
venueHeatMultiplier = {1: 1.5, 2: 1.0, 3: 0.8}  # Liman / Carsı / Sahil
venueBudgetMultiplier = {1: 0.9, 2: 1.0, 3: 1.15}
venueBaseSecurity = {1: 5, 2: 15, 3: 25}
venueBasePrivacy = {1: 5, 2: 12, 3: 20}
venueNeighborhood = {1: "Liman", 2: "Carsi", 3: "Sahil"}

# Mustri talebi: taban * (0.5 + itibar/100) * (1 + cazibe * katsayi), tavanili
attractionDemandPerPoint = 0.12
attractionDemandFactorCap = 3.2

# ------------------------------------------------------------- arsotipler
# budgetMin/budgetMax: gocelik butce araligi ($), risk: bahis carpani,
# tolerancePercent: memnuniyet dususunun basladigi ev avantaji (%),
# sensitivityPerPercentPoint: tolerans asilinca her %1 icin dusen memnuniyet puani.
ARCHETYPES = {
    "local": {  # Mahalle esnafi
        "budgetMin": 50, "budgetMax": 150, "riskAppetite": 1.0,
        "tolerancePercent": 8.0, "sensitivityPerPercentPoint": 3.5,
    },
    "tourist": {  # Acemi / turist
        "budgetMin": 100, "budgetMax": 300, "riskAppetite": 1.5,
        "tolerancePercent": 6.0, "sensitivityPerPercentPoint": 5.0,
    },
    "gambler": {  # Kumarbaz
        "budgetMin": 100, "budgetMax": 400, "riskAppetite": 2.0,
        "tolerancePercent": 12.0, "sensitivityPerPercentPoint": 2.5,
    },
    "cheater": {  # Hileci (2+)
        "budgetMin": 200, "budgetMax": 400, "riskAppetite": 1.0,
        "tolerancePercent": 8.0, "sensitivityPerPercentPoint": 3.0,
    },
    "plainclothes": {  # Sivil polis (2+)
        "budgetMin": 100, "budgetMax": 200, "riskAppetite": 0.5,
        "tolerancePercent": 6.0, "sensitivityPerPercentPoint": 4.0,
    },
    "whale": {  # Balina (3, VIP oda)
        "budgetMin": 2000, "budgetMax": 6000, "riskAppetite": 1.5,
        "tolerancePercent": 5.0, "sensitivityPerPercentPoint": 6.0,
    },
}

# Basamak basina arsotip karisimi (toplam 1.0). Balina yalnizca VIP oda varsa
# devreye girer; yoksa payi diger arsotiplere oranli dagitilir.
archetypeMixByTier = {
    1: {"local": 0.35, "tourist": 0.25, "gambler": 0.40},
    2: {"local": 0.25, "tourist": 0.20, "gambler": 0.35,
        "cheater": 0.15, "plainclothes": 0.05},
    3: {"local": 0.16, "tourist": 0.22, "gambler": 0.34,
        "cheater": 0.11, "plainclothes": 0.09, "whale": 0.08},
}

def expected_budget_times_risk(archetype_key):
    a = ARCHETYPES[archetype_key]
    mean_budget = (a["budgetMin"] + a["budgetMax"]) / 2.0
    return mean_budget * a["riskAppetite"]

def expected_handle_per_customer(tier, neighborhood_budget_multiplier=None):
    """(Butce x Risk) beklenen degeri; balina payi haric/dahil ayiklanabilir."""
    if neighborhood_budget_multiplier is None:
        neighborhood_budget_multiplier = venueBudgetMultiplier[tier]
    total = 0.0
    for key, share in archetypeMixByTier[tier].items():
        total += share * expected_budget_times_risk(key)
    return total * neighborhood_budget_multiplier

# -------------------------------------------------------------- esyalar
# price: standart kalite satis fiyati ($), nightlyOperatingCost: gecelik
# elektrik+bakim gideri ($), capacity: ayni anda oynayabilen musteri sayisi,
# attraction/comfort/security/privacy: mekan degerlerine katki,
# handleFactor: (butce x risk) degerinin oyun turune gore tur sayisi ve
# ortalama bahisle carpani (bkz. BALANCE.md bolum 5),
# houseEdgeDefault: varsayilan kuralda ev avantaji (kesir),
# requiresDealer: her masa icin 1 krupiye, breakable: arzanabilir.
ITEMS = {
    "hiLoTable": dict(price=400, nightlyOperatingCost=0, capacity=4,
                      attraction=2, comfort=0, security=0, privacy=0,
                      handleFactor=1.8, houseEdgeDefault=0.05,
                      requiresDealer=True, breakable=False, minTier=1,
                      footprint="2x2"),
    # BAL18-07 ROI: Barbut $300->$1.200 ve handle 2,2->1,6; Slot $800/$15->$1.000/$45;
    # Cark $1.000->$2.200 (handle 3,6 kalir) (T1 geri odeme 6-12 gece bandi).
    "streetCrapsTable": dict(price=1200, nightlyOperatingCost=0, capacity=6,
                             attraction=2, comfort=0, security=0, privacy=0,
                             handleFactor=1.6, houseEdgeDefault=1/12,
                             requiresDealer=True, breakable=False, minTier=1,
                             footprint="2x2"),
    "slotMachine": dict(price=1000, nightlyOperatingCost=45, capacity=1,
                        attraction=2, comfort=0, security=0, privacy=0,
                        handleFactor=7.5, houseEdgeDefault=0.10,
                        requiresDealer=False, breakable=True, minTier=1,
                        footprint="1x1"),
    "wheelOfFortune": dict(price=2200, nightlyOperatingCost=5, capacity=4,
                           attraction=3, comfort=0, security=0, privacy=0,
                           handleFactor=3.6, houseEdgeDefault=0.10,
                           requiresDealer=False, breakable=True, minTier=1,
                           footprint="2x2"),
    "rouletteTable": dict(price=3000, nightlyOperatingCost=0, capacity=6,
                          attraction=6, comfort=0, security=0, privacy=0,
                          handleFactor=9.5, houseEdgeDefault=1/37,
                          requiresDealer=True, breakable=True, minTier=2,
                          footprint="2x2"),
    "blackjackTable": dict(price=1500, nightlyOperatingCost=0, capacity=5,
                           attraction=4, comfort=0, security=0, privacy=0,
                           handleFactor=11.0, houseEdgeDefault=0.02,
                           requiresDealer=True, breakable=False, minTier=2,
                           footprint="2x2"),
    # BAL18-07: Crash $1.200->$900, Mines $1.000->$800 (T1 geri odeme <=12 gece).
    "crashMachine": dict(price=900, nightlyOperatingCost=20, capacity=1,
                         attraction=4, comfort=0, security=0, privacy=0,
                         handleFactor=9.5, houseEdgeDefault=0.05,
                         requiresDealer=False, breakable=True, minTier=2,
                         footprint="1x1"),
    "minesMachine": dict(price=800, nightlyOperatingCost=15, capacity=1,
                         attraction=3, comfort=0, security=0, privacy=0,
                         handleFactor=7.5, houseEdgeDefault=0.05,
                         requiresDealer=False, breakable=True, minTier=2,
                         footprint="1x1"),
    "videoPokerMachine": dict(price=900, nightlyOperatingCost=15, capacity=1,
                              attraction=2, comfort=0, security=0, privacy=0,
                              handleFactor=9.0, houseEdgeDefault=0.0556,
                              requiresDealer=False, breakable=True, minTier=3,
                              footprint="1x1"),
    "barCounter": dict(price=900, nightlyOperatingCost=5, capacity=0,
                       attraction=1, comfort=5, security=0, privacy=0,
                       handleFactor=0.0, houseEdgeDefault=0.0,
                       requiresDealer=False, breakable=False, minTier=1,
                       footprint="2x1"),
    "airConditioner": dict(price=700, nightlyOperatingCost=25, capacity=0,
                           attraction=0, comfort=6, security=0, privacy=0,
                           handleFactor=0.0, houseEdgeDefault=0.0,
                           requiresDealer=False, breakable=True, minTier=1,
                           footprint="1x1"),
    "seatSet": dict(price=400, nightlyOperatingCost=0, capacity=0,
                    attraction=0, comfort=3, security=0, privacy=0,
                    handleFactor=0.0, houseEdgeDefault=0.0,
                    requiresDealer=False, breakable=False, minTier=1,
                    footprint="2x1"),
    "chandelier": dict(price=1200, nightlyOperatingCost=10, capacity=0,
                       attraction=5, comfort=1, security=0, privacy=0,
                       handleFactor=0.0, houseEdgeDefault=0.0,
                       requiresDealer=False, breakable=False, minTier=1,
                       footprint="1x1"),
    "neonSign": dict(price=600, nightlyOperatingCost=10, capacity=0,
                     attraction=6, comfort=0, security=0, privacy=-4,
                     handleFactor=0.0, houseEdgeDefault=0.0,
                     requiresDealer=False, breakable=True, minTier=1,
                     footprint="1x1"),
    "plant": dict(price=150, nightlyOperatingCost=0, capacity=0,
                  attraction=1, comfort=1, security=0, privacy=0,
                  handleFactor=0.0, houseEdgeDefault=0.0,
                  requiresDealer=False, breakable=False, minTier=1,
                  footprint="1x1"),
    "painting": dict(price=300, nightlyOperatingCost=0, capacity=0,
                     attraction=2, comfort=1, security=0, privacy=0,
                     handleFactor=0.0, houseEdgeDefault=0.0,
                     requiresDealer=False, breakable=False, minTier=1,
                     footprint="1x1"),
    "rug": dict(price=500, nightlyOperatingCost=0, capacity=0,
                attraction=3, comfort=2, security=0, privacy=0,
                handleFactor=0.0, houseEdgeDefault=0.0,
                requiresDealer=False, breakable=False, minTier=1,
                footprint="1x1"),
    "securityCamera": dict(price=900, nightlyOperatingCost=10, capacity=0,
                           attraction=0, comfort=0, security=5, privacy=0,
                           handleFactor=0.0, houseEdgeDefault=0.0,
                           requiresDealer=False, breakable=True, minTier=1,
                           footprint="1x1"),
    "steelSafe": dict(price=1500, nightlyOperatingCost=0, capacity=0,
                      attraction=0, comfort=0, security=3, privacy=0,
                      handleFactor=0.0, houseEdgeDefault=0.0,
                      requiresDealer=False, breakable=False, minTier=1,
                      footprint="1x1"),
    "generator": dict(price=1200, nightlyOperatingCost=15, capacity=0,
                      attraction=0, comfort=0, security=0, privacy=0,
                      handleFactor=0.0, houseEdgeDefault=0.0,
                      requiresDealer=False, breakable=True, minTier=1,
                      footprint="1x1"),
    "jukebox": dict(price=800, nightlyOperatingCost=10, capacity=0,
                    attraction=3, comfort=2, security=0, privacy=0,
                    handleFactor=0.0, houseEdgeDefault=0.0,
                    requiresDealer=False, breakable=True, minTier=1,
                    footprint="1x1"),
}

# Musteri basina gecelik bahis hacmi tavani ($): butce x risk x hacim carpani
# bu degeri asamaz. Ozellikle balinanin tek gecede makinelerde cevirdigi
# tutari sinirlar (bkz. BALANCE.md bolum 5).
handleCapPerCustomer = {
    "hiLoTable": 800, "streetCrapsTable": 1500, "slotMachine": 2500,
    "wheelOfFortune": 2000, "rouletteTable": 5000, "blackjackTable": 6000,
    "crashMachine": 4000, "minesMachine": 4000, "videoPokerMachine": 4000,
}

# Kalite carpanalari (MASTER: ucuz ~%60 fiyat, luks ~2 kat)
qualityPriceMultiplier = {"cheap": 0.6, "standard": 1.0, "luxury": 2.0}
qualityEffectMultiplier = {"cheap": 0.7, "standard": 1.0, "luxury": 1.3}
durabilityDecayPerNight = {"cheap": 8, "standard": 4, "luxury": 2}
repairCostFractionOfPrice = 0.20
breakageThresholdDurability = 30

# ---------------------------------------------------------------- odalar
# setupCost: tek seferlik kurulum ($), rentIncreasePerNight ($/gece)
ROOMS = {
    "mainHall": dict(setupCost=0, rentIncreasePerNight=0, minTier=1),
    "facade": dict(setupCostByTier={1: 500, 2: 1500, 3: 3000},
                   rentIncreasePerNightByTier={1: 10, 2: 30, 3: 50},
                   privacyByTier={1: 5, 2: 10, 3: 15}, minTier=1),
    "toilet": dict(setupCost=600, rentIncreasePerNight=15, minTier=1,
                   comfort=4),
    "bar": dict(setupCost=1200, rentIncreasePerNight=25, minTier=1),  # BAL18-09: 40->25
    "slotSalon": dict(setupCost=2500, rentIncreasePerNight=80, minTier=2,
                     attraction=3),
    "cashOffice": dict(setupCost=2000, rentIncreasePerNight=30, minTier=2,
                       security=5),
    "hiddenEntrance": dict(setupCost=1800, rentIncreasePerNight=20, minTier=2,
                           privacy=8),
    "vipRoom": dict(setupCost=6000, rentIncreasePerNight=200, minTier=2),
    "stage": dict(setupCost=4000, rentIncreasePerNight=120, minTier=3,
                  attraction=10),
}

RENOVATIONS = {
    "trashPile": dict(costPerPile=30, minTier=1),  # aralik $20-$50
    "wallRepair": dict(cost=300, comfort=5, minTier=1),
    "flooring": dict(cost=400, attraction=4, minTier=1),
    "electrical": dict(cost=600, minTier=1),  # 2 makine sinirini kaldirir
    "plumbing": dict(cost=500, minTier=1),  # tuvaleti acar
    "paintAndSign": dict(cost=200, attraction=3, minTier=1),
}

# --------------------------------------------------------------- personel
# salaryRange: gecelik maas araligi ($) (MASTER tablosu).
# salaryBySkill: varsayilan stratejinin aday secimi icin ornek maaslar;
# gercek aday kartlari araligin icinden cekilir, yetenekle tam bagli degildir.
STAFF_ROLES = {
    "dealer": dict(salaryMin=30, salaryMax=80, minTier=1),
    "security": dict(salaryMin=40, salaryMax=90, minTier=1),
    "waiter": dict(salaryMin=20, salaryMax=45, minTier=1),
    "bartender": dict(salaryMin=25, salaryMax=60, minTier=1),  # D-05
    "technician": dict(salaryMin=35, salaryMax=70, minTier=1),  # D-05
    "cleaner": dict(salaryMin=15, salaryMax=30, minTier=1),
    "doorman": dict(salaryMin=30, salaryMax=60, minTier=2),
    "accountant": dict(salaryMin=60, salaryMax=120, minTier=2),
    "manager": dict(salaryMin=100, salaryMax=200, minTier=2),  # bkz D-12 notu
    "performer": dict(salaryMin=150, salaryMax=400, minTier=3),
}
dealerSalaryBySkill = {1: 30, 2: 38, 3: 50, 4: 62, 5: 65}
dealerLossRateBySkill = {1: 0.04, 2: 0.03, 3: 0.02, 4: 0.01, 5: 0.0}
# D-30 B: ilk mekanla gelen ucretsiz cirak krupiye (ise alim bedeli yok, Yetenek 1,
# gizli ozellik "Durust"; D-27: ilk 2 gece hirsizlik muafiyeti - simulasyonda hirsizlik
# modellenmedigi icin etkisi yoktur). Gecelik maas krupiye araliginin ($30-65) altindadir;
# kesin deger #216 (HE-44) tarafindan onerilir, burasi gecici varsayilandir.
# night_sim.py --apprentice-salary ile ezilir. 30 = eski davranis (Yetenek 1 krupiye maasi).
apprenticeSalary = 25
apprenticeSkill = 1
# D-03: 1. basamakta ilk gece net kar hedef araligi ($).
firstNightNetTargetMin = 20
firstNightNetTargetMax = 60
# Krupiye kaybi formulu: (5 - Yetenek) * dealerLossPerSkillPoint
dealerLossPerSkillPoint = 0.01
staffMoraleDropBelowThreshold = 30

# ------------------------------------------------------- memnuniyet / gece
satisfactionBase = 80.0
satisfactionFloor = 5.0
satisfactionCeiling = 95.0
comfortBonusPerPoint = 0.25
comfortBonusCap = 10.0
generosityBonusPerPercentPoint = 1.5
generosityBonusCap = 8.0
dealerSkillSatisfactionBonusPerPoint = 1.5  # (yetenek-3) ile carpilir
reputationChangeDivisor = 10.0  # itibar degisimi = (ort memnuniyet-50)/10

# Bar geliri: musteri basi brut harcamasi ve net payi (BAL18-09: 14->18, garson 1,25)
barGrossSpendPerCustomer = 18.0
barNetMarginFraction = 0.6
waiterBarMultiplier = 1.25

# ------------------------------------------------------------------- isi
heatTierBasePerNight = {1: 2.0, 2: 4.0, 3: 6.0}
heatPerRiggedItemPerNight = 6.0
heatPerThousandProfit = 1.0
heatPerFightOrPoliceIncident = "5-15 (olaya gore)"
heatBribeCashPerFiveHeat = 200  # her $200 -> -5 isi (iliski iyiyse $200 -> -7)
heatBribeGoodRelationCashPerSevenHeat = 200
cleanNightHeatDecay = -3.0  # hilesiz ve kavgasiz gecede
privacyHeatReductionPerPoint = 0.02
privacyHeatReductionCap = 0.50
raidHeatThreshold = 100
raidBribeCashFraction = 0.5  # baskinda nakdin yarisi
preventiveBribeHeatTrigger = 70  # varsayilan stratejinin onleyici ruzvet esigi

# ------------------------------------------------------------------- borc
# Banka: mekan sahibi sarti, mekan degerinin %50'si, %10 faiz, 7 gece taksit
bankLoanMaxFractionOfVenueValue = 0.50
bankLoanInterestRatePerTerm = 0.10  # donem basi (7 gece)
bankLoanTermNights = 7
bankLoanInstallments = 7
# Tefeci: sartsiz, %30 faiz, 5 gece
loanSharkInterestRatePerTerm = 0.30
loanSharkTermNights = 5
loanSharkInstallments = 5
# Kredi notu 0-100: zamaninda taksit +2, kacirilan taksit -6,
# paravan yukseltme basina +3 (bkz BALANCE.md bolum 7)
creditScoreMin = 0
creditScoreMax = 100
creditScoreOnTimePayment = 2
creditScoreOnMissedPayment = -6
creditScorePerFacadeUpgrade = 3
# Banka limiti = mekan degerinin %50'si * (0.5 + krediNotu/100)
bankLimitCreditScoreBase = 0.5
missedInstallmentsBeforeSeizure = 3  # ust uste 3 kacirma -> haciz (D-16 sirasi)
itemSaleFraction = 0.50  # esya satisinda degerinin %50'si

# -------------------------------------------------------------- tasinma
# D-12: 1->2 eski mekan degerin %60'ina satilir. 2->3'te mudur atanirsa
# mekan elde tutulur (pasif calisma), yoksa satis zorunludur.
earlyRelocationSaleFraction = 0.60
itemMovingCostFraction = 0.10  # esyalar yeni mekana %10 bedelle tasinir
# Pasif mekan onerisi (D-12): verimlilik, kira ve bakim paylari
passiveVenueEfficiency = 0.60
passiveVenueRentFraction = 1.0
passiveVenueUpkeepFraction = 0.30  # son aktif gecenin isletme giderinden pay
passiveVenueWageFraction = 0.40  # son aktif gecenin maas faturasindan pay
passiveVenueHeatFraction = 0.5  # taban isi artisi eski mekanda yari hizda
passiveVenueReputationEffect = 0.0
relocationHeatHalving = 0.5

# -------------------------------------------------------------- sokak fazi
# Basitlestirilmis sokak hilesi parametreleri (bkz BALANCE.md bolum 3)
streetHandsPerNight = 12
streetMaxHandsPerGame = 4  # Unity StreetGameRules.MaxHandsPerGamePerNight
cityMapUnlockCash = 500
streetBetFractionOfBankroll = 0.15
streetBetMin = 10
streetBetMax = 400
streetBetPerCoolPoint = 50  # Unity StreetGameRules.BetPerCoolPoint / BalanceConfigData.StreetBetPerCoolPoint
streetCheatSuccessChance = 0.72
streetCheatCatchChancePerAttempt = 0.04
streetCatchPenaltyStakeFraction = 0.25  # BAL18-04: ana paranin %25'i (MASTER %5)
# D-28 + BAL18-01: sokak Hi-Lo varyanti 2 adim tavanli; adim kenari 1 - sqrt(1,05)
# (tek adim ~%102,47, iki adim tam %105; eski sinirsiz zincirde (1,05)^k idi).
streetHiLoHouseEdge = 1.0 - (1.05 ** 0.5)
streetHiLoMaxSteps = 2               # HiLoSession street_standard zorunlu Cash Out
streetHighCardHouseEdge = -0.05      # yuksek kart; beraberlik iadesiyle RTP %105
streetShellPayoutMultiplier = 3.15   # uc kagit odemesi; RTP 3,15/3 = %105
streetCrapsSevenRefundFraction = 1.0  # sokak barbutunda yedide bahis tam iade (RTP %100)
# BAL18-03: kademeli Necmi odemesi: el basina $5, 6 elde tavan $30 (4 el=$20).
streetNightStipendCash = 30          # D-28: Necmi'nin ufak isleri tavan tutari
streetNightStipendMinHands = 6       # tavan icin el sayisi (kademeli: tutar*min(el,6)/6)
streetVenueReadyCash = 3000  # BAL18-12 acik: barbut $300->$1200 sonrasi esik yeniden hesaplanmali
# Sokak oyunlari bazinda hile zamanlamasi basarisi ve basarili hile basina
# yakalanma sansi (onerilen baslangic degerleri; tempo simulasyonu Hi-Lo'yu kullanir)
streetCheatSuccessByGame = {"hiLo": 0.72, "streetCraps": 0.75,
                            "threeCard": 0.60, "highCardFlip": 0.80}
streetCheatCatchChanceByGame = {"hiLo": 0.040, "streetCraps": 0.030,
                                "threeCard": 0.065, "highCardFlip": 0.025}
# BAL18-04: Shell gibi yuksek odemeli hilede yakalanma kazanc carpariyla olceklenir:
# 1 + (3,15 - 2) / 4 = 1,2875 (StreetNightCalculator.ShellPayoutRiskScale).
streetCatchShellPayoutScale = 1.2875
openingTrashPilesByTier = {1: 4, 2: 2, 3: 0}
machineItemKeys = ("slotMachine", "wheelOfFortune", "crashMachine",
                   "minesMachine", "videoPokerMachine")
machineLimitWithoutElectrical = 2
performerAttractionPerNight = 15
# Varsayilan stratejinin personel adaylari: rol -> (yetenek, gecelik maas)
defaultStaffHires = {
    "security": (3, 60),
    "waiter": (2, 32),
    "bartender": (3, 42),
    "technician": (3, 52),
    "cleaner": (2, 22),
    "doorman": (3, 45),
    "accountant": (3, 90),
    "manager": (4, 160),
    "performer": (4, 240),
}
accountantExpenseDiscountFraction = 0.05
fightDamageCash = 50

# Mini oyun RTP varsayilanlari (ayrinti BALANCE.md bolum 8 ve tools/balance/minigames_mc.py)
slotRtpDefault = 0.90
crashRtpDefault = 0.95
minesRtpDefault = 0.95
wheelRtpDefault = 0.90
blackjackPayoutDefault = "6:5"  # mekan ekonomisi varsayilani (Bolum 10.8); 3:2 "durust masa" secenegidir
