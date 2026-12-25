using System.Reflection;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Spt.Mod;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Services.Modding.Custom;

namespace VitalStim.Server;

public sealed record ModMetadata : IModMetadata
{
    public string ModGuid { get; init; } = VitalStimConstants.ModGuid;
    public string Name { get; init; } = VitalStimConstants.ModName;
    public string Author { get; init; } = VitalStimConstants.ModAuthor;
    public SemanticVersioning.Version Version { get; init; } = new(VitalStimConstants.ModVersion);
    public SemanticVersioning.Range SptVersion { get; init; } = new(VitalStimConstants.SptVersionRange);
    public List<string>? Incompatibilities { get; init; }
    public Dictionary<string, SemanticVersioning.Range>? ModDependencies { get; init; }
    public string? Url { get; init; } = VitalStimConstants.ModUrl;
    public bool HasPrepatcher { get; init; }
    public string License { get; init; } = VitalStimConstants.ModLicense;
    public List<string>? Contributors { get; init; }
}

/// <summary>
/// Registers the Vital Stim surgical injector template during <see cref="OnLoadOrder.Preload"/>
/// so it exists before handbook caches, profile integrity snapshots, trader callbacks, and flea builds run.
/// </summary>
[Injectable(TypePriority = OnLoadOrder.Preload + 10)]
public sealed class VitalStimPlugin(
    VitalStimConfigState configState,
    CustomItemService customItemService,
    GlobalTable globalTable,
    TemplateTable templateTable,
    TradersTable tradersTable,
    HideoutTable hideoutTable,
    LocationTable locationTable,
    ISptLogger<VitalStimPlugin> logger) : IOnLoad
{
    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        try
        {
            string modDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location)
                ?? AppContext.BaseDirectory;
            string configPath = Path.Combine(modDir, VitalStimConstants.ConfigFileName);
            configState.ConfigurePath(configPath);

            (VitalStimConfig loadedConfig, IReadOnlyList<string> loadWarnings) = VitalStimConfigLoader.LoadFromFile(configPath);
            (VitalStimConfig config, IReadOnlyList<string> stateWarnings) = configState.Update(loadedConfig);

            foreach (string warning in loadWarnings.Concat(stateWarnings))
            {
                logger.Warning($"[{VitalStimConstants.ModName}] {warning}");
            }

            // Always register the buff and item template even when disabled or in SafeUninstallMode
            // so existing profiles load cleanly without deserialization errors.
            VitalStimRegistrar.RegisterStimulatorBuffs(globalTable, config);
            double resolvedFleaPrice = VitalStimRegistrar.ResolveFleaPrice(templateTable, config);
            NewItemFromCloneDetails cloneDetails = VitalStimRegistrar.BuildCloneDetails(config, resolvedFleaPrice);
            CreateItemResult createResult = customItemService.CreateItemFromClone(cloneDetails, Assembly.GetExecutingAssembly());

            if (!createResult.Success)
            {
                logger.Error(
                    $"[{VitalStimConstants.ModName}] Failed to register item '{VitalStimConstants.VitalStimTemplateId}': "
                    + string.Join("; ", createResult.Errors));
                return Task.CompletedTask;
            }

            VitalStimApplySummary summary = VitalStimRegistrar.ApplyRuntimeConfig(
                globalTable,
                templateTable,
                tradersTable,
                hideoutTable,
                config);

            int hookedLocations = VitalStimRegistrar.RegisterLootSpawns(locationTable, configState);

            if (config.SafeUninstallMode)
            {
                logger.Warning(
                    $"[{VitalStimConstants.ModName}] SafeUninstallMode enabled; template kept registered for clean profile load, "
                    + "trader/craft/loot disabled, and profile scrub scheduled after SaveCallbacks.");
                return Task.CompletedTask;
            }

            if (!config.Enabled)
            {
                logger.Info(
                    $"[{VitalStimConstants.ModName}] Disabled in config.json; template kept registered for save safety and trader/craft/loot skipped.");
                return Task.CompletedTask;
            }

            logger.Success(
                $"[{VitalStimConstants.ModName}] Ready v{VitalStimConstants.ModVersion} "
                + $"(tpl={VitalStimConstants.VitalStimTemplateId}, maxHp={config.MaxHpResource}, "
                + $"retention={config.HealthPenaltyMin:0}-{config.HealthPenaltyMax:0}%, "
                + $"buffs={summary.BuffCount}, flea={summary.ResolvedFleaPrice:0} RUB, "
                + $"therapist={(summary.TherapistOfferActive ? $"LL{config.TherapistLoyaltyLevel} @ {config.TherapistPriceRoubles:0} RUB" : "off")}, "
                + $"craft={(summary.MedstationCraftActive ? $"Medstation Lv{config.MedstationLevel} x{config.CraftOutputCount}" : "off")}, "
                + $"loot={(config.EnableLootSpawns ? $"{hookedLocations} maps x{config.LootSpawnWeightMultiplier:0.##}" : "off")}).");
        }
        catch (Exception ex)
        {
            logger.Error($"[{VitalStimConstants.ModName}] Failed during startup: {ex}");
        }

        return Task.CompletedTask;
    }
}
