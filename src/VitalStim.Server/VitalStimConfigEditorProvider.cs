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
            RuntimeConfig = configState.RuntimeConfig,
            RuntimeType = typeof(VitalStimConfig),
            FilePath = configState.ConfigFilePath,
            FileName = VitalStimConstants.ConfigFileName,
#if !SPT41
            UsePresets = false,
#endif
            LoadFromDiskAsync = LoadFromDiskAsync,
            SaveToDiskAsync = SaveToDiskAsync,
            ApplyToRuntimeAsync = ApplyToRuntimeAsync,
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
        VitalStimConfig toSave;
        if (updatedConfig is VitalStimConfig typed)
        {
            (toSave, IReadOnlyList<string> warnings) = VitalStimConfigLoader.Sanitize(typed);
            LogWarnings(warnings);
        }
        else
        {
            logger.Warning($"[{VitalStimConstants.ModName}] Unexpected SIC config type '{updatedConfig?.GetType().Name ?? "null"}'; keeping current config.");
            toSave = configState.Current;
        }

        await VitalStimConfigLoader.SaveToFileAsync(configState.ConfigFilePath, toSave, cancellationToken).ConfigureAwait(false);
        logger.Info(
            $"[{VitalStimConstants.ModName}] Saved {VitalStimConstants.ConfigFileName} from SIC "
            + $"(enabled={toSave.Enabled}, safeUninstall={toSave.SafeUninstallMode}, maxHp={toSave.MaxHpResource}, "
            + $"flea={toSave.FleaPriceRoubles:0} RUB, "
            + $"therapist={(toSave.AddTherapistOffer ? $"LL{toSave.TherapistLoyaltyLevel} @ {toSave.TherapistPriceRoubles:0} RUB" : "off")}).");
    }

    internal ValueTask ApplyToRuntimeAsync(object updatedConfig, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            if (updatedConfig is not VitalStimConfig typed)
            {
                logger.Warning($"[{VitalStimConstants.ModName}] Unexpected SIC config type '{updatedConfig?.GetType().Name ?? "null"}'; keeping current config.");
                return ValueTask.CompletedTask;
            }

            (VitalStimConfig sanitized, IReadOnlyList<string> warnings) = configState.Update(typed);
            LogWarnings(warnings);

            VitalStimApplySummary summary = VitalStimRegistrar.ApplyRuntimeConfig(
                globalTable,
                templateTable,
                tradersTable,
                hideoutTable,
                sanitized);

            bool lootActive = sanitized.Enabled && !sanitized.SafeUninstallMode && sanitized.EnableLootSpawns && sanitized.LootSpawnWeightMultiplier > 0;
            logger.Info(
                $"[{VitalStimConstants.ModName}] SIC config applied live "
                + $"(enabled={sanitized.Enabled}, safeUninstall={sanitized.SafeUninstallMode}, "
                + $"maxHp={sanitized.MaxHpResource}, retention={sanitized.HealthPenaltyMin:0}-{sanitized.HealthPenaltyMax:0}%, "
                + $"buffs={summary.BuffCount}, flea={summary.ResolvedFleaPrice:0} RUB, "
                + $"therapist={(summary.TherapistOfferActive ? $"LL{sanitized.TherapistLoyaltyLevel} @ {sanitized.TherapistPriceRoubles:0} RUB" : "off")}, "
                + $"craft={(summary.MedstationCraftActive ? $"Medstation Lv{sanitized.MedstationLevel} x{sanitized.CraftOutputCount}" : "off")}, "
                + $"loot={(lootActive ? $"x{sanitized.LootSpawnWeightMultiplier:0.##}" : "off")}).");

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

    private void LogWarnings(IReadOnlyList<string> warnings)
    {
        foreach (string warning in warnings)
        {
            logger.Warning($"[{VitalStimConstants.ModName}] {warning}");
        }
    }
}
