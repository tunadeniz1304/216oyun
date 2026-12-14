using System.Collections.Generic;
using HouseEdge.Core.Contracts;

namespace HouseEdge.Simulation
{
    // Sahip: WP5. Gece simulatorune personel katkisi (saf, okuma-only snapshot).
    // WP2 NightSimulator bu degerleri kullanmali; bkz. PR entegrasyon notlari.
    public class StaffNightModifiers
    {
        public int WorkingStaffCount = 0;
        public int DealerCount = 0;
        public int SecurityCount = 0;
        public int WaiterCount = 0;
        public int BartenderCount = 0;
        public int TechnicianCount = 0;
        public int CleanerCount = 0;
        public int DoormanCount = 0;
        public int AccountantCount = 0;
        public int ManagerCount = 0;
        public int ArtistCount = 0;

        public float AverageDealerLossRatio = 0f;
        public float SecuritySuppressionRatio = 0f;   // kavga baskilama 0..1
        public float RobberySuppressionRatio = 0f;    // soygun baskilama 0..1
        public float BreakdownReductionRatio = 0f;    // ariza riski azalisi 0..1 (cap 0.6)
        public float DrinkRevenueMultiplier = 1f;
        public float ExpenseReductionRatio = 0f;      // muhasebeci, cap 0.15
        public int SatisfactionBonusPoints = 0;       // net (kabadayi cezasi dahil)
        public int AttractionBonusPoints = 0;         // sanatci
        public int ConcealmentBonusPoints = 0;        // muhasebeci
        public float InformantHeatPerNight = 0f;      // muhbir basina 3
        public float ManagerMoraleDropScale = 1f;     // calisan mudur varken 0.5
        public bool HasWorkingManager = false;
        public bool HasWorkingAccountant = false;
        public bool HasWorkingTechnician = false;

        public static StaffNightModifiers Compute(GameState state)
        {
            StaffNightModifiers m = new StaffNightModifiers();
            if (state == null || state.Staff == null)
            {
                return m;
            }

            List<StaffMemberState> working = GetWorkingStaff(state);
            m.WorkingStaffCount = working.Count;

            int dealerLossSumSkillCount = 0;
            float dealerLossSum = 0f;
            int securitySkillSum = 0;
            int bruiserSecurityCount = 0;
            int technicianSkillSum = 0;
            int bartenderSkillSum = 0;
            int accountantSkillSum = 0;
            int artistSkillSum = 0;
            int satisfaction = 0;

            for (int i = 0; i < working.Count; i++)
            {
                StaffMemberState s = working[i];
                int skill = Clamp(s.Skill, 1, 5);
                switch (s.RoleKind)
                {
                    case StaffRoleKind.Dealer:
                        m.DealerCount++;
                        dealerLossSum += GetDealerLossRatio(s);
                        dealerLossSumSkillCount++;
                        if (s.Morale < 30) satisfaction -= 2;
                        break;
                    case StaffRoleKind.Security:
                        m.SecurityCount++;
                        securitySkillSum += skill;
                        if (s.HiddenTrait == StaffTrait.Bruiser) bruiserSecurityCount++;
                        break;
                    case StaffRoleKind.Waiter:
                        m.WaiterCount++;
                        satisfaction += skill;
                        break;
                    case StaffRoleKind.Bartender:
                        m.BartenderCount++;
                        bartenderSkillSum += skill;
                        satisfaction += skill - 1;
                        break;
                    case StaffRoleKind.Technician:
                        m.TechnicianCount++;
                        technicianSkillSum += skill;
                        break;
                    case StaffRoleKind.Cleaner:
                        m.CleanerCount++;
                        satisfaction += 3;
                        break;
                    case StaffRoleKind.Doorman:
                        m.DoormanCount++;
                        break;
                    case StaffRoleKind.Accountant:
                        m.AccountantCount++;
                        accountantSkillSum += skill;
                        break;
                    case StaffRoleKind.Manager:
                        m.ManagerCount++;
                        break;
                    case StaffRoleKind.Artist:
                        m.ArtistCount++;
                        artistSkillSum += skill;
                        break;
                }

                if (s.HiddenTrait == StaffTrait.Informant)
                {
                    m.InformantHeatPerNight += 3f;
                }
                // Kabadayi faturayi bitirir ama musteriyi korkutur.
                if (s.HiddenTrait == StaffTrait.Bruiser && s.RoleKind == StaffRoleKind.Security)
                {
                    satisfaction -= 2;
                }
            }

            if (m.CleanerCount > 1)
            {
                satisfaction -= (m.CleanerCount - 1) * 2; // ikinci temizlikciden sonra azalan fayda
            }
            if (satisfaction > 20) satisfaction = 20;
            if (satisfaction < -10) satisfaction = -10;
            m.SatisfactionBonusPoints = satisfaction;

            if (dealerLossSumSkillCount > 0)
            {
                m.AverageDealerLossRatio = dealerLossSum / dealerLossSumSkillCount;
            }

            m.SecuritySuppressionRatio = Clamp01(securitySkillSum * 0.05f
                + m.DoormanCount * 0.08f + bruiserSecurityCount * 0.05f);
            m.RobberySuppressionRatio = Clamp01(securitySkillSum * 0.04f + m.DoormanCount * 0.06f);
            m.BreakdownReductionRatio = Clamp01(m.TechnicianCount * 0.06f + technicianSkillSum * 0.015f);
            if (m.BreakdownReductionRatio > 0.6f) m.BreakdownReductionRatio = 0.6f;

            float drink = 1f;
            if (m.BartenderCount > 0)
            {
                drink += (bartenderSkillSum - 2f * m.BartenderCount) * 0.06f;
            }
            drink += m.WaiterCount * 0.03f;
            if (drink > 1.5f) drink = 1.5f;
            if (drink < 0.8f) drink = 0.8f;
            m.DrinkRevenueMultiplier = drink;

            m.ExpenseReductionRatio = accountantSkillSum * 0.02f;
            if (m.ExpenseReductionRatio > 0.15f) m.ExpenseReductionRatio = 0.15f;
            m.ConcealmentBonusPoints = accountantSkillSum;
            m.AttractionBonusPoints = artistSkillSum * 2;

            m.HasWorkingManager = m.ManagerCount > 0;
            m.HasWorkingAccountant = m.AccountantCount > 0;
            m.HasWorkingTechnician = m.TechnicianCount > 0;
            m.ManagerMoraleDropScale = m.HasWorkingManager ? 0.5f : 1f;
            return m;
        }

