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
    public string? Url { get; init; }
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
    CustomItemService customItemService,
    GlobalTable globalTable,
    TradersTable tradersTable,
    ISptLogger<VitalStimPlugin> logger) : IOnLoad
{
    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        try
        {
            string modDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location)
                ?? AppContext.BaseDirectory;

            (VitalStimConfig config, IReadOnlyList<string> warnings) = VitalStimConfigLoader.LoadFromDirectory(modDir);
            foreach (string warning in warnings)
            {
                logger.Warning($"[{VitalStimConstants.ModName}] {warning}");
            }

            // Always register the buff and item template even when disabled so existing profiles stay save-safe.
            int buffCount = VitalStimRegistrar.RegisterStimulatorBuffs(globalTable, config);
            NewItemFromCloneDetails cloneDetails = VitalStimRegistrar.BuildCloneDetails(config);
            CreateItemResult createResult = customItemService.CreateItemFromClone(cloneDetails, Assembly.GetExecutingAssembly());

            if (!createResult.Success)
            {
                logger.Error(
                    $"[{VitalStimConstants.ModName}] Failed to register item '{VitalStimConstants.VitalStimTemplateId}': "
                    + string.Join("; ", createResult.Errors));
                return Task.CompletedTask;
            }

            if (!config.Enabled)
            {
                logger.Info(
                    $"[{VitalStimConstants.ModName}] Disabled in config.json; template kept registered for save safety and trader offer skipped.");
                return Task.CompletedTask;
            }

            bool addedTrader = false;
            if (config.AddTherapistOffer)
            {
                addedTrader = VitalStimRegistrar.AddTherapistOffer(tradersTable, config);
                if (!addedTrader)
                {
                    logger.Warning($"[{VitalStimConstants.ModName}] Therapist trader assort was unavailable; skipped trader offer.");
                }
            }

            logger.Success(
                $"[{VitalStimConstants.ModName}] Ready v{VitalStimConstants.ModVersion} "
                + $"(tpl={VitalStimConstants.VitalStimTemplateId}, maxHp={config.MaxHpResource}, "
                + $"retention={config.HealthPenaltyMin:0}-{config.HealthPenaltyMax:0}%, "
                + $"buffs={buffCount}, therapist={(addedTrader ? $"LL{config.TherapistLoyaltyLevel} @ {config.TherapistPriceRoubles:0} RUB" : "off")}).");
        }
        catch (Exception ex)
        {
            logger.Error($"[{VitalStimConstants.ModName}] Failed during startup: {ex}");
        }

        return Task.CompletedTask;
    }
}
