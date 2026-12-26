namespace VitalStim.Client.Core;

/// <summary>
/// Pure decision policy for standalone surgical stimulator limb targeting, hold-hotbar
/// selector filtering, multi-use continuation suppression, and SPT 4.1 buff-enabled
/// redirect guards. Strictly excludes Head and Chest so VitalStim never overrides
/// vanilla vital-part rules or a companion surgery mod such as Vital Surgery.
/// </summary>
public static class SurgicalStimTargetingPolicy
{
    private static readonly SurgicalStimBodyPart[] CanonicalNonVitalLimbs =
    [
        SurgicalStimBodyPart.Stomach,
        SurgicalStimBodyPart.LeftArm,
        SurgicalStimBodyPart.RightArm,
        SurgicalStimBodyPart.LeftLeg,
        SurgicalStimBodyPart.RightLeg,
    ];

    public static IReadOnlyList<SurgicalStimBodyPart> RepairableNonVitalLimbs => CanonicalNonVitalLimbs;

    public static bool IsRepairableNonVitalLimb(SurgicalStimBodyPart bodyPart) =>
        bodyPart is SurgicalStimBodyPart.Stomach
            or SurgicalStimBodyPart.LeftArm
            or SurgicalStimBodyPart.RightArm
            or SurgicalStimBodyPart.LeftLeg
            or SurgicalStimBodyPart.RightLeg;

    public static bool ShouldExposeInLimbSelector(
        bool isStimulatorItem,
        bool affectsDestroyedPart,
        bool isAlive,
        bool hasMedKitComponent,
        float hpResource,
        float destroyedPartCost,
        bool selectorAlreadyPopulated = false,
        bool isReadyToApply = true,
        bool isAi = false)
    {
        if (selectorAlreadyPopulated || !isStimulatorItem || !affectsDestroyedPart || !isAlive || !isReadyToApply || isAi)
        {
            return false;
        }

        if (!hasMedKitComponent)
        {
            return true;
        }

        if (float.IsNaN(hpResource) || float.IsInfinity(hpResource) || hpResource <= 0f)
        {
            return false;
        }

        if (float.IsNaN(destroyedPartCost) || float.IsInfinity(destroyedPartCost))
        {
            return false;
        }

        float requiredCost = destroyedPartCost > 0f ? destroyedPartCost : 0f;
        return hpResource >= requiredCost;
    }

    public static List<SurgicalStimBodyPart> FilterDestroyedRepairableLimbs(
        Func<SurgicalStimBodyPart, bool> isBodyPartDestroyed)
    {
        if (isBodyPartDestroyed is null)
        {
            throw new ArgumentNullException(nameof(isBodyPartDestroyed));
        }

        List<SurgicalStimBodyPart> destroyedLimbs = [];
        foreach (SurgicalStimBodyPart part in CanonicalNonVitalLimbs)
        {
            if (isBodyPartDestroyed(part))
            {
                destroyedLimbs.Add(part);
            }
        }

        return destroyedLimbs;
    }

    public static bool ShouldBlockContinueLoop(
        bool vanillaWouldContinue,
        bool isStimulatorItem,
        bool affectsDestroyedPart,
        bool isAi = false) =>
        vanillaWouldContinue
        && isStimulatorItem
        && affectsDestroyedPart
        && !isAi;

    public static bool ShouldRedirectSpt41MedEffect(
        bool runOriginal,
        bool isStimulatorItem,
        bool affectsDestroyedPart,
        bool hasStimulatorBuffs,
        SurgicalStimBodyPart? vanillaResolvedPart,
        SurgicalStimBodyPart? candidateLimb,
        bool isAi = false) =>
        runOriginal
        && isStimulatorItem
        && affectsDestroyedPart
        && hasStimulatorBuffs
        && !isAi
        && vanillaResolvedPart == SurgicalStimBodyPart.Head
        && candidateLimb.HasValue
        && IsRepairableNonVitalLimb(candidateLimb.Value);
}
