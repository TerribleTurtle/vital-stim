using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Web.Models.Configs;
using SPTarkov.Server.Web.Services;

namespace VitalStim.Server;

/// <summary>
/// Exposes <c>config.json</c> in SPT's built-in Server Information Center (SIC) Config Editor
/// with per-field salvage on disk load and live runtime re-application on edit.
/// </summary>
[Injectable(InjectionType.Singleton)]
public sealed class VitalStimConfigEditorProvider(
    VitalStimConfigState configState,
    GlobalTable globalTable,
    TemplateTable templateTable,
    TradersTable tradersTable,
    HideoutTable hideoutTable,
    ISptLogger<VitalStimConfigEditorProvider> logger) : IConfigEditorConfigProvider
{
    public IEnumerable<ConfigEditorConfigRegistration> GetConfigs()
    {
        yield return new ConfigEditorConfigRegistration
        {
            Id = VitalStimConstants.SicConfigId,
            DisplayName = VitalStimConstants.SicDisplayName,
            RuntimeConfig = configState.Current,
            RuntimeType = typeof(VitalStimConfig),
            FilePath = configState.ConfigFilePath,
            FileName = VitalStimConstants.ConfigFileName,
#if !SPT41
            UsePresets = false,
#endif
            LoadFromDiskAsync = LoadFromDiskAsync,
            SaveToDiskAsync = SaveToDiskAsync,
            ApplyToRuntimeAsync = ApplyToRuntimeAsync,
            OnAppliedToRuntimeAsync = OnAppliedToRuntimeAsync,
        };
    }

    internal ValueTask<object?> LoadFromDiskAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        (VitalStimConfig loaded, IReadOnlyList<string> warnings) = VitalStimConfigLoader.LoadFromFile(configState.ConfigFilePath);
        LogWarnings(warnings);
        return ValueTask.FromResult<object?>(loaded);
    }

    internal async ValueTask SaveToDiskAsync(object updatedConfig, CancellationToken cancellationToken)
    {
        VitalStimConfig sanitized = ExtractAndSanitize(updatedConfig);
        await VitalStimConfigLoader.SaveToFileAsync(configState.ConfigFilePath, sanitized, cancellationToken).ConfigureAwait(false);
    }

    internal ValueTask ApplyToRuntimeAsync(object updatedConfig, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        VitalStimConfig sanitized = ExtractAndSanitize(updatedConfig);
        configState.Update(sanitized);
        return ValueTask.CompletedTask;
    }

    internal ValueTask OnAppliedToRuntimeAsync(object updatedConfig, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            VitalStimConfig sanitized = ExtractAndSanitize(updatedConfig);
            configState.Update(sanitized);

            VitalStimApplySummary summary = VitalStimRegistrar.ApplyRuntimeConfig(
                globalTable,
                templateTable,
                tradersTable,
                hideoutTable,
                sanitized);

            logger.Info(
                $"[{VitalStimConstants.ModName}] SIC config applied live "
                + $"(enabled={sanitized.Enabled}, safeUninstall={sanitized.SafeUninstallMode}, "
                + $"flea={summary.ResolvedFleaPrice:0} RUB, therapist={(summary.TherapistOfferActive ? $"LL{sanitized.TherapistLoyaltyLevel}" : "off")}, "
                + $"craft={(summary.MedstationCraftActive ? $"Medstation Lv{sanitized.MedstationLevel} x{sanitized.CraftOutputCount}" : "off")}).");

            if (sanitized.SafeUninstallMode)
            {
                logger.Warning(
                    $"[{VitalStimConstants.ModName}] SafeUninstallMode was enabled live in SIC: save config.json and restart the SPT server "
                    + "to run the full profile scrub before deleting the mod.");
            }
        }
        catch (Exception ex)
        {
            logger.Error($"[{VitalStimConstants.ModName}] Failed applying SIC config to runtime: {ex}");
        }

        return ValueTask.CompletedTask;
    }

    private VitalStimConfig ExtractAndSanitize(object candidate)
    {
        if (candidate is not VitalStimConfig typed)
        {
            logger.Warning($"[{VitalStimConstants.ModName}] Unexpected SIC config type '{candidate?.GetType().Name ?? "null"}'; keeping current config.");
            return configState.Current;
        }

        (VitalStimConfig sanitized, IReadOnlyList<string> warnings) = VitalStimConfigLoader.Sanitize(typed);
        LogWarnings(warnings);
        return sanitized;
    }

    private void LogWarnings(IReadOnlyList<string> warnings)
    {
        foreach (string warning in warnings)
        {
            logger.Warning($"[{VitalStimConstants.ModName}] {warning}");
        }
    }
}
