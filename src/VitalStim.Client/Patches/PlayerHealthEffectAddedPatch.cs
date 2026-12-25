using System.Reflection;
using EFT;
using EFT.HealthSystem;
using EFT.InventoryLogic;
using HarmonyLib;
using VitalStim.Client.Core;
#if SPT41
using SPT.Reflection.Patching;
#else
using Il2CppInterop.Runtime;
using SPTushonka.Reflection.Patching;
#endif

namespace VitalStim.Client.Patches;

/// <summary>
/// Intercepts <see cref="Player.OnHealthEffectAdded"/> before vanilla sets
/// <see cref="EPhysicalCondition.HealingLegs"/> so qualifying surgical <see cref="Stimulator"/>
/// injections allow walking with zero 1-frame <c>PhysicalConditionChanged</c> hitch while
/// preserving <see cref="EPhysicalCondition.UsingMeds"/> (blocking sprint, jump, and prone),
/// AI/FIKA safety, and leg-fracture movement locks.
/// </summary>
internal sealed class PlayerHealthEffectAddedPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.Method(typeof(Player), nameof(Player.OnHealthEffectAdded), [typeof(IHealthEffect)])
        ?? throw new MissingMethodException(nameof(Player), nameof(Player.OnHealthEffectAdded));

    [PatchPrefix]
    [HarmonyPriority(Priority.Low)]
    private static bool PatchPrefix(Player __instance, IHealthEffect effect)
    {
        try
        {
            VitalStimClientConfig? config = VitalStimClientPlugin.PluginConfig;
            if (config == null || !config.AllowWalkingWhileInjecting.Value)
            {
                return true;
            }

            if (__instance == null || effect == null)
            {
                return true;
            }

#if SPT41
            if (effect is not IMedEffect medEffect)
            {
                return true;
            }
#else
            IMedEffect? medEffect = effect.TryCast<IMedEffect>();
            if (medEffect == null)
            {
                return true;
            }
#endif

            Item? medItem = medEffect.MedItem;
            if (medItem == null)
            {
                return true;
            }

#if SPT41
            bool isStimulatorItem = medItem is Stimulator;
#else
            bool isStimulatorItem = medItem.TryCast<Stimulator>() != null;
#endif
            if (!isStimulatorItem)
            {
                return true;
            }

            HealthEffectsComponent? healthEffects = medItem.GetItemComponent<HealthEffectsComponent>();
            if (healthEffects == null)
            {
                return true;
            }

            var damageEffects = healthEffects.DamageEffects;
            bool affectsDestroyedPart = damageEffects != null && damageEffects.ContainsKey(EDamageEffectType.DestroyedPart);
            bool affectsFracture = damageEffects != null && damageEffects.ContainsKey(EDamageEffectType.Fracture);

            EBodyPart rawBodyPart = effect.BodyPart;
            SurgicalStimBodyPart mappedBodyPart = MapBodyPart(rawBodyPart);

            bool isTargetBodyPartBroken = false;
            if (SurgicalStimWalkPolicy.IsLegBodyPart(mappedBodyPart) && affectsFracture)
            {
                IHealthController? healthController = __instance.HealthController;
                isTargetBodyPartBroken = healthController == null || healthController.IsBodyPartBroken(rawBodyPart);
            }

            bool isAi = __instance.IsAI || (__instance.AIData != null && __instance.AIData.IsAI);

            SurgicalStimWalkContext context = new(
                allowWalkingWhileInjecting: config.AllowWalkingWhileInjecting.Value,
                isYourPlayer: __instance.IsYourPlayer,
                isAi: isAi,
                isStimulatorItem: isStimulatorItem,
                affectsDestroyedPart: affectsDestroyedPart,
                affectsFracture: affectsFracture,
                bodyPart: mappedBodyPart,
                isTargetBodyPartBroken: isTargetBodyPartBroken);

            if (!SurgicalStimWalkPolicy.ShouldSuppressNoMoveLock(in context))
            {
                return true;
            }

            MovementContext? movementContext = __instance.MovementContext;
            if (movementContext == null)
            {
                return true;
            }

            movementContext.SetPhysicalCondition(EPhysicalCondition.UsingMeds, true);
            CompleteNegativeEffectSkill(__instance, effect);

            if (config.VerboseDiagnosticLogging.Value)
            {
                VitalStimClientPlugin.PluginLog?.LogInfo(
                    $"Allowed walking during surgical stimulator injection (tpl={medItem.TemplateId}, part={rawBodyPart}).");
            }

            return false;
        }
        catch (Exception ex)
        {
            VitalStimClientPlugin.PluginLog?.LogError(
                $"PlayerHealthEffectAddedPatch fell back to vanilla after exception: {ex}");
            return true;
        }
    }

    private static void CompleteNegativeEffectSkill(Player player, IHealthEffect effect)
    {
        try
        {
#if SPT41
            player.ExecuteSkill((Action)(() => player.Skills?.HealthNegativeEffect?.Complete(effect)));
#else
            Il2CppSystem.Action? skillAction = DelegateSupport.ConvertDelegate<Il2CppSystem.Action>(
                new Action(() => player.Skills?.HealthNegativeEffect?.Complete(effect)));
            if (skillAction != null)
            {
                player.ExecuteSkill(skillAction);
            }
#endif
        }
        catch (Exception ex)
        {
            VitalStimClientPlugin.PluginLog?.LogWarning(
                $"Failed to notify HealthNegativeEffect skill after suppressing HealingLegs: {ex.Message}");
        }
    }

    private static SurgicalStimBodyPart MapBodyPart(EBodyPart bodyPart) => bodyPart switch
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
}
