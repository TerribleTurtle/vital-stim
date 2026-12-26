using System.Reflection;
using EFT.HealthSystem;
using EFT.InventoryLogic;
using EFT.UI;
using HarmonyLib;
using VitalStim.Client.Core;
#if SPT41
using SPT.Reflection.Patching;
using LimbList = System.Collections.Generic.List<EBodyPart>;
#else
using SPTushonka.Reflection.Patching;
using LimbList = Il2CppSystem.Collections.Generic.List<EBodyPart>;
#endif

namespace VitalStim.Client.Patches;

/// <summary>
/// Exposes destroyed non-vital limbs (<c>Stomach</c>, arms, legs) in the hold-hotbar
/// <see cref="HealingLimbSelector"/> for surgical <see cref="Stimulator"/> items such as
/// Vital Stim (<c>SURG</c>). Runs at <see cref="Priority.Low"/> and always defers when
/// vanilla or a higher-priority mod (such as Vital Surgery) already populated the selector.
/// Never exposes <c>Head</c> or <c>Chest</c>.
/// </summary>
internal sealed class HealingLimbSelectorTryGetLimbsPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.Method(
            typeof(HealingLimbSelector),
            nameof(HealingLimbSelector.TryGetLimbsToHealByItem),
            [typeof(Item), typeof(IHealthController), typeof(LimbList).MakeByRefType()])
        ?? throw new MissingMethodException(
            nameof(HealingLimbSelector),
            nameof(HealingLimbSelector.TryGetLimbsToHealByItem));

    [PatchPostfix]
    [HarmonyPriority(Priority.Low)]
    private static void PatchPostfix(
        Item? item,
        IHealthController? healthController,
        ref LimbList? result,
        ref bool __result)
    {
        try
        {
            if (__result || item == null || healthController == null)
            {
                return;
            }

#if SPT41
            if (healthController is not ActiveHealthController activeHealthController)
            {
                return;
            }
#else
            ActiveHealthController? activeHealthController = healthController.TryCast<ActiveHealthController>();
            if (activeHealthController == null || activeHealthController.WasCollected)
            {
                return;
            }
#endif

            if (!SurgicalStimItemHelper.TryInspect(item, out SurgicalStimItemInfo info))
            {
                return;
            }

            bool isAi = SurgicalStimItemHelper.IsAiController(activeHealthController);
            bool isReadyToApply = activeHealthController.ReadyToApplyItem(item).Succeed;

            if (!SurgicalStimTargetingPolicy.ShouldExposeInLimbSelector(
                isStimulatorItem: true,
                affectsDestroyedPart: info.AffectsDestroyedPart,
                isAlive: healthController.IsAlive,
                hasMedKitComponent: info.HasMedKitComponent,
                hpResource: info.HpResource,
                destroyedPartCost: info.DestroyedPartCost,
                selectorAlreadyPopulated: __result,
                isReadyToApply: isReadyToApply,
                isAi: isAi))
            {
                return;
            }

            List<SurgicalStimBodyPart> destroyedLimbs = SurgicalStimTargetingPolicy.FilterDestroyedRepairableLimbs(
                part => SurgicalStimItemHelper.TryToRepairableEftBodyPart(part, out EBodyPart eftPart)
                    && healthController.IsBodyPartDestroyed(eftPart));

            if (destroyedLimbs.Count == 0)
            {
                return;
            }

            LimbList selectorLimbs = new();
            foreach (SurgicalStimBodyPart part in destroyedLimbs)
            {
                if (SurgicalStimItemHelper.TryToRepairableEftBodyPart(part, out EBodyPart eftPart))
                {
                    selectorLimbs.Add(eftPart);
                }
            }

            result = selectorLimbs;
            __result = true;

            if (VitalStimClientPlugin.PluginConfig?.VerboseDiagnosticLogging.Value == true)
            {
                VitalStimClientPlugin.PluginLog?.LogInfo(
                    $"Exposed {selectorLimbs.Count} destroyed non-vital limb(s) in HealingLimbSelector for surgical stimulator (tpl={item.TemplateId}).");
            }
        }
        catch (Exception ex)
        {
            VitalStimClientPlugin.PluginLog?.LogError(
                $"HealingLimbSelectorTryGetLimbsPatch failed and fell back to vanilla: {ex}");
        }
    }
}
