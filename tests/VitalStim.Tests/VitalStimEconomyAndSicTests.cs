using System.Runtime.CompilerServices;
using Microsoft.Extensions.Logging;
using SPTarkov.Common.Models.Logging;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Eft.Hideout;
using SPTarkov.Server.Core.Models.Enums.Hideout;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Web.Models.Configs;
using VitalStim.Server;

namespace VitalStim.Tests;

public sealed class VitalStimEconomyAndSicTests
{
    [Fact]
    public void ConfigParser_PerFieldSalvage_PreservesValidFieldsWhenSomeHaveWrongTypes()
    {
        const string json = """
        {
          "enabled": true,
          "maxHpResource": "not-an-int",
          "useLiveFleaPriceAnchor": 12345,
          "backgroundColor": "orange",
          "therapistLoyaltyLevel": 4,
          "craftOutputCount": 3,
          "lootSpawnWeightMultiplier": 0.5
        }
        """;

        (VitalStimConfig config, IReadOnlyList<string> warnings) = VitalStimConfigLoader.ParseAndValidate(json);

        Assert.Equal(2, warnings.Count);
        Assert.Contains(warnings, w => w.Contains("maxHpResource", StringComparison.Ordinal));
        Assert.Contains(warnings, w => w.Contains("useLiveFleaPriceAnchor", StringComparison.Ordinal));

        // Broken fields fell back to defaults; valid user settings were salvaged.
        Assert.Equal(1, config.MaxHpResource);
        Assert.False(config.UseLiveFleaPriceAnchor);
        Assert.Equal("orange", config.BackgroundColor);
        Assert.Equal(4, config.TherapistLoyaltyLevel);
        Assert.Equal(3, config.CraftOutputCount);
        Assert.Equal(0.5, config.LootSpawnWeightMultiplier);
    }

    [Fact]
    public async Task ConfigLoader_SaveAndReloadRoundTrip_PreservesValuesWithZeroWarnings()
    {
        string tempDir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"vitalstim_cfg_{Guid.NewGuid():N}");
        string configPath = System.IO.Path.Combine(tempDir, VitalStimConstants.ConfigFileName);

        try
        {
            VitalStimConfig custom = new()
            {
                TherapistLoyaltyLevel = 4,
                TherapistBuyLimit = 2,
                UseLiveFleaPriceAnchor = true,
                FleaPriceAnchorMultiplier = 0.6,
                MedstationLevel = 3,
                CraftOutputCount = 1,
                LootSpawnWeightMultiplier = 0.25,
                SafeUninstallMode = true,
                SafeUninstallRefundRoubles = false,
            };

            await VitalStimConfigLoader.SaveToFileAsync(configPath, custom);
            (VitalStimConfig reloaded, IReadOnlyList<string> warnings) = VitalStimConfigLoader.LoadFromFile(configPath);

            Assert.Empty(warnings);
            Assert.Equal(custom, reloaded);
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }

    [Fact]
    public void ResolveFleaPrice_RespectsLiveAnchorToggleAndHandbookFloor()
    {
        TemplateTable templates = CreateTemplateTable(
            prices: new Dictionary<MongoId, double>
            {
                [new MongoId(VitalStimConstants.PropitalTemplateId)] = 60000,
                [new MongoId(VitalStimConstants.CmsTemplateId)] = 30000,
            });

        VitalStimConfig fixedConfig = new()
        {
            HandbookPriceRoubles = 25000,
            FleaPriceRoubles = 50000,
            UseLiveFleaPriceAnchor = false,
        };
        Assert.Equal(50000, VitalStimRegistrar.ResolveFleaPrice(templates, fixedConfig));

        VitalStimConfig anchoredConfig = fixedConfig with
        {
            UseLiveFleaPriceAnchor = true,
            FleaPriceAnchorMultiplier = 0.55,
        };
        // (60000 + 30000) * 0.55 = 49500
        Assert.Equal(49500, VitalStimRegistrar.ResolveFleaPrice(templates, anchoredConfig));

        // Anchored price must never drop below HandbookPriceRoubles.
        VitalStimConfig lowMultiplierConfig = anchoredConfig with { FleaPriceAnchorMultiplier = 0.1 };
        Assert.Equal(25000, VitalStimRegistrar.ResolveFleaPrice(templates, lowMultiplierConfig));

        // Missing anchor falls back cleanly to FleaPriceRoubles.
        TemplateTable emptyPrices = CreateTemplateTable(prices: []);
        Assert.Equal(50000, VitalStimRegistrar.ResolveFleaPrice(emptyPrices, anchoredConfig));
    }

