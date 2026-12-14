using System.Collections.Generic;
using HouseEdge.Core.Contracts;

namespace HouseEdge.Simulation
{
    // Sahip: WP5. Gece personel guncellemesi (ARCH §6.2).
    // ENTEGRASYON: Bu hesap nakdi kendisi dusurur (maas + hirsizlik).
    // WP2 NightSimulator.CompleteNight Wages/Theft kalemlerinde sonucu kullanmali,
    // ayni tutari ikinci kez dusmemeli. Isi (Informant) buradan YAZILMAZ;
    // WP2 StaffNightModifiers.InformantHeatPerNight'i uygular (tek yazar bkz. PR).
    public class StaffNightCalculator : IStaffNightCalculator
    {
        public StaffNightResult ApplyNight(GameState state, IContentCatalog catalog, IGameRandom rng)
        {
            StaffNightResult result = new StaffNightResult();
            if (state == null || state.Staff == null)
            {
                return result;
            }

            BalanceConfigData balance = catalog != null ? catalog.Balance : null;
            int lowMorale = (balance != null && balance.LowMoraleThreshold > 0) ? balance.LowMoraleThreshold : 30;
            int highFatigue = (balance != null && balance.HighFatigueThreshold > 0) ? balance.HighFatigueThreshold : 80;
            int leaveMin = (balance != null && balance.StaffLeaveIntervalMinNights > 0) ? balance.StaffLeaveIntervalMinNights : 4;
            int leaveMax = (balance != null && balance.StaffLeaveIntervalMaxNights >= leaveMin) ? balance.StaffLeaveIntervalMaxNights : leaveMin;
            if (leaveMax < leaveMin) leaveMax = leaveMin;

            float moraleDropScale = StaffNightModifiers.Compute(state).ManagerMoraleDropScale;
            List<StaffMemberState> snapshot = new List<StaffMemberState>(state.Staff);
            List<StaffMemberState> resigned = new List<StaffMemberState>();

            for (int i = 0; i < snapshot.Count; i++)
            {
                StaffMemberState member = snapshot[i];
                if (member == null)
                {
                    continue;
                }
                member.Skill = Clamp(member.Skill, 1, 5);
                member.Loyalty = Clamp(member.Loyalty, 1, 5);
                member.Morale = Clamp(member.Morale, 0, 100);
                member.Fatigue = Clamp(member.Fatigue, 0, 100);
                if (member.WagePerNight < 0) member.WagePerNight = 0;

                bool onLeave = !StaffNightModifiers.IsWorkingTonight(state, member);
                member.NightsEmployed++;

                // 1) Hirsizlik: gece kasadan (maastan once). Eli uzun yuksek risk, Durust sifir.
                int theft = RollTheft(state, member, rng, lowMorale);
                if (theft > 0 && state.Resources != null)
                {
                    int available = state.Resources.Cash > 0 ? state.Resources.Cash : 0;
                    if (theft > available) theft = available;
                    state.Resources.Cash -= theft;
                    result.TheftAmount += theft;
                }

                // 2) Maas: nakit yetmezse odenmez (izinli personel de maasli; bkz. PR notu).
                result.WagesDue += member.WagePerNight;
                bool paid = false;
                if (state.Resources != null && state.Resources.Cash >= member.WagePerNight)
                {
                    state.Resources.Cash -= member.WagePerNight;
                    result.WagesPaid += member.WagePerNight;
                    if (state.Career != null)
                    {
                        state.Career.TotalWagesPaid += member.WagePerNight;
                    }
                    paid = true;
                }
                else if (member.WagePerNight == 0)
                {
                    paid = true;
                }
                if (!paid && !string.IsNullOrEmpty(member.StaffId))
                {
                    result.UnpaidStaffIds.Add(member.StaffId);
                }

                // 3) Moral / yorgunluk / sadakat.
                if (onLeave)
                {
                    member.Fatigue = 0;
                    member.ConsecutiveNightsWorked = 0;
                    member.IsOnLeaveTonight = false;
                    member.LeaveRequested = false;
                    member.Morale += paid ? 2 : (int)(-5 * moraleDropScale);
                }
                else
                {
                    member.ConsecutiveNightsWorked++;
                    member.Fatigue += FatigueGain(member);

                    int moraleDelta;
                    if (paid)
                    {
                        moraleDelta = 4;
                    }
                    else
                    {
                        int drop = member.HiddenTrait == StaffTrait.Honest ? 8 : 12;
                        moraleDelta = (int)(-drop * moraleDropScale);
                    }
                    if (member.LeaveRequested)
                    {
                        moraleDelta -= 8; // izin istegi yok sayildi
                    }
                    if (member.Fatigue >= highFatigue)
                    {
                        moraleDelta -= 5;
                    }
                    if (state.Resources != null)
                    {
                        if (state.Resources.TonightSatisfaction >= 60f) moraleDelta += 2;
                        else if (state.Resources.TonightSatisfaction <= 35f) moraleDelta -= 3;
                    }
                    if (member.HiddenTrait == StaffTrait.Eager && RollBool(rng, 0.25f))
                    {
                        if (member.Skill < 5) member.Skill++;
                        moraleDelta += 1;
                    }
                    member.Morale += moraleDelta;
                }

                if (!paid)
                {
                    if (member.Loyalty > 1) member.Loyalty--;
                }
                else if (member.Morale >= 85 && member.Loyalty < 5)
                {
                    member.Loyalty++;
                }

                member.Morale = Clamp(member.Morale, 0, 100);
                member.Fatigue = Clamp(member.Fatigue, 0, 100);

                // 4) Gizli ozellik aciklanma: ise alimdan 2-4 gece sonra, StaffId'den deterministik.
                if (!member.TraitRevealed && member.HiddenTrait != StaffTrait.Unknown)
                {
                    int revealNight = 2 + (StaffGenerator.StableHash(member.StaffId) % 3);
                    if (member.NightsEmployed >= revealNight)
                    {
                        member.TraitRevealed = true;
                        if (!string.IsNullOrEmpty(member.StaffId))
                        {
                            result.TraitRevealedStaffIds.Add(member.StaffId);
                        }
                    }
                }

                // 5) Izin istegi: her calisan ~4-5 gecede bir.
                if (!onLeave && !member.LeaveRequested)
                {
                    int interval = GetLeaveInterval(member.StaffId, leaveMin, leaveMax);
                    if (member.ConsecutiveNightsWorked >= interval)
                    {
                        member.LeaveRequested = true;
                        if (!string.IsNullOrEmpty(member.StaffId))
                        {
                            result.LeaveRequestedStaffIds.Add(member.StaffId);
                        }
                    }
                }

                // 6) Istifa: dusuk moral + odenmemis maas + dusuk sadakat riski artirir.
                float resignChance = CalculateResignChance(member, paid, lowMorale);
                if (resignChance > 0f && RollBool(rng, resignChance))
                {
                    resigned.Add(member);
                    if (!string.IsNullOrEmpty(member.StaffId))
                    {
                        result.ResignedStaffIds.Add(member.StaffId);
                    }
                }
            }

            for (int i = 0; i < resigned.Count; i++)
            {
                state.Staff.Remove(resigned[i]);
                ClearAssignments(state, resigned[i].StaffId);
            }

            // Bu geceki izin plani tukendi; sonraki gece plan fazinda yeniden kurulur.
            if (state.TonightPlan != null && state.TonightPlan.StaffOnLeaveIds != null)
            {
                state.TonightPlan.StaffOnLeaveIds.Clear();
            }

            return result;
        }

