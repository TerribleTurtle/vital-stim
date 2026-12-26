using VitalStim.Client.Core;

namespace VitalStim.Tests;

public sealed class VitalStimClientPolicyTests
{
    private static SurgicalStimWalkContext CreateDefaultSurgicalStimContext(
        bool allowWalkingWhileInjecting = SurgicalStimWalkPolicy.DefaultAllowWalkingWhileInjecting,
        bool isYourPlayer = true,
        bool isAi = false,
        bool isStimulatorItem = true,
        bool affectsDestroyedPart = true,
        bool affectsFracture = false,
        SurgicalStimBodyPart bodyPart = SurgicalStimBodyPart.LeftArm,
        bool isTargetBodyPartBroken = false) =>
        new(
            allowWalkingWhileInjecting,
            isYourPlayer,
            isAi,
            isStimulatorItem,
            affectsDestroyedPart,
            affectsFracture,
            bodyPart,
            isTargetBodyPartBroken);

    [Fact]
    public void DefaultToggle_IsEnabledTrue()
    {
        Assert.True(SurgicalStimWalkPolicy.DefaultAllowWalkingWhileInjecting);
    }

    [Theory]
    [InlineData(SurgicalStimBodyPart.Head)]
    [InlineData(SurgicalStimBodyPart.Chest)]
    [InlineData(SurgicalStimBodyPart.Stomach)]
    [InlineData(SurgicalStimBodyPart.LeftArm)]
    [InlineData(SurgicalStimBodyPart.RightArm)]
    [InlineData(SurgicalStimBodyPart.LeftLeg)]
    [InlineData(SurgicalStimBodyPart.RightLeg)]
    [InlineData(SurgicalStimBodyPart.Other)]
    public void ShouldSuppressNoMoveLock_AllowsWalking_ForSurgicalStimulatorOnLocalHumanPlayer(
        SurgicalStimBodyPart bodyPart)
    {
        SurgicalStimWalkContext context = CreateDefaultSurgicalStimContext(bodyPart: bodyPart);

        Assert.True(SurgicalStimWalkPolicy.ShouldSuppressNoMoveLock(in context));
    }

    [Fact]
    public void ShouldSuppressNoMoveLock_ReturnsFalse_WhenF12ToggleDisabled()
    {
        SurgicalStimWalkContext context = CreateDefaultSurgicalStimContext(allowWalkingWhileInjecting: false);

        Assert.False(SurgicalStimWalkPolicy.ShouldSuppressNoMoveLock(in context));
    }

    [Fact]
    public void ShouldSuppressNoMoveLock_ReturnsFalse_ForAiBots()
    {
        SurgicalStimWalkContext aiBot = CreateDefaultSurgicalStimContext(isYourPlayer: false, isAi: true);
        SurgicalStimWalkContext aiFlaggedEvenIfLocal = CreateDefaultSurgicalStimContext(isYourPlayer: true, isAi: true);

        Assert.False(SurgicalStimWalkPolicy.ShouldSuppressNoMoveLock(in aiBot));
        Assert.False(SurgicalStimWalkPolicy.ShouldSuppressNoMoveLock(in aiFlaggedEvenIfLocal));
    }

    [Fact]
    public void ShouldSuppressNoMoveLock_ReturnsFalse_ForNonLocalPlayerOrFikaRemote()
    {
        SurgicalStimWalkContext remote = CreateDefaultSurgicalStimContext(isYourPlayer: false, isAi: false);

        Assert.False(SurgicalStimWalkPolicy.ShouldSuppressNoMoveLock(in remote));
    }

    [Fact]
    public void ShouldSuppressNoMoveLock_ReturnsFalse_ForNonStimulatorSurgeryKitsLikeCmsOrSurv12()
    {
        SurgicalStimWalkContext cms = CreateDefaultSurgicalStimContext(isStimulatorItem: false, affectsDestroyedPart: true);
        SurgicalStimWalkContext surv12 = CreateDefaultSurgicalStimContext(isStimulatorItem: false, affectsDestroyedPart: true, affectsFracture: true);

        Assert.False(SurgicalStimWalkPolicy.ShouldSuppressNoMoveLock(in cms));
        Assert.False(SurgicalStimWalkPolicy.ShouldSuppressNoMoveLock(in surv12));
    }

