using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Eft.Hideout;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Models.Enums.Hideout;
using SPTarkov.Server.Core.Models.Spt.Mod;
using SPTarkov.Server.Core.Models.Spt.Tables;
#if SPT41
using StimulatorBuffModel = SPTarkov.Server.Core.Models.Spt.Tables.Buff;
#else
using StimulatorBuffModel = SPTarkov.Server.Core.Models.Spt.Tables.Globals.StimulatorBuff;
#endif

namespace VitalStim.Server;

public sealed record VitalStimApplySummary(
    int BuffCount,
    double ResolvedFleaPrice,
    bool TherapistOfferActive,
    bool MedstationCraftActive);

public static class VitalStimRegistrar
{
    public const double MedicalContainerRelativeFactor = 0.20;

    /// <summary>
    /// Matches vanilla CMS/Surv12 non-vital surgical priority (Stomach -> legs -> arms, zero Head/Chest).
    /// </summary>
    public static readonly IReadOnlyList<string> DefaultBodyPartPriority =
    [
        "Stomach",
        "RightLeg",
        "LeftLeg",
        "RightArm",
        "LeftArm",
    ];

    public static NewItemFromCloneDetails BuildCloneDetails(
        VitalStimConfig config,
        double? resolvedFleaPrice = null)
    {
        ArgumentNullException.ThrowIfNull(config);

        double fleaPrice = resolvedFleaPrice ?? Math.Max(config.FleaPriceRoubles, config.HandbookPriceRoubles);
        TemplateItemProperties overrideProperties = new();
        ApplyItemProperties(overrideProperties, config);

        return new NewItemFromCloneDetails
        {
            ItemTplToClone = new MongoId(VitalStimConstants.DonorStimTemplateId),
            NewId = new MongoId(VitalStimConstants.VitalStimTemplateId),
            ParentId = new MongoId(VitalStimConstants.StimulatorParentId),
            NewItemName = VitalStimConstants.InternalItemName,
            AddToHandbook = true,
            HandbookParentId = VitalStimConstants.HandbookInjectorsParentId,
            HandbookPriceRoubles = config.HandbookPriceRoubles,
            AddToFleaPriceDb = true,
            FleaPriceRoubles = fleaPrice,
            AddToWeaponShelf = false,
            Locales = new Dictionary<string, LocaleDetails>
            {
                ["en"] = new LocaleDetails
                {
                    Name = "Vital Stim surgical injector",
                    ShortName = "SURG",
                    Description =
                        "An experimental emergency surgical stimulant for rapid trauma stabilization under fire. "
                        + "Fast-acting tissue-bonding compounds restore a destroyed limb at the cost of heavy "
                        + "scarring, stamina collapse, dehydration, and tremor.",
                },
            },
            OverrideProperties = overrideProperties,
        };
    }

    private static void ApplyItemProperties(TemplateItemProperties target, VitalStimConfig config)
    {
        target.MaxHpResource = config.MaxHpResource;
        target.MedUseTime = config.UseTimeSeconds;
        target.HpResourceRate = 0;
        target.BodyPartPriority = [.. DefaultBodyPartPriority];
        target.BackgroundColor = config.BackgroundColor;
        target.StimulatorBuffs = config.EnableStimulatorBuffs ? VitalStimConstants.BuffKey : string.Empty;
        target.EffectsHealth = BuildHealthEffects(config);
        target.EffectsDamage = BuildDestroyedPartEffects(config);
    }

    public static Dictionary<HealthFactor, EffectsHealthProperties> BuildHealthEffects(VitalStimConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);

        Dictionary<HealthFactor, EffectsHealthProperties> effects = [];

        if (config.UpfrontEnergyCost != 0)
        {
            effects[HealthFactor.Energy] = new EffectsHealthProperties
            {
                Value = config.UpfrontEnergyCost,
            };
        }

        if (config.UpfrontHydrationCost != 0)
        {
            effects[HealthFactor.Hydration] = new EffectsHealthProperties
            {
                Value = config.UpfrontHydrationCost,
            };
        }

