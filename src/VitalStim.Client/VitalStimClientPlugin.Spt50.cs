using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using VitalStim.Client.Patches;

namespace VitalStim.Client;

[BepInPlugin(ClientPluginInfo.Guid, ClientPluginInfo.Name, ClientPluginInfo.Version)]
public sealed class VitalStimClientPlugin : BasePlugin
{
    internal static ManualLogSource? PluginLog { get; private set; }
    internal static VitalStimClientConfig? PluginConfig { get; private set; }

    private PlayerHealthEffectAddedPatch? _walkPatch;

    public override void Load()
    {
        PluginLog = Log;

        try
        {
            PluginConfig = new VitalStimClientConfig(Config);

            _walkPatch = new PlayerHealthEffectAddedPatch();
            _walkPatch.Enable();

            Log.LogInfo($"[{ClientPluginInfo.Name}] Client ready v{ClientPluginInfo.Version} (SPT 5.0 IL2CPP)");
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
