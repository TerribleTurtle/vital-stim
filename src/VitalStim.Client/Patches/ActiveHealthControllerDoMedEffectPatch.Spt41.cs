#if SPT41
using System.Reflection;
using EFT.HealthSystem;
using EFT.InventoryLogic;
using HarmonyLib;
using SPT.Reflection.Patching;
using VitalStim.Client.Core;

namespace VitalStim.Client.Patches;

/// <summary>
/// SPT 4.1 Mono fix for vanilla <c>BaseHealthController&lt;T&gt;.TryGetBodyPartToApply</c>,
/// which unconditionally clobbers surgical <see cref="Stimulator"/> items with active
/// <c>StimulatorBuffs</c> to <see cref="EBodyPart.Head"/>, preventing any blacked limb from
/// being restored. Runs at <see cref="Priority.Low"/> on non-generic
/// <see cref="ActiveHealthController.DoMedEffect"/>, yields to any higher-priority Prefix
/// (such as Vital Surgery), and redirects only to repairable non-vital limbs
/// (<c>Stomach</c>, arms, legs).
/// </summary>
internal sealed class ActiveHealthControllerDoMedEffectPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.Method(
            typeof(ActiveHealthController),
            nameof(ActiveHealthController.DoMedEffect),
            [typeof(Item), typeof(EBodyPart), typeof(float?)])
        ?? throw new MissingMethodException(
            nameof(ActiveHealthController),
            nameof(ActiveHealthController.DoMedEffect));

    [PatchPrefix]
    [HarmonyPriority(Priority.Low)]
    private static bool PatchPrefix(
        ActiveHealthController? __instance,
        Item? item,
        EBodyPart bodyPart,
        bool __runOriginal,
        ref IHealthEffect? __result)
    {
        try
        {
            if (!__runOriginal || __instance == null || item == null)
            {
                return true;
            }

            bool isAi = SurgicalStimItemHelper.IsAiController(__instance);
            if (isAi)
            {
                return true;
            }

            if (!SurgicalStimItemHelper.TryInspect(item, out SurgicalStimItemInfo info)
                || !info.AffectsDestroyedPart
                || !info.HasStimulatorBuffs)
            {
                return true;
            }

            if (!__instance.TryGetBodyPartToApply(item, bodyPart, out EBodyPart? vanillaResolved)
                || !vanillaResolved.HasValue)
            {
                return true;
            }

            SurgicalStimBodyPart mappedVanilla = SurgicalStimItemHelper.MapBodyPart(vanillaResolved.Value);
            if (mappedVanilla != SurgicalStimBodyPart.Head)
            {
                return true;
            }

            EBodyPart? candidateEftPart = __instance.GetBodyPartToApply(info.HealthEffects, info.MedKit, bodyPart);
            SurgicalStimBodyPart? mappedCandidate = candidateEftPart.HasValue
                ? SurgicalStimItemHelper.MapBodyPart(candidateEftPart.Value)
                : null;

            if (!SurgicalStimTargetingPolicy.ShouldRedirectSpt41MedEffect(
                runOriginal: __runOriginal,
                isStimulatorItem: true,
                affectsDestroyedPart: info.AffectsDestroyedPart,
                hasStimulatorBuffs: info.HasStimulatorBuffs,
                vanillaResolvedPart: mappedVanilla,
                candidateLimb: mappedCandidate,
                isAi: isAi))
            {
                return true;
            }

            EBodyPart targetPart = candidateEftPart!.Value;
            if (!__instance.BodyState.TryGetValue(
                targetPart,
                out BaseHealthController<ActiveHealthController.Effect>.BodyPartState? bodyPartState)
                || bodyPartState == null)
            {
                return true;
            }

            float startDelay = BaseHealthController<ActiveHealthController.Effect>._settings.Effects.MedEffect.StimulatorStartDelay;
            float workTime = info.HealthEffects.UseTimeFor(targetPart);
            float speedMultiplier = 1f;
            if (bodyPartState.Health.Maximum - bodyPartState.Health.Current < 10f)
            {
                speedMultiplier += 0.2f;
            }

            workTime /= speedMultiplier;
            if (bodyPartState.IsDestroyed && info.HealthEffects.AffectsAny(EDamageEffectType.DestroyedPart))
            {
                float surgerySpeed = __instance._skills?.SurgerySpeed?.Value ?? 0f;
                workTime /= 1f + surgerySpeed;
            }

            Stimulator stimulator = info.Stimulator;
            __result = __instance.AddEffect<ActiveHealthController.MedEffect>(
                targetPart,
                startDelay,
                workTime,
                null,
                null,
                medEffect => medEffect.Init(stimulator, 1f));

            if (VitalStimClientPlugin.PluginConfig?.VerboseDiagnosticLogging.Value == true)
            {
                VitalStimClientPlugin.PluginLog?.LogInfo(
                    $"Redirected SPT 4.1 surgical stimulator DoMedEffect from Head to {targetPart} (requested={bodyPart}, tpl={item.TemplateId}).");
            }

            return false;
        }
        catch (Exception ex)
        {
            VitalStimClientPlugin.PluginLog?.LogError(
                $"ActiveHealthControllerDoMedEffectPatch failed and fell back to vanilla: {ex}");
            return true;
        }
    }
}
#endif