    [Fact]
    public void ShouldSuppressNoMoveLock_ReturnsFalse_ForNonSurgicalStimulators()
    {
        SurgicalStimWalkContext propital = CreateDefaultSurgicalStimContext(isStimulatorItem: true, affectsDestroyedPart: false);

        Assert.False(SurgicalStimWalkPolicy.ShouldSuppressNoMoveLock(in propital));
    }

    [Theory]
    [InlineData(SurgicalStimBodyPart.LeftLeg)]
    [InlineData(SurgicalStimBodyPart.RightLeg)]
    public void ShouldSuppressNoMoveLock_PreservesLegFractureLock_WhenSurgicalStimAlsoTreatsBrokenLeg(
        SurgicalStimBodyPart legPart)
    {
        SurgicalStimWalkContext brokenLeg = CreateDefaultSurgicalStimContext(
            affectsFracture: true,
            bodyPart: legPart,
            isTargetBodyPartBroken: true);

        Assert.True(SurgicalStimWalkPolicy.IsLegBodyPart(legPart));
        Assert.True(SurgicalStimWalkPolicy.IsLegFractureLockActive(in brokenLeg));
        Assert.False(SurgicalStimWalkPolicy.ShouldSuppressNoMoveLock(in brokenLeg));
    }

    [Theory]
    [InlineData(SurgicalStimBodyPart.LeftLeg, false, true)]
    [InlineData(SurgicalStimBodyPart.RightLeg, false, true)]
    [InlineData(SurgicalStimBodyPart.LeftLeg, true, false)]
    [InlineData(SurgicalStimBodyPart.RightLeg, true, false)]
    [InlineData(SurgicalStimBodyPart.LeftArm, true, true)]
    [InlineData(SurgicalStimBodyPart.RightArm, true, true)]
    [InlineData(SurgicalStimBodyPart.Head, true, true)]
    [InlineData(SurgicalStimBodyPart.Chest, true, true)]
    public void ShouldSuppressNoMoveLock_AllowsWalking_WhenLegFractureLockConditionsAreNotAllMet(
        SurgicalStimBodyPart bodyPart,
        bool affectsFracture,
        bool isTargetBodyPartBroken)
    {
        SurgicalStimWalkContext context = CreateDefaultSurgicalStimContext(
            affectsFracture: affectsFracture,
            bodyPart: bodyPart,
            isTargetBodyPartBroken: isTargetBodyPartBroken);

        Assert.False(SurgicalStimWalkPolicy.IsLegFractureLockActive(in context));
        Assert.True(SurgicalStimWalkPolicy.ShouldSuppressNoMoveLock(in context));
    }

    [Fact]
    public void RepairableNonVitalLimbs_ContainsExactCanonicalFiveLimbs_ExcludingHeadChestAndOther()
    {
        SurgicalStimBodyPart[] expected =
        [
            SurgicalStimBodyPart.Stomach,
            SurgicalStimBodyPart.LeftArm,
            SurgicalStimBodyPart.RightArm,
            SurgicalStimBodyPart.LeftLeg,
            SurgicalStimBodyPart.RightLeg,
        ];

        Assert.Equal(expected, SurgicalStimTargetingPolicy.RepairableNonVitalLimbs);
        Assert.DoesNotContain(SurgicalStimBodyPart.Head, SurgicalStimTargetingPolicy.RepairableNonVitalLimbs);
        Assert.DoesNotContain(SurgicalStimBodyPart.Chest, SurgicalStimTargetingPolicy.RepairableNonVitalLimbs);
        Assert.DoesNotContain(SurgicalStimBodyPart.Other, SurgicalStimTargetingPolicy.RepairableNonVitalLimbs);
    }

    [Theory]
    [InlineData(SurgicalStimBodyPart.Stomach, true)]
    [InlineData(SurgicalStimBodyPart.LeftArm, true)]
    [InlineData(SurgicalStimBodyPart.RightArm, true)]
    [InlineData(SurgicalStimBodyPart.LeftLeg, true)]
    [InlineData(SurgicalStimBodyPart.RightLeg, true)]
    [InlineData(SurgicalStimBodyPart.Head, false)]
    [InlineData(SurgicalStimBodyPart.Chest, false)]
    [InlineData(SurgicalStimBodyPart.Other, false)]
    public void IsRepairableNonVitalLimb_OnlyAllowsNonVitalLimbs(
        SurgicalStimBodyPart bodyPart,
        bool expected)
    {
        Assert.Equal(expected, SurgicalStimTargetingPolicy.IsRepairableNonVitalLimb(bodyPart));
    }