    [Fact]
    public void ConfigureMedstationCraft_IsIdempotentAndAvoidsDurabilityCheeseReagents()
    {
        HideoutTable hideoutTable = CreateHideoutTable();

        VitalStimConfig config = new()
        {
            MedstationLevel = 2,
            CraftTimeSeconds = 3600,
            CraftOutputCount = 2,
        };

        Assert.True(VitalStimRegistrar.ConfigureMedstationCraft(hideoutTable, config));
        Assert.True(VitalStimRegistrar.ConfigureMedstationCraft(hideoutTable, config with { MedstationLevel = 3, CraftOutputCount = 1 }));

        Assert.NotNull(hideoutTable.Production.Recipes);
        HideoutProduction recipe = Assert.Single(hideoutTable.Production.Recipes);
        Assert.Equal(new MongoId(VitalStimConstants.MedstationRecipeId), recipe.Id);
        Assert.Equal(HideoutAreas.MedStation, recipe.AreaType);
        Assert.Equal(new MongoId(VitalStimConstants.VitalStimTemplateId), recipe.EndProduct);
        Assert.Equal(1, recipe.Count);
        Assert.Equal(3600, recipe.ProductionTime);

        Assert.NotNull(recipe.Requirements);
        Requirement areaReq = Assert.Single(recipe.Requirements, r => r.Type == "Area");
        Assert.Equal((int)HideoutAreas.MedStation, areaReq.AreaType);
        Assert.Equal(3, areaReq.RequiredLevel);

        Dictionary<string, int?> itemReagents = recipe.Requirements
            .Where(r => r.Type == "Item")
            .ToDictionary(r => r.TemplateId!.Value.ToString(), r => r.Count);

        Assert.Equal(3, itemReagents.Count);
        Assert.Equal(1, itemReagents[VitalStimConstants.PropitalTemplateId]);
        Assert.Equal(2, itemReagents[VitalStimConstants.PileOfMedsTemplateId]);
        Assert.Equal(1, itemReagents[VitalStimConstants.DisposableSyringeTemplateId]);
        Assert.DoesNotContain(VitalStimConstants.CmsTemplateId, itemReagents.Keys);
        Assert.DoesNotContain(recipe.Requirements, r => r.Type == "Tool");

        Assert.True(VitalStimRegistrar.RemoveMedstationCraft(hideoutTable));
        Assert.Empty(hideoutTable.Production.Recipes);
    }

