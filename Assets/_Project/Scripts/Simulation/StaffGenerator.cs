using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;

namespace HouseEdge.Simulation
{
    // Sahip: WP5. Aday uretimi (ARCHITECTURE §3.5, §6.2). Yalnizca IGameRandom kullanir;
    // ayni rng akisi + ayni state => ayni adaylar (determinizm).
    public class StaffGenerator : IStaffGenerator
    {
        // 1980'ler hissi, Ingilizce/yerel-uyumlu isim havuzu (D-18 oyun metni).
        private static readonly string[] FirstNames =
        {
            "Michael", "David", "James", "Robert", "John", "Richard", "Karen", "Lisa",
            "Sarah", "Maria", "Mehmet", "Mustafa", "Ahmet", "Elif", "Zeynep", "Deniz",
            "Elena", "Marco", "Victor", "Nadia", "Omar", "Rosa", "Anton", "Greta",
            "Felix", "Igor", "Anna", "Peter", "Olga", "Hassan",
        };

        private static readonly string[] LastNames =
        {
            "Miller", "Carter", "Novak", "Rossi", "Kaya", "Yilmaz", "Demir", "Sahin",
            "Weber", "Kovacs", "Petrov", "Garcia", "Smith", "Brown", "Wilson", "Taylor",
            "Ahmed", "Haddad", "Moreau", "Larsen", "Costa", "Ricci", "Arslan", "Balkan",
        };

        public IReadOnlyList<StaffCandidateState> GenerateCandidates(
            GameState state, IContentCatalog catalog, IGameRandom rng, int count)
        {
            List<StaffCandidateState> result = new List<StaffCandidateState>();
            if (state == null || catalog == null || rng == null)
            {
                return result;
            }

            if (count <= 0)
            {
                count = (catalog.Balance != null && catalog.Balance.CandidateCountDefault > 0)
                    ? catalog.Balance.CandidateCountDefault
                    : 3;
            }

            // Sokak fazinda personel uretimi yok (ARCH §3.5-1).
            if (state.CurrentMode == NightMode.Street)
            {
                return result;
            }

            VenueInstanceState venue = FindActiveVenue(state);
            if (venue == null)
            {
                return result;
            }

            int tier = (int)venue.Tier;
            if (tier < 1)
            {
                tier = 1;
            }
            int currentWave = StaffRoleDefaults.GameWaveForTier(tier);

            List<StaffRoleData> eligible = GetEligibleRoles(catalog, venue, tier, currentWave);
            if (eligible.Count == 0)
            {
                return result;
            }

            // The first staffed table should not require repeated candidate refreshes.
            StaffRoleData firstDealer = null;
            if (venue.Tier == VenueTier.Tier1 && count >= 2
                && !state.Staff.Exists(member => member != null && member.RoleKind == StaffRoleKind.Dealer)
                && venue.Rooms.Exists(room => room != null && room.Placements.Exists(
                    placement => VenueSnapshotCalculator.PlacementRequiresDealer(placement, catalog))))
            {
                firstDealer = eligible.Find(role => role.Kind == StaffRoleKind.Dealer);
            }

            HashSet<string> usedNames = new HashSet<string>();
            for (int i = 0; i < count; i++)
            {
                StaffRoleData role = i == 0 && firstDealer != null ? firstDealer : PickRole(eligible, rng);
                int skill = RollSkill(rng, tier, state.Secondary != null ? state.Secondary.Prestige : 0);
                int loyalty = RollLoyalty(rng);

                StaffCandidateState candidate = new StaffCandidateState
                {
                    CandidateId = "cand_n" + state.NightNumber + "_" + role.Id + "_" + i + "_"
                                  + rng.NextInt(0, 100000000).ToString("D8"),
                    RoleDefinitionId = role.Id,
                    RoleKind = role.Kind,
                    DisplayName = PickName(rng, usedNames),
                    Skill = skill,
                    Loyalty = loyalty,
                    WagePerNight = CalculateWage(role, skill, loyalty),
                    HiddenTrait = PickTrait(role.Kind, rng),
                    GeneratedNight = state.NightNumber,
                };
                result.Add(candidate);
            }

            return result;
        }

        // ARCH §3.5-4 formulu: yetenek agirlikli, rol araligina clamp.
        public static int CalculateWage(StaffRoleData role, int skill, int loyalty)
        {
            if (role == null)
            {
                return 0;
            }
            int wageMin = role.WageMin;
            int wageMax = role.WageMax;
            if (wageMax < wageMin)
            {
                wageMax = wageMin;
            }
            float factor = 0.7f * Clamp01((Clamp(skill, 1, 5) - 1) / 4f)
                         + 0.3f * Clamp01((Clamp(loyalty, 1, 5) - 1) / 4f);
            int wage = (int)Math.Round(wageMin + (wageMax - wageMin) * factor);
            if (wage < wageMin) wage = wageMin;
            if (wage > wageMax) wage = wageMax;
            return wage;
        }