        // ARCH §6.2: krupiye hatasi (5-Skill)*%2 + yorgunluk/moral/trait duzeltmesi.
        public static float GetDealerLossRatio(StaffMemberState member)
        {
            if (member == null)
            {
                return 0f;
            }
            float ratio = (5 - Clamp(member.Skill, 1, 5)) * 0.02f;
            if (member.HiddenTrait == StaffTrait.Eager) ratio -= 0.01f;
            if (member.HiddenTrait == StaffTrait.Lazy) ratio += 0.02f;
            if (member.Fatigue >= 80) ratio += 0.04f;
            if (member.Morale < 30) ratio += 0.03f;
            if (ratio < 0f) ratio = 0f;
            if (ratio > 0.25f) ratio = 0.25f;
            return ratio;
        }

        public static bool IsWorkingTonight(GameState state, StaffMemberState member)
        {
            if (member == null)
            {
                return false;
            }
            if (member.IsOnLeaveTonight)
            {
                return false;
            }
            if (state != null && state.TonightPlan != null && state.TonightPlan.StaffOnLeaveIds != null
                && !string.IsNullOrEmpty(member.StaffId)
                && state.TonightPlan.StaffOnLeaveIds.Contains(member.StaffId))
            {
                return false;
            }
            return true;
        }

        public static List<StaffMemberState> GetWorkingStaff(GameState state)
        {
            List<StaffMemberState> list = new List<StaffMemberState>();
            if (state == null || state.Staff == null)
            {
                return list;
            }
            for (int i = 0; i < state.Staff.Count; i++)
            {
                if (state.Staff[i] != null && IsWorkingTonight(state, state.Staff[i]))
                {
                    list.Add(state.Staff[i]);
                }
            }
            return list;
        }

        public static int CalculateWagesDue(GameState state)
        {
            int total = 0;
            if (state == null || state.Staff == null)
            {
                return 0;
            }
            for (int i = 0; i < state.Staff.Count; i++)
            {
                if (state.Staff[i] != null && state.Staff[i].WagePerNight > 0)
                {
                    total += state.Staff[i].WagePerNight;
                }
            }
            return total;
        }

        // D-12: mekanin atanmis muduru var mi? Kaynak VenueInstanceState.ManagerStaffId'dir,
        // uye uzerindeki AssignedVenueInstanceId aynasi da kabul edilir.
        public static bool HasAssignedManager(GameState state, string venueInstanceId)
        {
            if (state == null || state.Staff == null || string.IsNullOrEmpty(venueInstanceId))
            {
                return false;
            }
            VenueInstanceState venue = null;
            if (state.Venues != null)
            {
                for (int i = 0; i < state.Venues.Count; i++)
                {
                    if (state.Venues[i] != null && state.Venues[i].InstanceId == venueInstanceId)
                    {
                        venue = state.Venues[i];
                        break;
                    }
                }
            }
            for (int i = 0; i < state.Staff.Count; i++)
            {
                StaffMemberState s = state.Staff[i];
                if (s == null || s.RoleKind != StaffRoleKind.Manager)
                {
                    continue;
                }
                if (s.AssignedVenueInstanceId == venueInstanceId)
                {
                    return true;
                }
                if (venue != null && !string.IsNullOrEmpty(venue.ManagerStaffId) && s.StaffId == venue.ManagerStaffId)
                {
                    return true;
                }
            }
            return false;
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
