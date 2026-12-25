namespace VitalStim.Client.Core;

public enum SurgicalStimBodyPart
{
    Other = 0,
    Head = 1,
    Chest = 2,
    Stomach = 3,
    LeftArm = 4,
    RightArm = 5,
    LeftLeg = 6,
    RightLeg = 7,
}

public readonly struct SurgicalStimWalkContext
{
    public SurgicalStimWalkContext(
        bool allowWalkingWhileInjecting,
        bool isYourPlayer,
        bool isAi,
        bool isStimulatorItem,
        bool affectsDestroyedPart,
        bool affectsFracture,
        SurgicalStimBodyPart bodyPart,
        bool isTargetBodyPartBroken)
    {
        AllowWalkingWhileInjecting = allowWalkingWhileInjecting;
        IsYourPlayer = isYourPlayer;
        IsAi = isAi;
        IsStimulatorItem = isStimulatorItem;
        AffectsDestroyedPart = affectsDestroyedPart;
        AffectsFracture = affectsFracture;
        BodyPart = bodyPart;
        IsTargetBodyPartBroken = isTargetBodyPartBroken;
    }

    public bool AllowWalkingWhileInjecting { get; }
    public bool IsYourPlayer { get; }
    public bool IsAi { get; }
    public bool IsStimulatorItem { get; }
    public bool AffectsDestroyedPart { get; }
    public bool AffectsFracture { get; }
    public SurgicalStimBodyPart BodyPart { get; }
    public bool IsTargetBodyPartBroken { get; }
}

/// <summary>
/// Pure decision policy for deciding whether a surgical stimulator injection should suppress
/// vanilla's <c>EPhysicalCondition.HealingLegs</c> movement lock while keeping
/// <c>EPhysicalCondition.UsingMeds</c> active.
/// </summary>
public static class SurgicalStimWalkPolicy
{
    public const bool DefaultAllowWalkingWhileInjecting = true;

    public static bool IsLegBodyPart(SurgicalStimBodyPart bodyPart) =>
        bodyPart is SurgicalStimBodyPart.LeftLeg or SurgicalStimBodyPart.RightLeg;

    public static bool IsLegFractureLockActive(in SurgicalStimWalkContext context) =>
        IsLegBodyPart(context.BodyPart)
        && context.AffectsFracture
        && context.IsTargetBodyPartBroken;

    public static bool ShouldSuppressNoMoveLock(in SurgicalStimWalkContext context) =>
        context.AllowWalkingWhileInjecting
        && context.IsYourPlayer
        && !context.IsAi
        && context.IsStimulatorItem
        && context.AffectsDestroyedPart
        && !IsLegFractureLockActive(in context);
}
