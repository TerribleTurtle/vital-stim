using System.Reflection;
using EFT;
using EFT.InventoryLogic;
using HarmonyLib;
using VitalStim.Client.Core;
#if SPT41
using SPT.Reflection.Patching;
#else
using SPTushonka.Reflection.Patching;
#endif

namespace VitalStim.Client.Patches;

/// <summary>
/// Prevents multi-use surgical <see cref="Stimulator"/> items (<c>maxHpResource &gt;= 2</c>)
/// from re-injecting in an automatic loop when a specific limb was queued via
/// <see cref="EFT.UI.HealingLimbSelector"/> or Health-screen drag-and-drop.
/// </summary>
internal sealed class MedsInHandsOperationHaveToContinuePatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.Method(
            typeof(Player.MedsController.MedsInHandsOperation),
            nameof(Player.MedsController.MedsInHandsOperation.HaveToContinue),
            Type.EmptyTypes)
        ?? throw new MissingMethodException(
            nameof(Player.MedsController.MedsInHandsOperation),
            nameof(Player.MedsController.MedsInHandsOperation.HaveToContinue));

    [PatchPostfix]
    [HarmonyPriority(Priority.Low)]
    private static void PatchPostfix(
        Player.MedsController.MedsInHandsOperation? __instance,
        ref bool __result)
    {
        try
        {
            if (!__result || __instance == null)
            {
                return;
            }

            Player.MedsController? controller = __instance._controller;
            Item? item = controller?.Item;
            if (item == null || !SurgicalStimItemHelper.TryInspect(item, out SurgicalStimItemInfo info))
            {
                return;
            }

            bool isAi = SurgicalStimItemHelper.IsAiPlayer(controller?._player);

            if (!SurgicalStimTargetingPolicy.ShouldBlockContinueLoop(
                vanillaWouldContinue: __result,
                isStimulatorItem: true,
                affectsDestroyedPart: info.AffectsDestroyedPart,
                isAi: isAi))
            {
                return;
            }

            __result = false;

            if (VitalStimClientPlugin.PluginConfig?.VerboseDiagnosticLogging.Value == true)
            {
                VitalStimClientPlugin.PluginLog?.LogInfo(
                    $"Blocked multi-use continuation loop for surgical stimulator (tpl={item.TemplateId}).");
            }
        }
        catch (Exception ex)
        {
            VitalStimClientPlugin.PluginLog?.LogError(
                $"MedsInHandsOperationHaveToContinuePatch failed and fell back to vanilla: {ex}");
        }
    }
}