    [Fact]
    public void LootSpawns_StaticAndLoose_CloneDonorAndMedicalContainersIdempotently()
    {
        MongoId labsSportBag = new("578f87a3245977356274f2cb");
        MongoId medBox = new(VitalStimConstants.MedBoxContainerId);

        Dictionary<MongoId, StaticLootDetails> staticLoot = new()
        {
            [labsSportBag] = new StaticLootDetails
            {
                ItemDistribution =
                [
                    new ItemDistribution
                    {
                        Tpl = new MongoId(VitalStimConstants.DonorStimTemplateId),
                        RelativeProbability = 40,
                    },
                ],
            },
            [medBox] = new StaticLootDetails
            {
                ItemDistribution =
                [
                    new ItemDistribution
                    {
                        Tpl = new MongoId(VitalStimConstants.PropitalTemplateId),
                        RelativeProbability = 100,
                    },
                ],
            },
        };

        LooseLoot looseLoot = new()
        {
            Spawnpoints =
            [
                new Spawnpoint
                {
                    LocationId = "lab_stim_01",
                    Template = CreateSpawnpointTemplate(
                        "lab_stim_01",
                        [
                            new SptLootItem
                            {
                                Id = new MongoId(),
                                Template = new MongoId(VitalStimConstants.DonorStimTemplateId),
                                ComposedKey = "sj12_root",
                            },
                        ]),
                    ItemDistribution =
                    [
                        new LooseLootItemDistribution
                        {
                            ComposedKey = new ComposedKey { Key = "sj12_root" },
                            RelativeProbability = 20,
                        },
                    ],
                },
            ],
        };

        VitalStimConfig config = new() { LootSpawnWeightMultiplier = 0.35 };

        Assert.Equal(2, VitalStimRegistrar.ApplyStaticLootSpawns(staticLoot, config));
        // Re-applying with same config replaces cleanly without duplicating entries.
        Assert.Equal(2, VitalStimRegistrar.ApplyStaticLootSpawns(staticLoot, config));

        ItemDistribution sportEntry = Assert.Single(staticLoot[labsSportBag].ItemDistribution!, e => e.Tpl == new MongoId(VitalStimConstants.VitalStimTemplateId));
        Assert.Equal(14f, sportEntry.RelativeProbability);

        ItemDistribution medBoxEntry = Assert.Single(staticLoot[medBox].ItemDistribution!, e => e.Tpl == new MongoId(VitalStimConstants.VitalStimTemplateId));
        Assert.Equal(7f, medBoxEntry.RelativeProbability);

        Assert.Equal(1, VitalStimRegistrar.ApplyLooseLootSpawns(looseLoot, config));
        Assert.Equal(1, VitalStimRegistrar.ApplyLooseLootSpawns(looseLoot, config));

        Spawnpoint sp = Assert.Single(looseLoot.Spawnpoints);
        SptLootItem clonedLoose = Assert.Single(sp.Template!.Items!, i => i.Template == new MongoId(VitalStimConstants.VitalStimTemplateId));
        Assert.Equal("sj12_root_vitalstim", clonedLoose.ComposedKey);

        LooseLootItemDistribution looseDist = Assert.Single(sp.ItemDistribution!, d => d.ComposedKey?.Key == "sj12_root_vitalstim");
        Assert.Equal(7, looseDist.RelativeProbability);

        // Disabling loot spawns strips previously injected entries cleanly.
        Assert.Equal(0, VitalStimRegistrar.ApplyStaticLootSpawns(staticLoot, config with { EnableLootSpawns = false }));
        Assert.Equal(0, VitalStimRegistrar.ApplyLooseLootSpawns(looseLoot, config with { SafeUninstallMode = true }));
        Assert.DoesNotContain(staticLoot[labsSportBag].ItemDistribution!, e => e.Tpl == new MongoId(VitalStimConstants.VitalStimTemplateId));
        Assert.DoesNotContain(sp.Template!.Items!, i => i.Template == new MongoId(VitalStimConstants.VitalStimTemplateId));
    }

    [Fact]
    public void ShouldHookLocationLoot_SkipsNonExtractiveGroundZeroTutorialAndNonRaidMaps()
    {
        Assert.False(VitalStimRegistrar.ShouldHookLocationLoot(null));
        Assert.False(VitalStimRegistrar.ShouldHookLocationLoot(""));
        Assert.False(VitalStimRegistrar.ShouldHookLocationLoot("sandbox_start"));
        Assert.False(VitalStimRegistrar.ShouldHookLocationLoot("Sandbox_start"));
        Assert.False(VitalStimRegistrar.ShouldHookLocationLoot("develop"));
        Assert.False(VitalStimRegistrar.ShouldHookLocationLoot("hideout"));
        Assert.False(VitalStimRegistrar.ShouldHookLocationLoot("terminal_ui"));

        Assert.True(VitalStimRegistrar.ShouldHookLocationLoot("laboratory"));
        Assert.True(VitalStimRegistrar.ShouldHookLocationLoot("laboratory_dark"));
        Assert.True(VitalStimRegistrar.ShouldHookLocationLoot("sandbox"));
        Assert.True(VitalStimRegistrar.ShouldHookLocationLoot("sandbox_high"));
        Assert.True(VitalStimRegistrar.ShouldHookLocationLoot("tarkovstreets"));
    }