        // Rol bazli gizli ozellik havuzu (esit agirlik). Unknown adayda gorulmez.
        public static IReadOnlyList<StaffTrait> GetTraitPool(StaffRoleKind kind)
        {
            switch (kind)
            {
                case StaffRoleKind.Dealer:
                    return new[] { StaffTrait.Honest, StaffTrait.LightFingers, StaffTrait.Eager, StaffTrait.Lazy };
                case StaffRoleKind.Security:
                    return new[] { StaffTrait.Bruiser, StaffTrait.Honest, StaffTrait.Eager, StaffTrait.LightFingers };
                case StaffRoleKind.Waiter:
                    return new[] { StaffTrait.Honest, StaffTrait.Eager, StaffTrait.Lazy, StaffTrait.LightFingers };
                case StaffRoleKind.Bartender:
                    return new[] { StaffTrait.Honest, StaffTrait.LightFingers, StaffTrait.Eager, StaffTrait.Informant };
                case StaffRoleKind.Technician:
                    return new[] { StaffTrait.Honest, StaffTrait.Eager, StaffTrait.Lazy };
                case StaffRoleKind.Cleaner:
                    return new[] { StaffTrait.Honest, StaffTrait.Eager, StaffTrait.Lazy };
                case StaffRoleKind.Doorman:
                    return new[] { StaffTrait.Bruiser, StaffTrait.Honest, StaffTrait.Informant };
                case StaffRoleKind.Accountant:
                    return new[] { StaffTrait.Honest, StaffTrait.LightFingers, StaffTrait.Informant };
                case StaffRoleKind.Manager:
                    return new[] { StaffTrait.Honest, StaffTrait.Eager, StaffTrait.Lazy, StaffTrait.Informant };
                case StaffRoleKind.Artist:
                    return new[] { StaffTrait.Eager, StaffTrait.Lazy, StaffTrait.Honest };
                default:
                    return new[] { StaffTrait.Honest, StaffTrait.Eager, StaffTrait.Lazy };
            }
        }

        public static StaffTrait PickTrait(StaffRoleKind kind, IGameRandom rng)
        {
            IReadOnlyList<StaffTrait> pool = GetTraitPool(kind);
            return pool[rng.NextInt(0, pool.Count)];
        }

        // Deterministik ozellik/izin esik tureti; surec-bagimsiz (string GetHashCode kullanilmaz).
        public static int StableHash(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return 0;
            }
            unchecked
            {
                int hash = 17;
                for (int i = 0; i < value.Length; i++)
                {
                    hash = hash * 31 + value[i];
                }
                return hash & 0x7fffffff;
            }
        }

        public static VenueInstanceState FindActiveVenue(GameState state)
        {
            if (state == null || state.Venues == null)
            {
                return null;
            }
            if (!string.IsNullOrEmpty(state.ActiveVenueInstanceId))
            {
                for (int i = 0; i < state.Venues.Count; i++)
                {
                    if (state.Venues[i] != null && state.Venues[i].InstanceId == state.ActiveVenueInstanceId)
                    {
                        return state.Venues[i];
                    }
                }
            }
            for (int i = 0; i < state.Venues.Count; i++)
            {
                if (state.Venues[i] != null && state.Venues[i].Status == VenueStatus.Active)
                {
                    return state.Venues[i];
                }
            }
            return null;
        }

        private static List<StaffRoleData> GetEligibleRoles(
            IContentCatalog catalog, VenueInstanceState venue, int tier, int currentWave)
        {
            List<StaffRoleData> source = new List<StaffRoleData>();
            if (catalog.StaffRoles != null)
            {
                for (int i = 0; i < catalog.StaffRoles.Count; i++)
                {
                    if (catalog.StaffRoles[i] != null)
                    {
                        source.Add(catalog.StaffRoles[i]);
                    }
                }
            }
            // Katalogda rol baglanmamisssa varsayilan tabloya dus (WP1 ContentCatalog adapter notu PR'da).
            if (source.Count == 0)
            {
                source = StaffRoleDefaults.GetAll();
            }

            List<StaffRoleData> eligible = new List<StaffRoleData>();
            for (int i = 0; i < source.Count; i++)
            {
                StaffRoleData role = source[i];
                int wave = role.Wave <= 0 ? 1 : role.Wave;
                int minTier = role.MinTier <= 0 ? 1 : role.MinTier;
                if (wave > currentWave || minTier > tier)
                {
                    continue;
                }
                if (!HasRequiredRoom(role, venue))
                {
                    continue;
                }
                eligible.Add(role);
            }
            return eligible;
        }