        public static int GetLeaveInterval(string staffId, int minNights, int maxNights)
        {
            if (minNights < 1) minNights = 1;
            if (maxNights < minNights) maxNights = minNights;
            if (maxNights == minNights) return minNights;
            return minNights + (StaffGenerator.StableHash(staffId + "|leave") % (maxNights - minNights + 1));
        }

        public static float CalculateResignChance(StaffMemberState member, bool paid, int lowMoraleThreshold)
        {
            if (member == null)
            {
                return 0f;
            }
            float chance = 0f;
            if (member.Morale < lowMoraleThreshold)
            {
                chance += (lowMoraleThreshold - member.Morale) / 100f;
            }
            if (!paid)
            {
                chance += 0.12f;
            }
            chance += (5 - Clamp(member.Loyalty, 1, 5)) * 0.02f;
            if (chance > 0.6f) chance = 0.6f;
            return chance;
        }

        private static int RollTheft(GameState state, StaffMemberState member, IGameRandom rng, int lowMorale)
        {
            if (rng == null || member.WagePerNight <= 0)
            {
                return 0;
            }
            if (!StaffNightModifiers.IsWorkingTonight(state, member))
            {
                return 0;
            }
            float chance = 0f;
            if (member.HiddenTrait == StaffTrait.LightFingers)
            {
                chance = 0.18f + (5 - Clamp(member.Loyalty, 1, 5)) * 0.05f;
                if (member.Morale < lowMorale) chance += 0.12f;
                if (state.Resources != null && state.Resources.Cash < member.WagePerNight) chance += 0.15f;
            }
            else
            {
                return 0; // Honest / Unknown dahil digerleri kasadan calmaz
            }
            if (!rng.NextBool(Clamp01(chance)))
            {
                return 0;
            }
            int percent = rng.NextInt(30, 71);
            int amount = member.WagePerNight * percent / 100;
            return amount < 1 ? 1 : amount;
        }