        return effects;
    }

    public static Dictionary<DamageEffectType, EffectsDamageProperties> BuildDestroyedPartEffects(VitalStimConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);

        return new Dictionary<DamageEffectType, EffectsDamageProperties>
        {
            [DamageEffectType.DestroyedPart] = new EffectsDamageProperties
            {
                Delay = 0,
                Duration = 0,
                FadeOut = 0,
                HealthPenaltyMin = config.HealthPenaltyMin,
                HealthPenaltyMax = config.HealthPenaltyMax,
            },
        };
    }

    public static double ResolveFleaPrice(TemplateTable templateTable, VitalStimConfig config)
    {
        ArgumentNullException.ThrowIfNull(templateTable);
        ArgumentNullException.ThrowIfNull(config);

        double floorPrice = Math.Max(1.0, config.HandbookPriceRoubles);
        double fallbackPrice = Math.Max(floorPrice, config.FleaPriceRoubles);

        if (!config.UseLiveFleaPriceAnchor || templateTable.Prices is null)
        {
            return fallbackPrice;
        }

        MongoId propitalId = new(VitalStimConstants.PropitalTemplateId);
        MongoId cmsId = new(VitalStimConstants.CmsTemplateId);

        if (templateTable.Prices.TryGetValue(propitalId, out double propitalPrice)
            && templateTable.Prices.TryGetValue(cmsId, out double cmsPrice)
            && propitalPrice > 0
            && cmsPrice > 0)
        {
            double anchored = Math.Round((propitalPrice + cmsPrice) * config.FleaPriceAnchorMultiplier);
            if (double.IsFinite(anchored) && anchored > 0)
            {
                return Math.Max(floorPrice, anchored);
            }
        }

        return fallbackPrice;
    }

    public static List<StimulatorBuffModel> BuildStimulatorBuffs(VitalStimConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);

        if (!config.EnableStimulatorBuffs)
        {
            return [];
        }

        List<StimulatorBuffModel> buffs = [];

        if (config.RegenHealthRatePerSecond > 0 && config.RegenDurationSeconds > 0)
        {
            buffs.Add(new StimulatorBuffModel
            {
                BuffType = "HealthRate",
                Chance = 1,
                Delay = 1,
                Duration = config.RegenDurationSeconds,
                Value = config.RegenHealthRatePerSecond,
                AbsoluteValue = true,
                SkillName = string.Empty,
            });
        }

        if (config.StaminaCapPenalty != 0 && config.StaminaCrashDurationSeconds > 0)
        {
            buffs.Add(new StimulatorBuffModel
            {
                BuffType = "MaxStamina",
                Chance = 1,
                Delay = config.DebuffDelaySeconds,
                Duration = config.StaminaCrashDurationSeconds,
                Value = config.StaminaCapPenalty,
                AbsoluteValue = true,
                SkillName = string.Empty,
            });
        }

        if (config.StaminaRatePenalty != 0 && config.StaminaCrashDurationSeconds > 0)
        {
            buffs.Add(new StimulatorBuffModel
            {
                BuffType = "StaminaRate",
                Chance = 1,
                Delay = config.DebuffDelaySeconds,
                Duration = config.StaminaCrashDurationSeconds,
                Value = config.StaminaRatePenalty,
                AbsoluteValue = true,
                SkillName = string.Empty,
            });
        }

        if (config.TremorDurationSeconds > 0)
        {
            buffs.Add(new StimulatorBuffModel
            {
                BuffType = "HandsTremor",
                Chance = 1,
                Delay = config.DebuffDelaySeconds,
                Duration = config.TremorDurationSeconds,
                Value = 0,
                AbsoluteValue = true,
                SkillName = string.Empty,
            });
        }

        if (config.EnergyDrainPerSecond != 0 && config.DrainDurationSeconds > 0)
        {
            buffs.Add(new StimulatorBuffModel
            {
                BuffType = "EnergyRate",
                Chance = 1,
                Delay = config.DebuffDelaySeconds,
                Duration = config.DrainDurationSeconds,
                Value = config.EnergyDrainPerSecond,
                AbsoluteValue = true,
                SkillName = string.Empty,
            });
        }

        if (config.HydrationDrainPerSecond != 0 && config.DrainDurationSeconds > 0)
        {
            buffs.Add(new StimulatorBuffModel
            {
                BuffType = "HydrationRate",
                Chance = 1,
                Delay = config.DebuffDelaySeconds,
                Duration = config.DrainDurationSeconds,
                Value = config.HydrationDrainPerSecond,
                AbsoluteValue = true,
                SkillName = string.Empty,
            });
        }

        return buffs;
    }

    public static int RegisterStimulatorBuffs(GlobalTable globalTable, VitalStimConfig config)
    {
        ArgumentNullException.ThrowIfNull(globalTable);
        ArgumentNullException.ThrowIfNull(config);

        List<StimulatorBuffModel> buffs = BuildStimulatorBuffs(config);
        globalTable.Configuration.Health.Effects.Stimulator.Buffs[VitalStimConstants.BuffKey] = buffs;
        return buffs.Count;
    }

    public static VitalStimApplySummary ApplyRuntimeConfig(
        GlobalTable globalTable,
        TemplateTable templateTable,
        TradersTable tradersTable,
        HideoutTable hideoutTable,
        VitalStimConfig config)
    {
        ArgumentNullException.ThrowIfNull(globalTable);
        ArgumentNullException.ThrowIfNull(templateTable);
        ArgumentNullException.ThrowIfNull(tradersTable);
        ArgumentNullException.ThrowIfNull(hideoutTable);
        ArgumentNullException.ThrowIfNull(config);

        int buffCount = RegisterStimulatorBuffs(globalTable, config);
        double resolvedFleaPrice = ResolveFleaPrice(templateTable, config);

        MongoId itemId = new(VitalStimConstants.VitalStimTemplateId);
        if (templateTable.Items is not null
            && templateTable.Items.TryGetValue(itemId, out TemplateItem? item)
            && item.Properties is not null)
        {
            ApplyItemProperties(item.Properties, config);
        }

        if (templateTable.Handbook?.Items is not null)
        {
            HandbookItem? handbookEntry = templateTable.Handbook.Items.FirstOrDefault(entry => entry.Id == itemId);
            if (handbookEntry is not null)
            {
                handbookEntry.Price = config.HandbookPriceRoubles;
            }
        }

        if (templateTable.Prices is not null)
        {
            templateTable.Prices[itemId] = resolvedFleaPrice;
        }

        bool gameplayActive = config.Enabled && !config.SafeUninstallMode;

        bool therapistActive;
        if (gameplayActive && config.AddTherapistOffer)
        {
            therapistActive = AddTherapistOffer(tradersTable, config);
        }
        else
        {
            RemoveTherapistOffer(tradersTable);
            therapistActive = false;
        }

        bool craftActive;
        if (gameplayActive && config.EnableMedstationCraft)
        {
            craftActive = ConfigureMedstationCraft(hideoutTable, config);
        }
        else
        {
            RemoveMedstationCraft(hideoutTable);
            craftActive = false;
        }

        return new VitalStimApplySummary(buffCount, resolvedFleaPrice, therapistActive, craftActive);
    }

    public static bool AddTherapistOffer(TradersTable tradersTable, VitalStimConfig config)
    {
        ArgumentNullException.ThrowIfNull(tradersTable);
        ArgumentNullException.ThrowIfNull(config);

        Trader? therapist = tradersTable.GetTrader(new MongoId(VitalStimConstants.TherapistTraderId));
        if (therapist?.Assort is null)
        {
            return false;
        }

        MongoId offerId = new(VitalStimConstants.TherapistAssortItemId);
        MongoId itemTpl = new(VitalStimConstants.VitalStimTemplateId);

        therapist.Assort.Items.RemoveAll(existing => existing.Id == offerId);

        Upd upd = new()
        {
            UnlimitedCount = true,
            StackObjectsCount = 999999,
            BuyRestrictionMax = config.TherapistBuyLimit > 0 ? config.TherapistBuyLimit : null,
            BuyRestrictionCurrent = config.TherapistBuyLimit > 0 ? 0 : null,
        };

        therapist.Assort.Items.Add(new Item
        {
            Id = offerId,
            Template = itemTpl,
            ParentId = "hideout",
            SlotId = "hideout",
            Upd = upd,
        });

        therapist.Assort.BarterScheme[offerId] =
        [
            [
                new BarterScheme
                {
#if !SPT41
                    Type = "ItemRequirement",
#endif
                    Count = config.TherapistPriceRoubles,
                    Template = new MongoId(VitalStimConstants.RoublesTemplateId),
                },
            ],
        ];

        therapist.Assort.LoyalLevelItems[offerId] = config.TherapistLoyaltyLevel;
        return true;
    }

    public static bool RemoveTherapistOffer(TradersTable tradersTable)
    {
        ArgumentNullException.ThrowIfNull(tradersTable);

        Trader? therapist = tradersTable.GetTrader(new MongoId(VitalStimConstants.TherapistTraderId));
        if (therapist?.Assort is null)
        {
            return false;
        }

        MongoId offerId = new(VitalStimConstants.TherapistAssortItemId);
        int removedItems = therapist.Assort.Items.RemoveAll(existing => existing.Id == offerId);
        bool removedBarter = therapist.Assort.BarterScheme.Remove(offerId);
        bool removedLoyalty = therapist.Assort.LoyalLevelItems.Remove(offerId);
        return removedItems > 0 || removedBarter || removedLoyalty;
    }

    /// <summary>
    /// Adds or updates the Medstation craft using non-durability-cheesable reagents
    /// (1x Propital + 2x Pile of Meds + 1x Disposable Syringe) so 1/3 CMS recycling is impossible.
    /// </summary>
    public static bool ConfigureMedstationCraft(HideoutTable hideoutTable, VitalStimConfig config)
    {
        ArgumentNullException.ThrowIfNull(hideoutTable);
        ArgumentNullException.ThrowIfNull(config);

        if (hideoutTable.Production?.Recipes is null)
        {
            return false;
        }

        MongoId recipeId = new(VitalStimConstants.MedstationRecipeId);
        hideoutTable.Production.Recipes.RemoveAll(existing => existing.Id == recipeId);

        HideoutProduction recipe = new()
        {
            Id = recipeId,
            AreaType = HideoutAreas.MedStation,
            ProductionTime = config.CraftTimeSeconds,
            NeedFuelForAllProductionTime = false,
            Locked = false,
            EndProduct = new MongoId(VitalStimConstants.VitalStimTemplateId),
            Continuous = false,
            Count = config.CraftOutputCount,
            ProductionLimitCount = 0,
            IsEncoded = false,
            IsCodeProduction = false,
            Requirements =
            [
                new Requirement
                {
                    Type = "Area",
                    AreaType = (int)HideoutAreas.MedStation,
                    RequiredLevel = config.MedstationLevel,
                },
                new Requirement
                {
                    Type = "Item",
                    TemplateId = new MongoId(VitalStimConstants.PropitalTemplateId),
                    Count = 1,
                    IsFunctional = false,
                    IsEncoded = false,
                    IsSpawnedInSession = false,
                },
                new Requirement
                {
                    Type = "Item",
                    TemplateId = new MongoId(VitalStimConstants.PileOfMedsTemplateId),
                    Count = 2,
                    IsFunctional = false,
                    IsEncoded = false,
                    IsSpawnedInSession = false,
                },
                new Requirement
                {
                    Type = "Item",
                    TemplateId = new MongoId(VitalStimConstants.DisposableSyringeTemplateId),
                    Count = 1,
                    IsFunctional = false,
                    IsEncoded = false,
                    IsSpawnedInSession = false,
                },
            ],
        };

        hideoutTable.Production.Recipes.Add(recipe);
        return true;
    }

    public static bool RemoveMedstationCraft(HideoutTable hideoutTable)
    {
        ArgumentNullException.ThrowIfNull(hideoutTable);

        if (hideoutTable.Production?.Recipes is null)
        {
            return false;
        }

        MongoId recipeId = new(VitalStimConstants.MedstationRecipeId);
        return hideoutTable.Production.Recipes.RemoveAll(existing => existing.Id == recipeId) > 0;
    }

    public static bool ShouldHookLocationLoot(string? locationKey) =>
        !string.IsNullOrWhiteSpace(locationKey)
        && !VitalStimConstants.ExcludedLootLocationKeys.Contains(locationKey.Trim());

    public static int RegisterLootSpawns(LocationTable locationTable, VitalStimConfigState configState)
    {
        ArgumentNullException.ThrowIfNull(locationTable);
        ArgumentNullException.ThrowIfNull(configState);

        Dictionary<string, Location> locations = locationTable.GetDictionary();
        int hookedLocations = 0;

        foreach ((string locationKey, Location location) in locations)
        {
            if (location is null || !ShouldHookLocationLoot(locationKey))
            {
                continue;
            }

            bool hooked = false;
            if (location.StaticLoot is not null)
            {
                location.StaticLoot.AddTransformer(staticLoot =>
                {
                    if (staticLoot is not null)
                    {
                        ApplyStaticLootSpawns(staticLoot, configState.Current);
                    }

                    return staticLoot;
                });
                hooked = true;
            }

            if (location.LooseLoot is not null)
            {
                location.LooseLoot.AddTransformer(looseLoot =>
                {
                    if (looseLoot is not null)
                    {
                        ApplyLooseLootSpawns(looseLoot, configState.Current);
                    }

                    return looseLoot;
                });
                hooked = true;
            }

            if (hooked)
            {
                hookedLocations++;
            }
        }

        return hookedLocations;
    }

    public static int ApplyStaticLootSpawns(
        Dictionary<MongoId, StaticLootDetails> staticLoot,
        VitalStimConfig config)
    {
        ArgumentNullException.ThrowIfNull(staticLoot);
        ArgumentNullException.ThrowIfNull(config);

        MongoId vitalStimId = new(VitalStimConstants.VitalStimTemplateId);
        MongoId donorId = new(VitalStimConstants.DonorStimTemplateId);
        MongoId[] medicalAnchorIds = VitalStimConstants.MedicalContainerAnchorTemplateIds
            .Select(id => new MongoId(id))
            .ToArray();

        bool shouldSpawn = ShouldSpawnLoot(config);

        int addedCount = 0;

        foreach ((MongoId containerId, StaticLootDetails details) in staticLoot)
        {
            if (details?.ItemDistribution is null)
            {
                continue;
            }

            List<ItemDistribution> distribution = details.ItemDistribution as List<ItemDistribution>
                ?? [.. details.ItemDistribution];

            // Strip any prior Vital Stim entry so live re-weighting or disabling stays idempotent.
            if (distribution.RemoveAll(entry => entry.Tpl == vitalStimId) > 0)
            {
                details.ItemDistribution = distribution;
            }

            if (!shouldSpawn)
            {
                continue;
            }

            ItemDistribution? donorEntry = distribution.FirstOrDefault(entry => entry.Tpl == donorId);
            if (donorEntry is not null && (donorEntry.RelativeProbability ?? 0) > 0)
            {
                float weight = (float)Math.Max(1.0, Math.Round(donorEntry.RelativeProbability!.Value * config.LootSpawnWeightMultiplier));
                distribution.Add(new ItemDistribution
                {
                    Tpl = vitalStimId,
                    RelativeProbability = weight,
                });
                details.ItemDistribution = distribution;
                addedCount++;
                continue;
            }

            if (VitalStimConstants.MedicalContainerIds.Contains(containerId.ToString()))
            {
                ItemDistribution? anchorEntry = FindFirstPositiveAnchor(distribution, medicalAnchorIds);
                if (anchorEntry is not null)
                {
                    float weight = (float)Math.Max(
                        1.0,
                        Math.Round(anchorEntry.RelativeProbability!.Value * MedicalContainerRelativeFactor * config.LootSpawnWeightMultiplier));
                    distribution.Add(new ItemDistribution
                    {
                        Tpl = vitalStimId,
                        RelativeProbability = weight,
                    });
                    details.ItemDistribution = distribution;
                    addedCount++;
                }
            }
        }

        return addedCount;
    }

    private static ItemDistribution? FindFirstPositiveAnchor(
        List<ItemDistribution> distribution,
        MongoId[] anchorIds)
    {
        foreach (MongoId anchorId in anchorIds)
        {
            ItemDistribution? entry = distribution.FirstOrDefault(item =>
                item.Tpl == anchorId && (item.RelativeProbability ?? 0) > 0);
            if (entry is not null)
            {
                return entry;
            }
        }

        return null;
    }

    public static int ApplyLooseLootSpawns(LooseLoot looseLoot, VitalStimConfig config)
    {
        ArgumentNullException.ThrowIfNull(looseLoot);
        ArgumentNullException.ThrowIfNull(config);

        if (looseLoot.Spawnpoints is null)
        {
            return 0;
        }

        MongoId vitalStimId = new(VitalStimConstants.VitalStimTemplateId);
        MongoId donorId = new(VitalStimConstants.DonorStimTemplateId);

        bool shouldSpawn = ShouldSpawnLoot(config);

        int addedCount = 0;

        foreach (Spawnpoint spawnpoint in looseLoot.Spawnpoints)
        {
            if (spawnpoint?.Template?.Items is null || spawnpoint.ItemDistribution is null)
            {
                continue;
            }

            List<SptLootItem> items = spawnpoint.Template.Items as List<SptLootItem>
                ?? [.. spawnpoint.Template.Items];
            List<LooseLootItemDistribution> distribution = spawnpoint.ItemDistribution as List<LooseLootItemDistribution>
                ?? [.. spawnpoint.ItemDistribution];

            HashSet<string> removedKeys = items
                .Where(item => item.Template == vitalStimId && !string.IsNullOrWhiteSpace(item.ComposedKey))
                .Select(item => item.ComposedKey!)
                .ToHashSet(StringComparer.Ordinal);

            if (items.RemoveAll(item => item.Template == vitalStimId) > 0)
            {
                distribution.RemoveAll(dist =>
                    !string.IsNullOrWhiteSpace(dist.ComposedKey?.Key) && removedKeys.Contains(dist.ComposedKey.Key));
                spawnpoint.Template.Items = items;
                spawnpoint.ItemDistribution = distribution;
            }

            if (!shouldSpawn)
            {
                continue;
            }

            SptLootItem? donorItem = items.FirstOrDefault(item =>
                item.Template == donorId && !string.IsNullOrWhiteSpace(item.ComposedKey));
            if (donorItem is null)
            {
                continue;
            }

            LooseLootItemDistribution? donorDist = distribution.FirstOrDefault(dist =>
                string.Equals(dist.ComposedKey?.Key, donorItem.ComposedKey, StringComparison.Ordinal));
            if (donorDist is null || (donorDist.RelativeProbability ?? 0) <= 0)
            {
                continue;
            }

            string newComposedKey = $"{donorItem.ComposedKey}_vitalstim";
            double weight = Math.Max(1.0, Math.Round(donorDist.RelativeProbability!.Value * config.LootSpawnWeightMultiplier));

            items.Add(new SptLootItem
            {
                Id = new MongoId(),
                Template = vitalStimId,
                ComposedKey = newComposedKey,
                ParentId = donorItem.ParentId,
                SlotId = donorItem.SlotId,
            });

            distribution.Add(new LooseLootItemDistribution
            {
                ComposedKey = new ComposedKey { Key = newComposedKey },
                RelativeProbability = weight,
            });

            spawnpoint.Template.Items = items;
            spawnpoint.ItemDistribution = distribution;
            addedCount++;
        }

        return addedCount;
    }

    private static bool ShouldSpawnLoot(VitalStimConfig config) =>
        config.Enabled
        && !config.SafeUninstallMode
        && config.EnableLootSpawns
        && config.LootSpawnWeightMultiplier > 0;
}