        private static bool HasRequiredRoom(StaffRoleData role, VenueInstanceState venue)
        {
            if (!role.HasRequiredRoom)
            {
                return true;
            }
            // Gerekli oda yoksa rol gelmez (ARCH §3.5-1); oda listesi bos/null ise
            // mekanda gerekli oda yok demektir (gevsek kapi uygulanmaz).
            if (venue == null || venue.Rooms == null)
            {
                return false;
            }
            for (int i = 0; i < venue.Rooms.Count; i++)
            {
                if (venue.Rooms[i] != null && venue.Rooms[i].Kind == role.RequiredRoomKind)
                {
                    return true;
                }
            }
            return false;
        }

        private static StaffRoleData PickRole(List<StaffRoleData> eligible, IGameRandom rng)
        {
            float total = 0f;
            for (int i = 0; i < eligible.Count; i++)
            {
                total += RoleWeight(eligible[i].Kind);
            }
            float roll = rng.NextFloat() * total;
            for (int i = 0; i < eligible.Count; i++)
            {
                roll -= RoleWeight(eligible[i].Kind);
                if (roll <= 0f)
                {
                    return eligible[i];
                }
            }
            return eligible[eligible.Count - 1];
        }

        private static float RoleWeight(StaffRoleKind kind)
        {
            switch (kind)
            {
                case StaffRoleKind.Dealer: return 30f;
                case StaffRoleKind.Security: return 15f;
                case StaffRoleKind.Waiter: return 15f;
                case StaffRoleKind.Bartender: return 12f;
                case StaffRoleKind.Technician: return 12f;
                case StaffRoleKind.Cleaner: return 8f;
                case StaffRoleKind.Doorman: return 10f;
                case StaffRoleKind.Accountant: return 8f;
                case StaffRoleKind.Manager: return 5f;
                case StaffRoleKind.Artist: return 5f;
                default: return 5f;
            }
        }

        private static int RollSkill(IGameRandom rng, int tier, int prestige)
        {
            // Basamak/prestij yukselince ortalama yetenek artar (ARCH §3.5-3 monotonluk).
            float[] weights = { 28f, 28f, 22f, 14f, 8f };
            if (tier >= 2)
            {
                weights = new[] { 22f, 24f, 22f, 18f, 14f };
            }
            if (tier >= 3)
            {
                weights = new[] { 18f, 22f, 22f, 20f, 18f };
            }
            if (prestige >= 300)
            {
                weights[0] -= 4f; weights[3] += 2f; weights[4] += 2f;
            }
            else if (prestige >= 100)
            {
                weights[0] -= 2f; weights[4] += 2f;
            }
            return WeightedPick(rng, weights);
        }

        private static int RollLoyalty(IGameRandom rng)
        {
            return WeightedPick(rng, new[] { 18f, 26f, 26f, 18f, 12f });
        }

        private static int WeightedPick(IGameRandom rng, float[] weights)
        {
            float total = 0f;
            for (int i = 0; i < weights.Length; i++)
            {
                if (weights[i] > 2f) total += weights[i]; else total += 2f;
            }
            float roll = rng.NextFloat() * total;
            for (int i = 0; i < weights.Length; i++)
            {
                roll -= weights[i] > 2f ? weights[i] : 2f;
                if (roll <= 0f)
                {
                    return i + 1;
                }
            }
            return weights.Length;
        }

        private static string PickName(IGameRandom rng, HashSet<string> usedNames)
        {
            for (int attempt = 0; attempt < 24; attempt++)
            {
                string first = FirstNames[rng.NextInt(0, FirstNames.Length)];
                string last = LastNames[rng.NextInt(0, LastNames.Length)];
                string full = first + " " + last;
                if (usedNames.Add(full))
                {
                    return full;
                }
            }
            // Havuz tekrarina dustu: tum birlesimlerde deterministik sirayla
            // kullanilmayani ara (parti ici tekrar garantisi korunur).
            int total = FirstNames.Length * LastNames.Length;
            int start = (usedNames.Count * 31) % total;
            for (int i = 0; i < total; i++)
            {
                int idx = (start + i) % total;
                string name = FirstNames[idx % FirstNames.Length] + " " + LastNames[idx / FirstNames.Length];
                if (usedNames.Add(name))
                {
                    return name;
                }
            }
            // Havuz tamamen doldu (aday sayisi havuzu asti); sira disi ad mumkun degil,
            // ama bu yol pratikte cagrilmaz: son carenin adi deterministik dondur.
            return FirstNames[0] + " " + LastNames[0];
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