    [Fact]
    public void LootSpawns_SkippedWhenDisabledOrInSafeUninstallMode()
    {
        Dictionary<MongoId, StaticLootDetails> staticLoot = new()
        {
            [new MongoId(VitalStimConstants.MedBoxContainerId)] = new StaticLootDetails
            {
                ItemDistribution =
                [
                    new ItemDistribution
                    {
                        Tpl = new MongoId(VitalStimConstants.DonorStimTemplateId),
                        RelativeProbability = 50,
                    },
                ],
            },
        };

        Assert.Equal(0, VitalStimRegistrar.ApplyStaticLootSpawns(staticLoot, new VitalStimConfig { EnableLootSpawns = false }));
        Assert.Equal(0, VitalStimRegistrar.ApplyStaticLootSpawns(staticLoot, new VitalStimConfig { Enabled = false }));
        Assert.Equal(0, VitalStimRegistrar.ApplyStaticLootSpawns(staticLoot, new VitalStimConfig { SafeUninstallMode = true }));
        Assert.Single(staticLoot[new MongoId(VitalStimConstants.MedBoxContainerId)].ItemDistribution!);
    }

    [Fact]
    public void StaticLootSpawns_MedicalContainers_FallbackToCmsAndMorphineAndStripCleanly()
    {
        MongoId vitalStimId = new(VitalStimConstants.VitalStimTemplateId);
        MongoId medBag = new(VitalStimConstants.MedBagContainerId);
        MongoId medCrate = new(VitalStimConstants.MedCrateContainerId);
        MongoId medBox = new(VitalStimConstants.MedBoxContainerId);

        Dictionary<MongoId, StaticLootDetails> staticLoot = new()
        {
            // SPT 5.0 MedBag: no SJ12 or Propital; falls back to CMS (100 * 0.20 * 0.35 = 7).
            [medBag] = new StaticLootDetails
            {
                ItemDistribution =
                [
                    new ItemDistribution
                    {
                        Tpl = new MongoId(VitalStimConstants.CmsTemplateId),
                        RelativeProbability = 100,
                    },
                    new ItemDistribution
                    {
                        Tpl = new MongoId(VitalStimConstants.MorphineTemplateId),
                        RelativeProbability = 500,
                    },
                ],
            },
            // SPT 5.0 MedCrate: tiny CMS weight enforces min 1.0 floor (5 * 0.20 * 0.35 = 0.35 -> 1).
            [medCrate] = new StaticLootDetails
            {
                ItemDistribution =
                [
                    new ItemDistribution
                    {
                        Tpl = new MongoId(VitalStimConstants.CmsTemplateId),
                        RelativeProbability = 5,
                    },
                ],
            },
            // SPT 4.1.7 MedBox: no SJ12, Propital, or CMS; falls back to Morphine (200 * 0.20 * 0.35 = 14).
            [medBox] = new StaticLootDetails
            {
                ItemDistribution =
                [
                    new ItemDistribution
                    {
                        Tpl = new MongoId(VitalStimConstants.MorphineTemplateId),
                        RelativeProbability = 200,
                    },
                ],
            },
        };

        VitalStimConfig config = new() { LootSpawnWeightMultiplier = 0.35 };

        Assert.Equal(3, VitalStimRegistrar.ApplyStaticLootSpawns(staticLoot, config));
        // Re-applying is idempotent.
        Assert.Equal(3, VitalStimRegistrar.ApplyStaticLootSpawns(staticLoot, config));

        Assert.Equal(7f, Assert.Single(staticLoot[medBag].ItemDistribution!, e => e.Tpl == vitalStimId).RelativeProbability);
        Assert.Equal(1f, Assert.Single(staticLoot[medCrate].ItemDistribution!, e => e.Tpl == vitalStimId).RelativeProbability);
        Assert.Equal(14f, Assert.Single(staticLoot[medBox].ItemDistribution!, e => e.Tpl == vitalStimId).RelativeProbability);

        // Disabling loot spawns strips all injected entries.
        Assert.Equal(0, VitalStimRegistrar.ApplyStaticLootSpawns(staticLoot, config with { EnableLootSpawns = false }));
        Assert.DoesNotContain(staticLoot[medBag].ItemDistribution!, e => e.Tpl == vitalStimId);
        Assert.DoesNotContain(staticLoot[medCrate].ItemDistribution!, e => e.Tpl == vitalStimId);
        Assert.DoesNotContain(staticLoot[medBox].ItemDistribution!, e => e.Tpl == vitalStimId);

        // Re-inject then verify SafeUninstallMode also strips all injected entries.
        Assert.Equal(3, VitalStimRegistrar.ApplyStaticLootSpawns(staticLoot, config));
        Assert.Equal(0, VitalStimRegistrar.ApplyStaticLootSpawns(staticLoot, config with { SafeUninstallMode = true }));
        Assert.DoesNotContain(staticLoot[medBag].ItemDistribution!, e => e.Tpl == vitalStimId);
        Assert.DoesNotContain(staticLoot[medCrate].ItemDistribution!, e => e.Tpl == vitalStimId);
        Assert.DoesNotContain(staticLoot[medBox].ItemDistribution!, e => e.Tpl == vitalStimId);
    }

