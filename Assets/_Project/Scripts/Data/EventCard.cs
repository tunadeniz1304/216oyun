using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using UnityEngine;

namespace HouseEdge.Data
{
    // EventCard ScriptableObject (§3.6). Dalga 1 anlik + Dalga 2 karar olaylari
    // ayni sinifla tasinir; tur Kind ile belirlenir.
    //
    // Choices (sozlesme DTO listesi) yaninda ExtendedChoices kayipsiz tam
    // paketi tutar; motor ExtendedChoices kullanir, ToData() sozlesme DTO'sunu
    // en-iyi-caba ile doldurur (bkz. EventsDefinitionMapper notu).
    [CreateAssetMenu(fileName = "EventCard", menuName = "House Edge/Events/EventCard")]
    public class EventCard : ScriptableObject
    {
        public string Id = "";
        public string Category = "";
        public string TitleEn = "";
        public string BodyEn = "";
        public string DescriptionEn = "";
        public string SpeakerNameEn = "";
        public string PortraitId = "";
        public string IconId = "";

        // Sunum alanlari (DTO'ya gitmez): iconKey/portraitKey'den
        // ContentAssetGenerator tarafindan baglanir (idempotent,
        // dosya yoksa mevcut referans korunur). InstantEventBar anlik
        // olayda IconSprite'i 96x96 kare butonda gosterir; sprite yoksa
        // metin yedegine duser.
        public Sprite IconSprite;
        public Sprite PortraitSprite;
        public string ActionLabelEn = "";
        public string DesignNote = "";

        public EventKind Kind = EventKind.Decision;
        public EventSpawnTiming Timing = EventSpawnTiming.BetweenNights;
        public IncidentKind Incident = IncidentKind.None;
        public int Wave = 2;
        public int MinTier = 1;
        public int MaxTier = 3;
        public float Weight = 1f;
        public int CooldownNights = 0;

        public EventConditionData Condition = new EventConditionData();
        public List<EventChoiceData> Choices = new List<EventChoiceData>();
        public List<ExtendedEventChoiceData> ExtendedChoices = new List<ExtendedEventChoiceData>();

        public EventEffectBundleData ActionEffects = null;
        public EventEffectBundleData IgnoredEffects = null;
        public EventEffectBundleData AutoEffects = null;

        public bool HasTargetItemCategory = false;
        public ItemCategory TargetItemCategory = ItemCategory.None;
        public GameKind TargetGameKind = GameKind.None;
        public bool HasAutoResolveStaffRole = false;
        public StaffRoleKind AutoResolveStaffRoleKind = StaffRoleKind.Technician;
        public string AutoResolveStaffRoleKey = "";
        public string AutoResolveItemKey = "";
        public string EscalatesToEventId = "";
        public float EscalationSeconds = -1f;
        public bool HasEscalatesAfterNights = false;
        public int EscalatesAfterNights = 0;
        public string EscalationNoteEn = "";

        public EventDefinitionData ToData()
        {
            return EventsDefinitionMapper.ToContractData(ToExtData());
        }