    [Fact]
    public void FilterDestroyedRepairableLimbs_NeverQueriesOrReturnsHeadChestOrOther()
    {
        List<SurgicalStimBodyPart> queriedParts = [];

        List<SurgicalStimBodyPart> result = SurgicalStimTargetingPolicy.FilterDestroyedRepairableLimbs(part =>
        {
            queriedParts.Add(part);
            return true;
        });

        Assert.Equal(SurgicalStimTargetingPolicy.RepairableNonVitalLimbs, queriedParts);
        Assert.Equal(SurgicalStimTargetingPolicy.RepairableNonVitalLimbs, result);
        Assert.DoesNotContain(SurgicalStimBodyPart.Head, result);
        Assert.DoesNotContain(SurgicalStimBodyPart.Chest, result);
        Assert.DoesNotContain(SurgicalStimBodyPart.Other, result);
    }

    [Fact]
    public void FilterDestroyedRepairableLimbs_ReturnsOnlyDestroyedSubsetInCanonicalOrder()
    {
        HashSet<SurgicalStimBodyPart> destroyed =
        [
            SurgicalStimBodyPart.Head,
            SurgicalStimBodyPart.Chest,
            SurgicalStimBodyPart.RightLeg,
            SurgicalStimBodyPart.LeftArm,
        ];

        List<SurgicalStimBodyPart> result = SurgicalStimTargetingPolicy.FilterDestroyedRepairableLimbs(destroyed.Contains);

        Assert.Equal([SurgicalStimBodyPart.LeftArm, SurgicalStimBodyPart.RightLeg], result);
    }

    [Fact]
    public void FilterDestroyedRepairableLimbs_ReturnsEmpty_WhenOnlyHeadOrChestDestroyed()
    {
        HashSet<SurgicalStimBodyPart> destroyed =
        [
            SurgicalStimBodyPart.Head,
            SurgicalStimBodyPart.Chest,
        ];

        List<SurgicalStimBodyPart> result = SurgicalStimTargetingPolicy.FilterDestroyedRepairableLimbs(destroyed.Contains);

        Assert.Empty(result);
    }

