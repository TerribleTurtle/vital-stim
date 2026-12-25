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
}