        private static int FatigueGain(StaffMemberState member)
        {
            int gain;
            switch (member.RoleKind)
            {
                case StaffRoleKind.Security: gain = 22; break;
                case StaffRoleKind.Cleaner: gain = 20; break;
                case StaffRoleKind.Artist: gain = 20; break;
                case StaffRoleKind.Waiter: gain = 16; break;
                case StaffRoleKind.Bartender: gain = 16; break;
                case StaffRoleKind.Doorman: gain = 18; break;
                case StaffRoleKind.Accountant: gain = 10; break;
                case StaffRoleKind.Manager: gain = 10; break;
                default: gain = 18; break; // Dealer + Technician
            }
            if (member.HiddenTrait == StaffTrait.Lazy) gain += 10;
            if (member.HiddenTrait == StaffTrait.Eager) gain -= 4;
            if (member.HiddenTrait == StaffTrait.Bruiser && member.RoleKind == StaffRoleKind.Security) gain += 4;
            return gain < 5 ? 5 : gain;
        }

        private static void ClearAssignments(GameState state, string staffId)
        {
            if (state == null || string.IsNullOrEmpty(staffId) || state.Venues == null)
            {
                return;
            }
            for (int v = 0; v < state.Venues.Count; v++)
            {
                VenueInstanceState venue = state.Venues[v];
                if (venue == null) continue;
                if (venue.ManagerStaffId == staffId) venue.ManagerStaffId = "";
                if (venue.Rooms == null) continue;
                for (int r = 0; r < venue.Rooms.Count; r++)
                {
                    RoomInstanceState room = venue.Rooms[r];
                    if (room == null || room.Placements == null) continue;
                    for (int p = 0; p < room.Placements.Count; p++)
                    {
                        if (room.Placements[p] != null && room.Placements[p].AssignedDealerStaffId == staffId)
                        {
                            room.Placements[p].AssignedDealerStaffId = "";
                        }
                    }
                }
            }
        }

        private static bool RollBool(IGameRandom rng, float chance)
        {
            return rng != null && chance > 0f && rng.NextBool(Clamp01(chance));
        }

        private static int Clamp(int value, int min, int max)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }

        private static float Clamp01(float value)
        {
            if (value < 0f) return 0f;
            if (value > 1f) return 1f;
            return value;
        }
    }
}