    [Theory]
    [InlineData(true, true, true, true, 1f, 0f, false, true)]
    [InlineData(true, true, true, true, 2f, 1f, false, true)]
    [InlineData(true, true, true, true, 1f, 1f, false, true)]
    [InlineData(true, true, true, false, 0f, 0f, false, true)]
    [InlineData(true, true, true, true, 0f, 0f, false, false)]
    [InlineData(true, true, true, true, -1f, 0f, false, false)]
    [InlineData(true, true, true, true, 0.5f, 1f, false, false)]
    [InlineData(true, true, false, true, 1f, 0f, false, false)]
    [InlineData(false, true, true, true, 1f, 0f, false, false)]
    [InlineData(true, false, true, true, 1f, 0f, false, false)]
    [InlineData(true, true, true, true, 1f, 0f, true, false)]
    [InlineData(true, true, true, true, float.NaN, 0f, false, false)]
    [InlineData(true, true, true, true, 1f, float.NaN, false, false)]
    [InlineData(true, true, true, true, float.PositiveInfinity, 0f, false, false)]
    public void ShouldExposeInLimbSelector_EnforcesSurgicalStimResourceAliveAndPrecedenceChecks(
        bool isStimulatorItem,
        bool affectsDestroyedPart,
        bool isAlive,
        bool hasMedKitComponent,
        float hpResource,
        float destroyedPartCost,
        bool selectorAlreadyPopulated,
        bool expected)
    {
        bool actual = SurgicalStimTargetingPolicy.ShouldExposeInLimbSelector(
            isStimulatorItem,
            affectsDestroyedPart,
            isAlive,
            hasMedKitComponent,
            hpResource,
            destroyedPartCost,
            selectorAlreadyPopulated);

        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, true)]
    [InlineData(false, true)]
    public void ShouldExposeInLimbSelector_ReturnsFalse_WhenHandsNotReadyOrControllerIsAi(
        bool isReadyToApply,
        bool isAi)
    {
        bool actual = SurgicalStimTargetingPolicy.ShouldExposeInLimbSelector(
            isStimulatorItem: true,
            affectsDestroyedPart: true,
            isAlive: true,
            hasMedKitComponent: true,
            hpResource: 1f,
            destroyedPartCost: 0f,
            selectorAlreadyPopulated: false,
            isReadyToApply: isReadyToApply,
            isAi: isAi);

        Assert.False(actual);
    }

    [Theory]
    [InlineData(true, true, true, false, true)]
    [InlineData(false, true, true, false, false)]
    [InlineData(true, false, true, false, false)]
    [InlineData(true, true, false, false, false)]
    [InlineData(false, false, false, false, false)]
    [InlineData(true, true, true, true, false)]
    public void ShouldBlockContinueLoop_OnlyBlocksVanillaContinuationForNonAiSurgicalStimulators(
        bool vanillaWouldContinue,
        bool isStimulatorItem,
        bool affectsDestroyedPart,
        bool isAi,
        bool expected)
    {
        bool actual = SurgicalStimTargetingPolicy.ShouldBlockContinueLoop(
            vanillaWouldContinue,
            isStimulatorItem,
            affectsDestroyedPart,
            isAi);

        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData(SurgicalStimBodyPart.Stomach)]
    [InlineData(SurgicalStimBodyPart.LeftArm)]
    [InlineData(SurgicalStimBodyPart.RightArm)]
    [InlineData(SurgicalStimBodyPart.LeftLeg)]
    [InlineData(SurgicalStimBodyPart.RightLeg)]
    public void ShouldRedirectSpt41MedEffect_ReturnsTrue_WhenVanillaClobbersNonVitalLimbToHead(
        SurgicalStimBodyPart candidateLimb)
    {
        bool actual = SurgicalStimTargetingPolicy.ShouldRedirectSpt41MedEffect(
            runOriginal: true,
            isStimulatorItem: true,
            affectsDestroyedPart: true,
            hasStimulatorBuffs: true,
            vanillaResolvedPart: SurgicalStimBodyPart.Head,
            candidateLimb: candidateLimb);

        Assert.True(actual);
    }

    [Theory]
    [InlineData(false, true, true, true, SurgicalStimBodyPart.Head, SurgicalStimBodyPart.LeftLeg)]
    [InlineData(true, false, true, true, SurgicalStimBodyPart.Head, SurgicalStimBodyPart.LeftLeg)]
    [InlineData(true, true, false, true, SurgicalStimBodyPart.Head, SurgicalStimBodyPart.LeftLeg)]
    [InlineData(true, true, true, false, SurgicalStimBodyPart.Head, SurgicalStimBodyPart.LeftLeg)]
    [InlineData(true, true, true, true, SurgicalStimBodyPart.LeftLeg, SurgicalStimBodyPart.LeftLeg)]
    [InlineData(true, true, true, true, SurgicalStimBodyPart.Stomach, SurgicalStimBodyPart.LeftLeg)]
    [InlineData(true, true, true, true, null, SurgicalStimBodyPart.LeftLeg)]
    [InlineData(true, true, true, true, SurgicalStimBodyPart.Head, null)]
    [InlineData(true, true, true, true, SurgicalStimBodyPart.Head, SurgicalStimBodyPart.Head)]
    [InlineData(true, true, true, true, SurgicalStimBodyPart.Head, SurgicalStimBodyPart.Chest)]
    [InlineData(true, true, true, true, SurgicalStimBodyPart.Head, SurgicalStimBodyPart.Other)]
    public void ShouldRedirectSpt41MedEffect_ReturnsFalse_WhenPreconditionsOrVitalPrecedenceFail(
        bool runOriginal,
        bool isStimulatorItem,
        bool affectsDestroyedPart,
        bool hasStimulatorBuffs,
        SurgicalStimBodyPart? vanillaResolvedPart,
        SurgicalStimBodyPart? candidateLimb)
    {
        bool actual = SurgicalStimTargetingPolicy.ShouldRedirectSpt41MedEffect(
            runOriginal,
            isStimulatorItem,
            affectsDestroyedPart,
            hasStimulatorBuffs,
            vanillaResolvedPart,
            candidateLimb);

        Assert.False(actual);
    }

    [Fact]
    public void ShouldRedirectSpt41MedEffect_ReturnsFalse_ForAiBots()
    {
        bool actual = SurgicalStimTargetingPolicy.ShouldRedirectSpt41MedEffect(
            runOriginal: true,
            isStimulatorItem: true,
            affectsDestroyedPart: true,
            hasStimulatorBuffs: true,
            vanillaResolvedPart: SurgicalStimBodyPart.Head,
            candidateLimb: SurgicalStimBodyPart.LeftLeg,
            isAi: true);

        Assert.False(actual);
    }
}
