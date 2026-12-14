using System;

namespace HouseEdge.Core.Contracts
{
    [Serializable]
    public class StaffMemberState
    {
        public string StaffId = "";
        public string RoleDefinitionId = "";
        public StaffRoleKind RoleKind = StaffRoleKind.Dealer;
        public string DisplayName = "";
        public int Skill = 3;
        public int Loyalty = 3;
        public int WagePerNight = 30;
        public int Morale = 70;
        public int Fatigue = 0;
        public StaffTrait HiddenTrait = StaffTrait.Unknown;
        public bool TraitRevealed = false;
        public bool IsOnLeaveTonight = false;
        public bool LeaveRequested = false;
        public int NightsEmployed = 0;
        public int ConsecutiveNightsWorked = 0;
        public string AssignedVenueInstanceId = "";
        public string AssignedPlacementId = "";
    }

    [Serializable]
    public class StaffCandidateState
    {
        public string CandidateId = "";
        public string RoleDefinitionId = "";
        public StaffRoleKind RoleKind = StaffRoleKind.Dealer;
        public string DisplayName = "";
        public int Skill = 3;
        public int Loyalty = 3;
        public int WagePerNight = 30;
        public StaffTrait HiddenTrait = StaffTrait.Unknown;
        public int GeneratedNight = 0;
    }
}
