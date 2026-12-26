using BepInEx;
using BepInEx.Logging;
using SPT.Reflection.Patching;
using VitalStim.Client.Patches;

namespace VitalStim.Client;

[BepInPlugin(ClientPluginInfo.Guid, ClientPluginInfo.Name, ClientPluginInfo.Version)]
public sealed class VitalStimClientPlugin : BaseUnityPlugin
{
    internal static ManualLogSource? PluginLog { get; private set; }
    internal static VitalStimClientConfig? PluginConfig { get; private set; }

    private readonly List<ModulePatch> _enabledPatches = [];

    private void Awake()
    {
        PluginLog = Logger;

        try
        {
            PluginConfig = new VitalStimClientConfig(Config, SelfTestHelper.DrawPlayerLimbBleedBlackButtons);

            EnablePatch(new PlayerHealthEffectAddedPatch());
            EnablePatch(new HealingLimbSelectorTryGetLimbsPatch());
            EnablePatch(new MedsInHandsOperationHaveToContinuePatch());
            EnablePatch(new ActiveHealthControllerDoMedEffectPatch());

            Logger.LogInfo($"[{ClientPluginInfo.Name}] Client ready v{ClientPluginInfo.Version} (SPT 4.1 Mono, {_enabledPatches.Count} patches)");
        }
        catch (Exception ex)
        {
            Logger.LogError($"Failed to initialize {ClientPluginInfo.Name} client plugin: {ex}");
            Cleanup();
        }
    }

    private void OnDestroy()
    {
        Cleanup();
    }

    private void EnablePatch(ModulePatch patch)
    {
        patch.Enable();
        _enabledPatches.Add(patch);
    }

    private void Cleanup()
    {
        for (int i = _enabledPatches.Count - 1; i >= 0; i--)
        {
            ModulePatch patch = _enabledPatches[i];
            try
            {
                patch.Disable();
            }
            catch (Exception ex)
            {
                PluginLog?.LogWarning($"Failed to disable {patch.GetType().Name} cleanly: {ex.Message}");
            }
        }

        _enabledPatches.Clear();
        SelfTestHelper.ResetAllState();
        PluginConfig = null;
        PluginLog = null;
    }
}