    [Fact]
    public void StaticLootSpawns_EnforcesDonorAndAnchorPrecedenceAndExcludesNonMedicalContainers()
    {
        MongoId vitalStimId = new(VitalStimConstants.VitalStimTemplateId);
        MongoId medBag = new(VitalStimConstants.MedBagContainerId);
        MongoId medBox = new(VitalStimConstants.MedBoxContainerId);
        MongoId medCrate = new(VitalStimConstants.MedCrateContainerId);
        MongoId nonMedicalDrawer = new("578f87b7245977356274f2cd");

        Dictionary<MongoId, StaticLootDetails> staticLoot = new()
        {
            // SJ12 donor beats Propital/CMS/Morphine (uses direct 1.0x multiplier: 100 * 0.35 = 35).
            [medBag] = new StaticLootDetails
            {
                ItemDistribution =
                [
                    new ItemDistribution { Tpl = new MongoId(VitalStimConstants.DonorStimTemplateId), RelativeProbability = 100 },
                    new ItemDistribution { Tpl = new MongoId(VitalStimConstants.PropitalTemplateId), RelativeProbability = 500 },
                    new ItemDistribution { Tpl = new MongoId(VitalStimConstants.CmsTemplateId), RelativeProbability = 500 },
                    new ItemDistribution { Tpl = new MongoId(VitalStimConstants.MorphineTemplateId), RelativeProbability = 500 },
                ],
            },
            // Propital beats CMS and Morphine inside medical container (100 * 0.20 * 0.35 = 7).
            [medBox] = new StaticLootDetails
            {
                ItemDistribution =
                [
                    new ItemDistribution { Tpl = new MongoId(VitalStimConstants.MorphineTemplateId), RelativeProbability = 500 },
                    new ItemDistribution { Tpl = new MongoId(VitalStimConstants.CmsTemplateId), RelativeProbability = 300 },
                    new ItemDistribution { Tpl = new MongoId(VitalStimConstants.PropitalTemplateId), RelativeProbability = 100 },
                ],
            },
            // Zero-weight Propital is skipped in favor of positive-weight CMS (200 * 0.20 * 0.35 = 14).
            [medCrate] = new StaticLootDetails
            {
                ItemDistribution =
                [
                    new ItemDistribution { Tpl = new MongoId(VitalStimConstants.PropitalTemplateId), RelativeProbability = 0 },
                    new ItemDistribution { Tpl = new MongoId(VitalStimConstants.CmsTemplateId), RelativeProbability = 200 },
                    new ItemDistribution { Tpl = new MongoId(VitalStimConstants.MorphineTemplateId), RelativeProbability = 500 },
                ],
            },
            // Non-medical container without SJ12 is never injected even with Propital/CMS/Morphine.
            [nonMedicalDrawer] = new StaticLootDetails
            {
                ItemDistribution =
                [
                    new ItemDistribution { Tpl = new MongoId(VitalStimConstants.PropitalTemplateId), RelativeProbability = 100 },
                    new ItemDistribution { Tpl = new MongoId(VitalStimConstants.CmsTemplateId), RelativeProbability = 100 },
                    new ItemDistribution { Tpl = new MongoId(VitalStimConstants.MorphineTemplateId), RelativeProbability = 100 },
                ],
            },
        };

        VitalStimConfig config = new() { LootSpawnWeightMultiplier = 0.35 };

        Assert.Equal(3, VitalStimRegistrar.ApplyStaticLootSpawns(staticLoot, config));

        Assert.Equal(35f, Assert.Single(staticLoot[medBag].ItemDistribution!, e => e.Tpl == vitalStimId).RelativeProbability);
        Assert.Equal(7f, Assert.Single(staticLoot[medBox].ItemDistribution!, e => e.Tpl == vitalStimId).RelativeProbability);
        Assert.Equal(14f, Assert.Single(staticLoot[medCrate].ItemDistribution!, e => e.Tpl == vitalStimId).RelativeProbability);
        Assert.DoesNotContain(staticLoot[nonMedicalDrawer].ItemDistribution!, e => e.Tpl == vitalStimId);
    }

