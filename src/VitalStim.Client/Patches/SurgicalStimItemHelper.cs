using EFT;
using EFT.HealthSystem;
using EFT.InventoryLogic;
using VitalStim.Client.Core;

namespace VitalStim.Client.Patches;

internal readonly struct SurgicalStimItemInfo
{
    public SurgicalStimItemInfo(
        Stimulator stimulator,
        HealthEffectsComponent healthEffects,
        MedKitComponent? medKit,
        bool affectsDestroyedPart,
        bool affectsFracture,
        float destroyedPartCost,
        bool hasStimulatorBuffs)
    {
        Stimulator = stimulator;
        HealthEffects = healthEffects;
        MedKit = medKit;
        AffectsDestroyedPart = affectsDestroyedPart;
        AffectsFracture = affectsFracture;
        DestroyedPartCost = destroyedPartCost;
        HasStimulatorBuffs = hasStimulatorBuffs;
    }

    public Stimulator Stimulator { get; }
    public HealthEffectsComponent HealthEffects { get; }
    public MedKitComponent? MedKit { get; }
    public bool AffectsDestroyedPart { get; }
    public bool AffectsFracture { get; }
    public float DestroyedPartCost { get; }
    public bool HasStimulatorBuffs { get; }
    public bool HasMedKitComponent => MedKit != null;
    public float HpResource => MedKit != null ? MedKit.HpResource : 0f;
}

internal static class SurgicalStimItemHelper
{
    internal static bool IsAiPlayer(Player? player) =>
        player != null && (player.IsAI || (player.AIData != null && player.AIData.IsAI));

    internal static bool IsAiController(ActiveHealthController? controller)
    {
        if (controller == null)
        {
            return false;
        }

#if !SPT41
        if (controller.WasCollected)
        {
            return false;
        }
#endif

        return IsAiPlayer(controller.Player);
    }

    internal static bool TryInspect(Item? item, out SurgicalStimItemInfo info)
    {
        info = default;
        if (item == null)
        {
            return false;
        }

#if SPT41
        if (item is not Stimulator stimulator)
        {
            return false;
        }
#else
        Stimulator? stimulator = item.TryCast<Stimulator>();
        if (stimulator == null)
        {
            return false;
        }
#endif

        HealthEffectsComponent? healthEffects = item.GetItemComponent<HealthEffectsComponent>();
        if (healthEffects == null)
        {
            return false;
        }

        bool affectsDestroyedPart = false;
        bool affectsFracture = false;
        float destroyedPartCost = 0f;
        var damageEffects = healthEffects.DamageEffects;
        if (damageEffects != null)
        {
            if (damageEffects.TryGetValue(EDamageEffectType.DestroyedPart, out var destroyedSpec)
                && destroyedSpec != null)
            {
                affectsDestroyedPart = true;
                destroyedPartCost = destroyedSpec.Cost;
            }

            affectsFracture = damageEffects.ContainsKey(EDamageEffectType.Fracture);
        }

        MedKitComponent? medKit = item.GetItemComponent<MedKitComponent>();
        bool hasStimulatorBuffs = !string.IsNullOrEmpty(healthEffects.StimulatorBuffs);

        info = new SurgicalStimItemInfo(
            stimulator,
            healthEffects,
            medKit,
            affectsDestroyedPart,
            affectsFracture,
            destroyedPartCost,
            hasStimulatorBuffs);
        return true;
    }

    internal static SurgicalStimBodyPart MapBodyPart(EBodyPart bodyPart) => bodyPart switch
    {
        EBodyPart.Head => SurgicalStimBodyPart.Head,
        EBodyPart.Chest => SurgicalStimBodyPart.Chest,
        EBodyPart.Stomach => SurgicalStimBodyPart.Stomach,
        EBodyPart.LeftArm => SurgicalStimBodyPart.LeftArm,
        EBodyPart.RightArm => SurgicalStimBodyPart.RightArm,
        EBodyPart.LeftLeg => SurgicalStimBodyPart.LeftLeg,
        EBodyPart.RightLeg => SurgicalStimBodyPart.RightLeg,
        _ => SurgicalStimBodyPart.Other,
    };

    internal static bool TryToRepairableEftBodyPart(SurgicalStimBodyPart bodyPart, out EBodyPart eftBodyPart)
    {
        switch (bodyPart)
        {
            case SurgicalStimBodyPart.Stomach:
                eftBodyPart = EBodyPart.Stomach;
                return true;
            case SurgicalStimBodyPart.LeftArm:
                eftBodyPart = EBodyPart.LeftArm;
                return true;
            case SurgicalStimBodyPart.RightArm:
                eftBodyPart = EBodyPart.RightArm;
                return true;
            case SurgicalStimBodyPart.LeftLeg:
                eftBodyPart = EBodyPart.LeftLeg;
                return true;
            case SurgicalStimBodyPart.RightLeg:
                eftBodyPart = EBodyPart.RightLeg;
                return true;
            default:
                eftBodyPart = default;
                return false;
        }
    }
}
