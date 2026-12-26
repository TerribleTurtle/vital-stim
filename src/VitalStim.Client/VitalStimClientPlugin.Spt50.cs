using System;
using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using EFT;
using Il2CppInterop.Runtime;
using SPTushonka.Reflection.Patching;
using VitalStim.Client.Patches;

namespace VitalStim.Client;

[BepInPlugin(ClientPluginInfo.Guid, ClientPluginInfo.Name, ClientPluginInfo.Version)]
public sealed class VitalStimClientPlugin : BasePlugin
{
    internal static ManualLogSource? PluginLog { get; private set; }
    internal static VitalStimClientConfig? PluginConfig { get; private set; }

    private readonly List<ModulePatch> _enabledPatches = [];
    private Il2CppSystem.Action? _onGameWorldDisposed;

    public override void Load()
    {
        PluginLog = Log;

        try
        {
            PluginConfig = new VitalStimClientConfig(Config, SelfTestHelper.DrawPlayerLimbBleedBlackButtons);

            Il2CppSystem.Action? onGameWorldDisposed = DelegateSupport.ConvertDelegate<Il2CppSystem.Action>(new Action(OnGameWorldDisposed));
            if (onGameWorldDisposed != null)
            {
                GameWorld.add_OnDispose(onGameWorldDisposed);
                _onGameWorldDisposed = onGameWorldDisposed;
            }

            EnablePatch(new PlayerHealthEffectAddedPatch());
            EnablePatch(new HealingLimbSelectorTryGetLimbsPatch());
            EnablePatch(new MedsInHandsOperationHaveToContinuePatch());

            Log.LogInfo($"[{ClientPluginInfo.Name}] Client ready v{ClientPluginInfo.Version} (SPT 5.0 IL2CPP, {_enabledPatches.Count} patches)");
        }
        catch (Exception ex)
        {
            Log.LogError($"Failed to initialize {ClientPluginInfo.Name} client plugin: {ex}");
            Cleanup();
        }
    }

    public override bool Unload()
    {
        Cleanup();
        return base.Unload();
    }

    private void EnablePatch(ModulePatch patch)
    {
        patch.Enable();
        _enabledPatches.Add(patch);
    }

    private void Cleanup()
    {
        if (_onGameWorldDisposed != null)
        {
            Il2CppSystem.Action onGameWorldDisposed = _onGameWorldDisposed;
            _onGameWorldDisposed = null;
            try
            {
                GameWorld.remove_OnDispose(onGameWorldDisposed);
            }
            catch (Exception ex)
            {
                PluginLog?.LogWarning($"Failed to unsubscribe GameWorld.OnDispose cleanly: {ex.Message}");
            }
        }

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

    private static void OnGameWorldDisposed()
    {
        SelfTestHelper.ResetRaidState();
    }
}