    [Fact]
    public async Task SicConfigEditorProvider_AppliesLiveRuntimeChangesAndHonorsSafeUninstallToggle()
    {
        string tempDir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"vitalstim_sic_{Guid.NewGuid():N}");
        string configPath = System.IO.Path.Combine(tempDir, VitalStimConstants.ConfigFileName);

        try
        {
            VitalStimConfigState configState = new();
            configState.ConfigurePath(configPath);

            GlobalTable globalTable = CreateGlobalTable();

            MongoId itemId = new(VitalStimConstants.VitalStimTemplateId);
            TemplateTable templateTable = CreateTemplateTable(
                items: new Dictionary<MongoId, TemplateItem>
                {
                    [itemId] = new TemplateItem
                    {
                        Id = itemId,
                        Properties = new TemplateItemProperties(),
                    },
                },
                handbook: new HandbookBase
                {
                    Categories = [],
                    Items =
                    [
                        new HandbookItem
                        {
                            Id = itemId,
                            Price = 25000,
                        },
                    ],
                },
                prices: new Dictionary<MongoId, double>
                {
                    [itemId] = 50000,
                    [new MongoId(VitalStimConstants.PropitalTemplateId)] = 60000,
                    [new MongoId(VitalStimConstants.CmsTemplateId)] = 30000,
                });

            (TradersTable tradersTable, Trader therapist) = VitalStimTestHelpers.CreateTherapistTable();

            HideoutTable hideoutTable = CreateHideoutTable();

            RecordingLogger<VitalStimConfigEditorProvider> logger = new();
            VitalStimConfigEditorProvider provider = new(
                configState,
                globalTable,
                templateTable,
                tradersTable,
                hideoutTable,
                logger);

            ConfigEditorConfigRegistration registration = Assert.Single(provider.GetConfigs());
            Assert.Equal(VitalStimConstants.SicConfigId, registration.Id);
            Assert.Equal(VitalStimConstants.SicDisplayName, registration.DisplayName);
            Assert.Equal(typeof(VitalStimConfig), registration.RuntimeType);
#if !SPT41
            Assert.False(registration.UsePresets);
#endif
            Assert.NotNull(registration.ApplyToRuntimeAsync);
            // SPT Web passes stale Registration.RuntimeConfig into OnAppliedToRuntimeAsync;
            // keeping it null prevents live edits from silently rolling back.
            Assert.Null(registration.OnAppliedToRuntimeAsync);

            VitalStimConfig updated = new()
            {
                MaxHpResource = 2,
                TherapistLoyaltyLevel = 4,
                TherapistPriceRoubles = 65000,
                UseLiveFleaPriceAnchor = true,
                FleaPriceAnchorMultiplier = 0.6,
                HandbookPriceRoubles = 30000,
                CraftOutputCount = 3,
            };

            await registration.SaveToDiskAsync!(updated, CancellationToken.None);
            await registration.ApplyToRuntimeAsync!(updated, CancellationToken.None);

            Assert.Equal(updated, configState.Current);
            // SPT's ConfigEditorService.ApplyToRuntimeAsync serializes the ALREADY-CAPTURED
            // registration.RuntimeConfig back to the SIC UI after invoking ApplyToRuntimeAsync.
            Assert.Equal(updated, registration.RuntimeConfig);
            Assert.Same(registration.RuntimeConfig, Assert.Single(provider.GetConfigs()).RuntimeConfig);
            Assert.Equal(2, templateTable.Items[itemId].Properties!.MaxHpResource);
            Assert.Equal(30000, templateTable.Handbook.Items[0].Price);
            Assert.Equal(54000, templateTable.Prices[itemId]);
            Assert.Equal(4, therapist.Assort.LoyalLevelItems[new MongoId(VitalStimConstants.TherapistAssortItemId)]);
            Assert.NotNull(hideoutTable.Production.Recipes);
            Assert.Single(hideoutTable.Production.Recipes);
            Assert.Empty(logger.Warnings);
            Assert.Contains(logger.Infos, msg => msg.Contains("Saved config.json", StringComparison.Ordinal) && msg.Contains("@ 65000 RUB", StringComparison.Ordinal));
            Assert.Contains(logger.Infos, msg => msg.Contains("SIC config applied live", StringComparison.Ordinal) && msg.Contains("maxHp=2", StringComparison.Ordinal) && msg.Contains("LL4 @ 65000 RUB", StringComparison.Ordinal));

            // Out-of-range edit sanitizes, logs once, and updates pre-captured RuntimeConfig in place.
            await registration.ApplyToRuntimeAsync!(updated with { TherapistLoyaltyLevel = 9 }, CancellationToken.None);
            Assert.Equal(4, configState.Current.TherapistLoyaltyLevel);
            Assert.Equal(4, ((VitalStimConfig)registration.RuntimeConfig).TherapistLoyaltyLevel);
            Assert.Single(logger.Warnings, w => w.Contains("therapistLoyaltyLevel", StringComparison.Ordinal));

            // Toggling SafeUninstallMode live removes Therapist offer and Medstation craft while keeping item template.
            VitalStimConfig uninstallConfig = updated with { SafeUninstallMode = true };
            await registration.ApplyToRuntimeAsync!(uninstallConfig, CancellationToken.None);

            Assert.Equal(uninstallConfig, configState.Current);
            Assert.Equal(uninstallConfig, registration.RuntimeConfig);
            Assert.Empty(therapist.Assort.Items);
            Assert.Empty(hideoutTable.Production.Recipes);
            Assert.True(templateTable.Items.ContainsKey(itemId));
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }

