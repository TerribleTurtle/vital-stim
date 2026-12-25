using BepInEx;
using BepInEx.Logging;
using VitalStim.Client.Patches;

namespace VitalStim.Client;

[BepInPlugin(ClientPluginInfo.Guid, ClientPluginInfo.Name, ClientPluginInfo.Version)]
public sealed class VitalStimClientPlugin : BaseUnityPlugin
{
    internal static ManualLogSource? PluginLog { get; private set; }
    internal static VitalStimClientConfig? PluginConfig { get; private set; }

    private PlayerHealthEffectAddedPatch? _walkPatch;

    private void Awake()
    {
        PluginLog = Logger;

        try
        {
            PluginConfig = new VitalStimClientConfig(Config);

            _walkPatch = new PlayerHealthEffectAddedPatch();
            _walkPatch.Enable();

            Logger.LogInfo($"[{ClientPluginInfo.Name}] Client ready v{ClientPluginInfo.Version} (SPT 4.1 Mono)");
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

    private void Cleanup()
    {
        try
        {
            _walkPatch?.Disable();
        }
        catch (Exception ex)
        {
            PluginLog?.LogWarning($"Failed to disable {ClientPluginInfo.Name} patch cleanly: {ex.Message}");
        }

        _walkPatch = null;
        PluginConfig = null;
        PluginLog = null;
    }
}