        public ExtendedEventDefinitionData ToExtData()
        {
            ExtendedEventDefinitionData ext = new ExtendedEventDefinitionData();
            ext.Id = Id;
            ext.Category = Category;
            ext.TitleEn = TitleEn;
            ext.BodyEn = BodyEn;
            ext.DescriptionEn = DescriptionEn;
            ext.SpeakerNameEn = SpeakerNameEn;
            ext.PortraitId = PortraitId;
            ext.IconId = IconId;
            ext.ActionLabelEn = ActionLabelEn;
            ext.DesignNote = DesignNote;
            ext.Kind = Kind;
            ext.Timing = Timing;
            ext.Incident = Incident;
            ext.Wave = Wave;
            ext.MinTier = MinTier;
            ext.MaxTier = MaxTier;
            ext.Weight = Weight;
            ext.CooldownNights = CooldownNights;
            ext.Condition = Condition ?? new EventConditionData();
            ext.ActionEffects = ActionEffects;
            ext.IgnoredEffects = IgnoredEffects;
            ext.AutoEffects = AutoEffects;
            ext.HasTargetItemCategory = HasTargetItemCategory;
            ext.TargetItemCategory = TargetItemCategory;
            ext.TargetGameKind = TargetGameKind;
            ext.HasAutoResolveStaffRole = HasAutoResolveStaffRole;
            ext.AutoResolveStaffRoleKind = AutoResolveStaffRoleKind;
            ext.AutoResolveStaffRoleKey = AutoResolveStaffRoleKey;
            ext.AutoResolveItemKey = AutoResolveItemKey;
            ext.EscalatesToEventId = EscalatesToEventId;
            ext.EscalationSeconds = EscalationSeconds;
            ext.HasEscalatesAfterNights = HasEscalatesAfterNights;
            ext.EscalatesAfterNights = EscalatesAfterNights;
            ext.EscalationNoteEn = EscalationNoteEn;

            if (ExtendedChoices != null && ExtendedChoices.Count > 0)
            {
                ext.Choices = ExtendedChoices;
            }
            else if (Choices != null && Choices.Count > 0)
            {
                ext.Choices = new List<ExtendedEventChoiceData>();
                for (int i = 0; i < Choices.Count; i++)
                {
                    EventChoiceData source = Choices[i];
                    if (source == null)
                    {
                        continue;
                    }
                    ExtendedEventChoiceData choice = new ExtendedEventChoiceData();
                    choice.Id = source.Id;
                    choice.LabelEn = source.LabelEn;
                    choice.OutcomeTextEn = source.OutcomeTextEn ?? "";
                    choice.HasSuccessChance = source.HasSuccessChance;
                    choice.SuccessChance = source.SuccessChance;
                    choice.Effects = EventsDefinitionMapper.BundleFromContractEffects(source.Effects);
                    if (!string.IsNullOrEmpty(source.SetFlagKey) && source.SetFlagValue)
                    {
                        choice.Effects.FlagsSet.Add(source.SetFlagKey);
                    }
                    ext.Choices.Add(choice);
                }
                if (Kind == EventKind.Instant && ext.Choices.Count > 0 && ActionEffects == null)
                {
                    ext.ActionLabelEn = ext.Choices[0].LabelEn;
                    ext.ActionEffects = ext.Choices[0].Effects;
                }
            }
            else
            {
                ext.Choices = new List<ExtendedEventChoiceData>();
            }
            return ext;
        }

        public void ApplyExtData(ExtendedEventDefinitionData ext)
        {
            if (ext == null)
            {
                return;
            }
            Id = ext.Id;
            Category = ext.Category;
            TitleEn = ext.TitleEn;
            BodyEn = ext.BodyEn;
            DescriptionEn = ext.DescriptionEn;
            SpeakerNameEn = ext.SpeakerNameEn;
            PortraitId = ext.PortraitId;
            IconId = ext.IconId;
            ActionLabelEn = ext.ActionLabelEn;
            DesignNote = ext.DesignNote;
            Kind = ext.Kind;
            Timing = ext.Timing;
            Incident = ext.Incident;
            Wave = ext.Wave;
            MinTier = ext.MinTier;
            MaxTier = ext.MaxTier;
            Weight = ext.Weight;
            CooldownNights = ext.CooldownNights;
            Condition = ext.Condition ?? new EventConditionData();
            ExtendedChoices = ext.Choices ?? new List<ExtendedEventChoiceData>();
            ActionEffects = ext.ActionEffects;
            IgnoredEffects = ext.IgnoredEffects;
            AutoEffects = ext.AutoEffects;
            HasTargetItemCategory = ext.HasTargetItemCategory;
            TargetItemCategory = ext.TargetItemCategory;
            TargetGameKind = ext.TargetGameKind;
            HasAutoResolveStaffRole = ext.HasAutoResolveStaffRole;
            AutoResolveStaffRoleKind = ext.AutoResolveStaffRoleKind;
            AutoResolveStaffRoleKey = ext.AutoResolveStaffRoleKey;
            AutoResolveItemKey = ext.AutoResolveItemKey;
            EscalatesToEventId = ext.EscalatesToEventId;
            EscalationSeconds = ext.EscalationSeconds;
            HasEscalatesAfterNights = ext.HasEscalatesAfterNights;
            EscalatesAfterNights = ext.EscalatesAfterNights;
            EscalationNoteEn = ext.EscalationNoteEn;

            EventDefinitionData contract = EventsDefinitionMapper.ToContractData(ext);
            Choices = contract != null && contract.Choices != null ? contract.Choices : new List<EventChoiceData>();
        }

        private void OnValidate()
        {
            if (Wave < 1) { Wave = 1; }
            if (Weight < 0f) { Weight = 0f; }
            if (CooldownNights < 0) { CooldownNights = 0; }
            if (EscalationSeconds < -1f) { EscalationSeconds = -1f; }
            if (Condition == null) { Condition = new EventConditionData(); }
            if (Choices == null) { Choices = new List<EventChoiceData>(); }
            if (ExtendedChoices == null) { ExtendedChoices = new List<ExtendedEventChoiceData>(); }
        }
    }
}