    [Fact]
    public void ConfigState_UpdateMutatesRuntimeConfigInPlaceForEveryPropertyAndIsolatesCurrentSnapshot()
    {
        VitalStimConfig defaults = new();
        VitalStimConfig nonDefaults = new()
        {
            Enabled = false,
            MaxHpResource = 5,
            UseTimeSeconds = 4.5,
            HealthPenaltyMin = 20.0,
            HealthPenaltyMax = 45.0,
            BackgroundColor = "green",
            UpfrontEnergyCost = -20.0,
            UpfrontHydrationCost = -40.0,
            EnableStimulatorBuffs = false,
            RegenHealthRatePerSecond = 2.5,
            RegenDurationSeconds = 18.0,
            DebuffDelaySeconds = 22.0,
            StaminaCapPenalty = -30.0,
            StaminaRatePenalty = -2.0,
            StaminaCrashDurationSeconds = 50.0,
            TremorDurationSeconds = 55.0,
            EnergyDrainPerSecond = -1.2,
            HydrationDrainPerSecond = -0.9,
            DrainDurationSeconds = 30.0,
            HandbookPriceRoubles = 31000.0,
            FleaPriceRoubles = 72000.0,
            UseLiveFleaPriceAnchor = true,
            FleaPriceAnchorMultiplier = 0.85,
            AddTherapistOffer = false,
            TherapistPriceRoubles = 55000.0,
            TherapistLoyaltyLevel = 4,
            TherapistBuyLimit = 4,
            EnableMedstationCraft = false,
            MedstationLevel = 3,
            CraftTimeSeconds = 5400.0,
            CraftOutputCount = 3,
            EnableLootSpawns = false,
            LootSpawnWeightMultiplier = 0.75,
            SafeUninstallMode = true,
            SafeUninstallRefundRoubles = false,
        };

        // Guard against adding a new VitalStimConfig property without wiring CopyFrom().
        foreach (System.Reflection.PropertyInfo property in typeof(VitalStimConfig).GetProperties(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance))
        {
            Assert.NotEqual(property.GetValue(defaults), property.GetValue(nonDefaults));
        }

        VitalStimConfigState state = new();
        VitalStimConfig preCapturedRuntime = state.RuntimeConfig;
        VitalStimConfig initialSnapshot = state.Current;

        state.Update(nonDefaults);

        Assert.Same(preCapturedRuntime, state.RuntimeConfig);
        Assert.Equal(nonDefaults, preCapturedRuntime);
        Assert.Equal(nonDefaults, state.Current);
        Assert.Equal(defaults, initialSnapshot);
        Assert.NotSame(state.Current, state.RuntimeConfig);
    }

