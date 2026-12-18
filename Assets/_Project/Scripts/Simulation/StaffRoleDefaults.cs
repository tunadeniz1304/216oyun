using System.Collections.Generic;
using HouseEdge.Core.Contracts;

namespace HouseEdge.Simulation
{
    // Sahip: WP5. 10 rolün varsayilan DTO tablosu (MASTER personel tablosu + D-05).
    // ScriptableObject asset'leri bu tablodan uretilir (bkz. Data/StaffRole.cs);
    // katalogda rol yoksa uretim bu tabloya duser (adapter, bkz. PR aciklamasi).
    public static class StaffRoleDefaults
    {
        public static List<StaffRoleData> GetAll()
        {
            return new List<StaffRoleData>
            {
                // D-27: krupiye maaş tavanı $80 -> $65.
                Make("dealer", StaffRoleKind.Dealer, "Dealer", 30, 65, false, RoomKind.None, 1, 1, true),
                Make("security", StaffRoleKind.Security, "Security", 40, 90, false, RoomKind.None, 1, 1, true),
                Make("waiter", StaffRoleKind.Waiter, "Waiter", 20, 45, false, RoomKind.None, 1, 1, true),
                // D-05: barmen Dalga 1'de; bar odasi gerekli.
                Make("bartender", StaffRoleKind.Bartender, "Bartender", 25, 60, true, RoomKind.Bar, 1, 1, true),
                // D-05: teknisyen bastan acik (milestone #6 kilidi yok).
                Make("technician", StaffRoleKind.Technician, "Technician", 35, 70, false, RoomKind.None, 1, 1, true),
                Make("cleaner", StaffRoleKind.Cleaner, "Cleaner", 15, 30, false, RoomKind.None, 1, 1, true),
                Make("doorman", StaffRoleKind.Doorman, "Doorman", 30, 60, false, RoomKind.None, 2, 2, false),
                Make("accountant", StaffRoleKind.Accountant, "Accountant", 60, 120, true, RoomKind.CashOffice, 2, 2, false),
                // D-12 + BAL18-06: mudur 2->3 gecisinde pasif mekani calistirir; BALANCE §6/§9
                // "en erken basamak 2" ile hizali olarak MinTier 3 -> 2.
                Make("manager", StaffRoleKind.Manager, "Manager", 100, 200, false, RoomKind.None, 2, 2, false),
                Make("artist", StaffRoleKind.Artist, "Artist", 150, 400, true, RoomKind.Stage, 3, 2, false),
            };
        }

        public static StaffRoleData GetByKind(StaffRoleKind kind)
        {
            List<StaffRoleData> all = GetAll();
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i].Kind == kind)
                {
                    return all[i];
                }
            }
            return null;
        }

        // GameState'te oyun dali (wave) alani yok; basamaktan turetilir (WP0'a oneri PR'da).
        public static int GameWaveForTier(int tier)
        {
            return tier <= 1 ? 1 : 2;
        }

        private static StaffRoleData Make(string id, StaffRoleKind kind, string displayNameEn,
            int wageMin, int wageMax, bool hasRequiredRoom, RoomKind requiredRoomKind,
            int minTier, int wave, bool isAvailableAtStart)
        {
            return new StaffRoleData
            {
                Id = id,
                Kind = kind,
                DisplayNameEn = displayNameEn,
                WageMin = wageMin,
                WageMax = wageMax,
                HasRequiredRoom = hasRequiredRoom,
                RequiredRoomKind = requiredRoomKind,
                MinTier = minTier,
                Wave = wave,
                IsAvailableAtStart = isAvailableAtStart,
            };
        }
    }
}