    private static SpawnpointTemplate CreateSpawnpointTemplate(string id, List<SptLootItem> items)
    {
        SpawnpointTemplate template = (SpawnpointTemplate)RuntimeHelpers.GetUninitializedObject(typeof(SpawnpointTemplate));
        SetInitProperty(template, nameof(SpawnpointTemplate.Id), id);
        SetInitProperty(template, nameof(SpawnpointTemplate.Items), items);
        return template;
    }

    private static TemplateTable CreateTemplateTable(
        Dictionary<MongoId, TemplateItem>? items = null,
        HandbookBase? handbook = null,
        Dictionary<MongoId, double>? prices = null)
    {
        TemplateTable table = (TemplateTable)RuntimeHelpers.GetUninitializedObject(typeof(TemplateTable));
        SetInitProperty(table, nameof(TemplateTable.Items), items ?? []);
        SetInitProperty(table, nameof(TemplateTable.Handbook), handbook ?? new HandbookBase { Categories = [], Items = [] });
        SetInitProperty(table, nameof(TemplateTable.Prices), prices ?? []);
        return table;
    }

    private static HideoutTable CreateHideoutTable()
    {
        HideoutProductionData production = (HideoutProductionData)RuntimeHelpers.GetUninitializedObject(typeof(HideoutProductionData));
        production.Recipes = [];
        production.ScavRecipes = [];
        production.CultistRecipes = [];

        HideoutTable table = (HideoutTable)RuntimeHelpers.GetUninitializedObject(typeof(HideoutTable));
        SetInitProperty(table, nameof(HideoutTable.Production), production);
        return table;
    }

    private static GlobalTable CreateGlobalTable()
    {
        GlobalTable table = (GlobalTable)RuntimeHelpers.GetUninitializedObject(typeof(GlobalTable));
        object config = RuntimeHelpers.GetUninitializedObject(typeof(GlobalTable).GetProperty(nameof(GlobalTable.Configuration))!.PropertyType);
        object health = RuntimeHelpers.GetUninitializedObject(config.GetType().GetProperty("Health")!.PropertyType);
        object effects = RuntimeHelpers.GetUninitializedObject(health.GetType().GetProperty("Effects")!.PropertyType);
        object stimulator = RuntimeHelpers.GetUninitializedObject(effects.GetType().GetProperty("Stimulator")!.PropertyType);

        object buffsDict = Activator.CreateInstance(stimulator.GetType().GetProperty("Buffs")!.PropertyType)!;
        SetInitProperty(stimulator, "Buffs", buffsDict);
        SetInitProperty(effects, "Stimulator", stimulator);
        SetInitProperty(health, "Effects", effects);
        SetInitProperty(config, "Health", health);
        SetInitProperty(table, nameof(GlobalTable.Configuration), config);
        return table;
    }

    private static void SetInitProperty(object target, string propertyName, object? value)
    {
        target.GetType().GetProperty(propertyName)!.SetValue(target, value);
    }

    private sealed class RecordingLogger<T> : ISptLogger<T>
    {
        public List<string> Warnings { get; } = [];
        public List<string> Infos { get; } = [];

        public bool IsLogEnabled(LogLevel logLevel) => false;
        public void Log(LogLevel logLevel, string data, Spectre.Console.Color? textColor = null, Spectre.Console.Color? backgroundColor = null, Exception? ex = null) { }
        public void LogWithColor(string data, Spectre.Console.Color? textColor = null, Spectre.Console.Color? backgroundColor = null, Exception? ex = null) { }
        public void Error(string data, Exception? ex = null) { }
        public void Warning(string data, Exception? ex = null) => Warnings.Add(data);
        public void Success(string data, Exception? ex = null) { }
        public void Info(string data, Exception? ex = null) => Infos.Add(data);
        public void Debug(string data, Exception? ex = null) { }
        public void Critical(string data, Exception? ex = null) { }
    }
}
