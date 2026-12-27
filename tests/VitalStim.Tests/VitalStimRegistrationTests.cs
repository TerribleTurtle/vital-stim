using System.Reflection;
using System.Text.Json;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Models.Spt.Mod;
using SPTarkov.Server.Core.Models.Spt.Tables;
using VitalStim.Server;
#if SPT41
using StimulatorBuffModel = SPTarkov.Server.Core.Models.Spt.Tables.Buff;
#else
using StimulatorBuffModel = SPTarkov.Server.Core.Models.Spt.Tables.Globals.StimulatorBuff;
#endif

namespace VitalStim.Tests;

public sealed class VitalStimRegistrationTests
{
    [Fact]
    public void ConfigDefaults_AreValidWithZeroWarnings()
    {
        (VitalStimConfig config, IReadOnlyList<string> warnings) = VitalStimConfigLoader.Sanitize(new VitalStimConfig());

        Assert.Empty(warnings);
        Assert.True(config.Enabled);
        Assert.Equal(1, config.MaxHpResource);
        Assert.Equal(2.0, config.UseTimeSeconds);
        Assert.Equal(15.0, config.HealthPenaltyMin);
        Assert.Equal(30.0, config.HealthPenaltyMax);
        Assert.Equal("violet", config.BackgroundColor);
        Assert.Equal(-15.0, config.UpfrontEnergyCost);
        Assert.Equal(-30.0, config.UpfrontHydrationCost);
        Assert.True(config.EnableStimulatorBuffs);
        Assert.Equal(0.0, config.RegenHealthRatePerSecond);
        Assert.Equal(0.0, config.RegenDurationSeconds);
        Assert.Equal(0.0, config.DebuffDelaySeconds);
        Assert.Equal(-25.0, config.StaminaCapPenalty);
        Assert.Equal(-1.5, config.StaminaRatePenalty);
        Assert.Equal(35.0, config.StaminaCrashDurationSeconds);
        Assert.Equal(45.0, config.TremorDurationSeconds);
        Assert.Equal(0.0, config.EnergyDrainPerSecond);
        Assert.Equal(0.0, config.HydrationDrainPerSecond);
        Assert.Equal(0.0, config.DrainDurationSeconds);
        Assert.Equal(48000.0, config.HandbookPriceRoubles);
        Assert.Equal(90000.0, config.FleaPriceRoubles);
        Assert.False(config.UseLiveFleaPriceAnchor);
        Assert.Equal(1.0, config.FleaPriceAnchorMultiplier);
        Assert.Equal(88000.0, config.TherapistPriceRoubles);
        Assert.Equal(3, config.TherapistLoyaltyLevel);
        Assert.Equal(2, config.TherapistBuyLimit);
        Assert.True(config.EnableMedstationCraft);
        Assert.Equal(2, config.MedstationLevel);
        Assert.Equal(4200.0, config.CraftTimeSeconds);
        Assert.Equal(2, config.CraftOutputCount);
        Assert.True(config.EnableLootSpawns);
        Assert.False(config.SafeUninstallMode);
    }

    [Fact]
    public void ConfigParser_InvalidJson_FallsBackToDefaultsWithWarning()
    {
        (VitalStimConfig config, IReadOnlyList<string> warnings) = VitalStimConfigLoader.ParseAndValidate("{ invalid json");

        Assert.Single(warnings);
        Assert.Contains("Failed to parse", warnings[0], StringComparison.Ordinal);
        Assert.Equal(1, config.MaxHpResource);
        Assert.Equal("violet", config.BackgroundColor);
    }

    [Fact]
    public void ConfigSanitizer_ClampsOutOfRangeValuesAndSwapsInvertedRetention()
    {
        VitalStimConfig raw = new()
        {
            MaxHpResource = -5,
            UseTimeSeconds = 0.1,
            HealthPenaltyMin = 40,
            HealthPenaltyMax = 10,
            BackgroundColor = "magenta",
            TherapistLoyaltyLevel = 9,
            TherapistBuyLimit = -2,
        };

        (VitalStimConfig sanitized, IReadOnlyList<string> warnings) = VitalStimConfigLoader.Sanitize(raw);

        Assert.Equal(0, sanitized.MaxHpResource);
        Assert.Equal(2.0, sanitized.UseTimeSeconds);
        Assert.Equal(10.0, sanitized.HealthPenaltyMin);
        Assert.Equal(40.0, sanitized.HealthPenaltyMax);
        Assert.Equal("violet", sanitized.BackgroundColor);
        Assert.Equal(4, sanitized.TherapistLoyaltyLevel);
        Assert.Equal(0, sanitized.TherapistBuyLimit);
        Assert.Equal(6, warnings.Count);
    }

    [Fact]
    public void ConfigSanitizer_NonFiniteValues_FallBackToExactConfigDefaults()
    {
        VitalStimConfig nonFinite = new()
        {
            UseTimeSeconds = double.NaN,
            HealthPenaltyMin = double.NaN,
            HealthPenaltyMax = double.PositiveInfinity,
            UpfrontEnergyCost = double.NaN,
            UpfrontHydrationCost = double.NegativeInfinity,
            RegenHealthRatePerSecond = double.NaN,
            RegenDurationSeconds = double.NegativeInfinity,
            DebuffDelaySeconds = double.NaN,
            StaminaCapPenalty = double.NaN,
            StaminaRatePenalty = double.PositiveInfinity,
            StaminaCrashDurationSeconds = double.NaN,
            TremorDurationSeconds = double.NaN,
            EnergyDrainPerSecond = double.NaN,
            HydrationDrainPerSecond = double.NaN,
            DrainDurationSeconds = double.NaN,
            HandbookPriceRoubles = double.NaN,
            FleaPriceRoubles = double.NaN,
            FleaPriceAnchorMultiplier = double.NaN,
            TherapistPriceRoubles = double.NaN,
            CraftTimeSeconds = double.NaN,
            LootSpawnWeightMultiplier = double.NaN,
        };

        (VitalStimConfig sanitized, IReadOnlyList<string> warnings) = VitalStimConfigLoader.Sanitize(nonFinite);

        Assert.Equal(new VitalStimConfig(), sanitized);
        Assert.Equal(21, warnings.Count);
    }

    [Fact]
    public void RepoConfigJson_LoadsCleanlyWithZeroWarningsAndMatchesCSharpDefaults()
    {
        string repoRoot = VitalStimTestHelpers.FindRepoRoot();
        string configPath = System.IO.Path.Combine(repoRoot, VitalStimConstants.ConfigFileName);
        (VitalStimConfig config, IReadOnlyList<string> warnings) = VitalStimConfigLoader.LoadFromFile(configPath);

        Assert.Empty(warnings);
        Assert.Equal(new VitalStimConfig(), config);

        using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(configPath));
        HashSet<string> jsonKeys = doc.RootElement
            .EnumerateObject()
            .Select(p => p.Name)
            .ToHashSet(StringComparer.Ordinal);
        HashSet<string> expectedKeys = typeof(VitalStimConfig)
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Select(p => JsonNamingPolicy.CamelCase.ConvertName(p.Name))
            .ToHashSet(StringComparer.Ordinal);

        Assert.True(expectedKeys.SetEquals(jsonKeys),
            $"config.json keys diverged from VitalStimConfig properties. Missing: [{string.Join(", ", expectedKeys.Except(jsonKeys))}]; Extra: [{string.Join(", ", jsonKeys.Except(expectedKeys))}].");
    }

    [Theory]
    [InlineData(1, true, VitalStimConstants.BuffKey)]
    [InlineData(0, true, VitalStimConstants.BuffKey)]
    [InlineData(1, false, "")]
    public void BuildCloneDetails_AppliesSurgeryPropertiesAndConfigKnobs(
        int maxHpResource,
        bool enableBuffs,
        string expectedBuffKey)
    {
        VitalStimConfig config = new()
        {
            MaxHpResource = maxHpResource,
            EnableStimulatorBuffs = enableBuffs,
            HealthPenaltyMin = 15,
            HealthPenaltyMax = 30,
            UseTimeSeconds = 2.0,
            BackgroundColor = "violet",
        };

        NewItemFromCloneDetails details = VitalStimRegistrar.BuildCloneDetails(config);

        Assert.Equal(new MongoId(VitalStimConstants.DonorStimTemplateId), details.ItemTplToClone);
        Assert.Equal(new MongoId(VitalStimConstants.VitalStimTemplateId), details.NewId);
        Assert.Equal(new MongoId(VitalStimConstants.StimulatorParentId), details.ParentId);
        Assert.Equal(VitalStimConstants.HandbookInjectorsParentId, details.HandbookParentId);
        Assert.True(details.AddToHandbook);
        Assert.True(details.AddToFleaPriceDb);
        Assert.False(details.AddToWeaponShelf);
        Assert.Equal("SURG", details.Locales["en"].ShortName);
        Assert.False(string.IsNullOrWhiteSpace(details.Locales["en"].Description));
        Assert.Contains("surgical stimulant", details.Locales["en"].Description, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("tremor", details.Locales["en"].Description, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("client plugin", details.Locales["en"].Description, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("server-only", details.Locales["en"].Description, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("SPT ", details.Locales["en"].Description, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("hotbar", details.Locales["en"].Description, StringComparison.OrdinalIgnoreCase);

        Assert.NotNull(details.OverrideProperties);
        Assert.Equal(maxHpResource, details.OverrideProperties.MaxHpResource);
        Assert.Equal(2.0, details.OverrideProperties.MedUseTime);
        Assert.Equal(0, details.OverrideProperties.HpResourceRate);
        Assert.Equal(
            ["Stomach", "RightLeg", "LeftLeg", "RightArm", "LeftArm"],
            details.OverrideProperties.BodyPartPriority);
        Assert.Equal("violet", details.OverrideProperties.BackgroundColor);
        Assert.Equal(expectedBuffKey, details.OverrideProperties.StimulatorBuffs);

        Assert.NotNull(details.OverrideProperties.EffectsHealth);
        Assert.True(details.OverrideProperties.EffectsHealth.TryGetValue(HealthFactor.Energy, out EffectsHealthProperties? energyEffect));
        Assert.NotNull(energyEffect);
        Assert.Equal(-15.0, energyEffect.Value);
        Assert.True(details.OverrideProperties.EffectsHealth.TryGetValue(HealthFactor.Hydration, out EffectsHealthProperties? hydrationEffect));
        Assert.NotNull(hydrationEffect);
        Assert.Equal(-30.0, hydrationEffect.Value);

        Assert.NotNull(details.OverrideProperties.EffectsDamage);
        Assert.True(details.OverrideProperties.EffectsDamage.TryGetValue(DamageEffectType.DestroyedPart, out EffectsDamageProperties? destroyedPart));
        Assert.NotNull(destroyedPart);
        Assert.Equal(15.0, destroyedPart.HealthPenaltyMin);
        Assert.Equal(30.0, destroyedPart.HealthPenaltyMax);
        Assert.Equal(0.0, destroyedPart.Delay);
        Assert.Equal(0.0, destroyedPart.Duration);
        Assert.Equal(0.0, destroyedPart.FadeOut);
    }

    [Fact]
    public void BuildHealthEffects_OmitsZeroEntriesForCleanTooltip()
    {
        Dictionary<HealthFactor, EffectsHealthProperties> empty = VitalStimRegistrar.BuildHealthEffects(new VitalStimConfig
        {
            UpfrontEnergyCost = 0,
            UpfrontHydrationCost = 0,
        });
        Assert.Empty(empty);

        Dictionary<HealthFactor, EffectsHealthProperties> hydOnly = VitalStimRegistrar.BuildHealthEffects(new VitalStimConfig
        {
            UpfrontEnergyCost = 0,
            UpfrontHydrationCost = -20,
        });
        KeyValuePair<HealthFactor, EffectsHealthProperties> entry = Assert.Single(hydOnly);
        Assert.Equal(HealthFactor.Hydration, entry.Key);
        Assert.Equal(-20.0, entry.Value.Value);
    }

    [Fact]
    public void BuildStimulatorBuffs_ProducesPainkillerProofStaminaCrashAndZeroDelayTremor()
    {
        List<StimulatorBuffModel> buffs = VitalStimRegistrar.BuildStimulatorBuffs(new VitalStimConfig());

        Assert.Equal(3, buffs.Count);

        StimulatorBuffModel maxStamina = Assert.Single(buffs, b => b.BuffType == "MaxStamina");
        Assert.Equal(-25.0, maxStamina.Value);
        Assert.Equal(0.0, maxStamina.Delay);
        Assert.Equal(35.0, maxStamina.Duration);
        Assert.True(maxStamina.AbsoluteValue);

        StimulatorBuffModel staminaRate = Assert.Single(buffs, b => b.BuffType == "StaminaRate");
        Assert.Equal(-1.5, staminaRate.Value);
        Assert.Equal(0.0, staminaRate.Delay);
        Assert.Equal(35.0, staminaRate.Duration);
        Assert.True(staminaRate.AbsoluteValue);

        StimulatorBuffModel tremor = Assert.Single(buffs, b => b.BuffType == "HandsTremor");
        Assert.Equal(0.0, tremor.Delay);
        Assert.Equal(45.0, tremor.Duration);

        // Optional regen and over-time drain still emit cleanly when user enables them.
        List<StimulatorBuffModel> customized = VitalStimRegistrar.BuildStimulatorBuffs(new VitalStimConfig
        {
            RegenHealthRatePerSecond = 1.5,
            RegenDurationSeconds = 10.0,
            DebuffDelaySeconds = 5.0,
            EnergyDrainPerSecond = -0.6,
            HydrationDrainPerSecond = -1.0,
            DrainDurationSeconds = 20.0,
        });
        Assert.Equal(6, customized.Count);
        StimulatorBuffModel regen = Assert.Single(customized, b => b.BuffType == "HealthRate");
        Assert.Equal(1.5, regen.Value);
        Assert.Equal(10.0, regen.Duration);
        Assert.Equal(1.0, regen.Delay);
        StimulatorBuffModel energy = Assert.Single(customized, b => b.BuffType == "EnergyRate");
        Assert.Equal(-0.6, energy.Value);
        Assert.Equal(5.0, energy.Delay);
        Assert.Equal(20.0, energy.Duration);
        StimulatorBuffModel hydration = Assert.Single(customized, b => b.BuffType == "HydrationRate");
        Assert.Equal(-1.0, hydration.Value);
        Assert.Equal(5.0, hydration.Delay);
        Assert.Equal(20.0, hydration.Duration);
    }

    [Fact]
    public void BuildStimulatorBuffs_WhenDisabled_ReturnsEmptyList()
    {
        List<StimulatorBuffModel> buffs = VitalStimRegistrar.BuildStimulatorBuffs(new VitalStimConfig { EnableStimulatorBuffs = false });

        Assert.Empty(buffs);
    }

    [Fact]
    public void AddTherapistOffer_IsIdempotentAndWritesExpectedAssortEntry()
    {
        (TradersTable table, Trader therapist) = VitalStimTestHelpers.CreateTherapistTable();

        VitalStimConfig config = new()
        {
            TherapistPriceRoubles = 50000,
            TherapistLoyaltyLevel = 1,
            TherapistBuyLimit = 3,
        };

        Assert.True(VitalStimRegistrar.AddTherapistOffer(table, config));
        Assert.True(VitalStimRegistrar.AddTherapistOffer(table, config));

        MongoId offerId = new(VitalStimConstants.TherapistAssortItemId);
        Item offerItem = Assert.Single(therapist.Assort.Items, i => i.Id == offerId);
        Assert.Equal(new MongoId(VitalStimConstants.VitalStimTemplateId), offerItem.Template);
        Assert.Equal("hideout", offerItem.ParentId);
        Assert.Equal("hideout", offerItem.SlotId);
        Assert.Equal(3, offerItem.Upd?.BuyRestrictionMax);
        Assert.Equal(0, offerItem.Upd?.BuyRestrictionCurrent);

        Assert.Equal(1, therapist.Assort.LoyalLevelItems[offerId]);
        BarterScheme scheme = Assert.Single(Assert.Single(therapist.Assort.BarterScheme[offerId]));
        Assert.Equal(50000, scheme.Count);
        Assert.Equal(new MongoId(VitalStimConstants.RoublesTemplateId), scheme.Template);
    }

    [Fact]
    public void ModMetadata_ExposesTrackSpecificVersionSptRangeGuidUrlAndStaticCtorIl()
    {
        ModMetadata metadata = new();

        Assert.Equal("com.terribleturtle.vitalstim", metadata.ModGuid);
        Assert.Equal("VitalStim", metadata.Name);
        Assert.Equal("TerribleTurtle", metadata.Author);
        Assert.Equal("MIT", metadata.License);
        Assert.Equal(VitalStimConstants.ModUrl, metadata.Url);
        Assert.False(metadata.HasPrepatcher);
        Assert.Null(metadata.ModDependencies);

#if SPT41
        const string expectedVersion = "1.0.0";
        const string expectedRange = "~4.1.0";
        const int expectedSptCoreMajor = 4;
#else
        const string expectedVersion = "2.0.0";
        const string expectedRange = "~5.0.0";
        const int expectedSptCoreMajor = 5;
#endif

        Assert.Equal(new SemanticVersioning.Version(expectedVersion), metadata.Version);
        Assert.Equal(new SemanticVersioning.Range(expectedRange), metadata.SptVersion);

        Assembly modAssembly = typeof(ModMetadata).Assembly;
        Version? asmVersion = modAssembly.GetName().Version;
        Assert.NotNull(asmVersion);
        Assert.Equal($"{expectedVersion}.0", asmVersion.ToString());

        AssemblyName sptCoreRef = Assert.Single(
            modAssembly.GetReferencedAssemblies(),
            reference => string.Equals(reference.Name, "SPTarkov.Server.Core", StringComparison.Ordinal));
        Assert.NotNull(sptCoreRef.Version);
        Assert.Equal(expectedSptCoreMajor, sptCoreRef.Version.Major);

        // Forge DllMetadataReader scans ModMetadata..ctor IL for ldstr (0x72) string literals.
        ConstructorInfo ctor = Assert.Single(typeof(ModMetadata).GetConstructors(BindingFlags.Public | BindingFlags.Instance), c => c.GetParameters().Length == 0);
        byte[]? il = ctor.GetMethodBody()?.GetILAsByteArray();
        Assert.NotNull(il);
        Assert.Contains((byte)0x72, il);
    }

    [Fact]
    public void LiveSptData_VerifiesDonorStimInjectorCaseHandbookEconomyBuffsCraftsAndLabsLoot()
    {
        List<string> availableDirs = DiscoverLiveSptDataDirectories();
        if (string.Equals(Environment.GetEnvironmentVariable("SPT_REQUIRE_LIVE_DATA"), "1", StringComparison.Ordinal))
        {
            Assert.True(availableDirs.Count >= 2, $"Expected >= 2 live SPT_Data directories (SPT 5.0 + SPT 4.1), found {availableDirs.Count}.");
        }

        if (availableDirs.Count == 0)
        {
            return;
        }

        VitalStimConfig defaults = new();

        foreach (string sptDataDir in availableDirs)
        {
            string dbDir = System.IO.Path.Combine(sptDataDir, "database");
            string itemsPath = System.IO.Path.Combine(dbDir, "templates", "items.json");
            string handbookPath = System.IO.Path.Combine(dbDir, "templates", "handbook.json");
            string pricesPath = System.IO.Path.Combine(dbDir, "templates", "prices.json");
            string globalsPath = System.IO.Path.Combine(dbDir, "globals.json");
            string therapistBasePath = System.IO.Path.Combine(dbDir, "traders", VitalStimConstants.TherapistTraderId, "base.json");
            string productionPath = System.IO.Path.Combine(dbDir, "hideout", "production.json");
            string labStaticLootPath = System.IO.Path.Combine(dbDir, "locations", "laboratory", "staticLoot.json");
            string labLooseLootPath = System.IO.Path.Combine(dbDir, "locations", "laboratory", "looseLoot.json");

            using JsonDocument itemsDoc = JsonDocument.Parse(File.ReadAllText(itemsPath));
            JsonElement root = itemsDoc.RootElement;

            // Custom IDs must never collide with vanilla templates.
            Assert.False(root.TryGetProperty(VitalStimConstants.VitalStimTemplateId, out _));
            Assert.False(root.TryGetProperty(VitalStimConstants.TherapistAssortItemId, out _));
            Assert.False(root.TryGetProperty(VitalStimConstants.MedstationRecipeId, out _));

            // Non-durability-cheesable Medstation craft reagents and medical containers must exist.
            Assert.True(root.TryGetProperty(VitalStimConstants.PropitalTemplateId, out JsonElement propital));
            Assert.Equal(0, propital.GetProperty("_props").GetProperty("MaxHpResource").GetInt32());
            Assert.True(root.TryGetProperty(VitalStimConstants.PileOfMedsTemplateId, out _));
            Assert.True(root.TryGetProperty(VitalStimConstants.DisposableSyringeTemplateId, out _));
            Assert.True(root.TryGetProperty(VitalStimConstants.MedBoxContainerId, out _));
            Assert.True(root.TryGetProperty(VitalStimConstants.MedBagContainerId, out _));

            // Donor stim (SJ12) must exist under Stimulator parent with clean loot/container prefabs.
            Assert.True(root.TryGetProperty(VitalStimConstants.DonorStimTemplateId, out JsonElement donor));
            Assert.Equal(VitalStimConstants.StimulatorParentId, donor.GetProperty("_parent").GetString());
            JsonElement donorProps = donor.GetProperty("_props");
            Assert.False(string.IsNullOrWhiteSpace(donorProps.GetProperty("Prefab").GetProperty("path").GetString()));
            Assert.False(string.IsNullOrWhiteSpace(donorProps.GetProperty("UsePrefab").GetProperty("path").GetString()));

            // Injector Case must accept the Stimulator parent class.
            Assert.True(root.TryGetProperty("619cbf7d23893217ec30b689", out JsonElement injectorCase));
            JsonElement filters = injectorCase.GetProperty("_props").GetProperty("Grids")[0].GetProperty("_props").GetProperty("filters")[0].GetProperty("Filter");
            bool acceptsStimulator = filters.EnumerateArray().Any(e => e.GetString() == VitalStimConstants.StimulatorParentId);
            Assert.True(acceptsStimulator);

            // CMS DestroyedPart retention must stay strictly higher than VitalStim's harsher defaults.
            Assert.True(root.TryGetProperty("5d02778e86f774203e7dedbe", out JsonElement cms));
            JsonElement cmsDestroyed = cms.GetProperty("_props").GetProperty("effects_damage").GetProperty("DestroyedPart");
            double cmsMin = cmsDestroyed.GetProperty("healthPenaltyMin").GetDouble();
            double cmsMax = cmsDestroyed.GetProperty("healthPenaltyMax").GetDouble();
            Assert.True(defaults.HealthPenaltyMin < cmsMin, $"Expected VitalStim min ({defaults.HealthPenaltyMin}) < CMS min ({cmsMin}) in {sptDataDir}.");
            Assert.True(defaults.HealthPenaltyMax < cmsMax, $"Expected VitalStim max ({defaults.HealthPenaltyMax}) < CMS max ({cmsMax}) in {sptDataDir}.");

            // Handbook category for injectors must exist.
            using JsonDocument hbDoc = JsonDocument.Parse(File.ReadAllText(handbookPath));
            bool hasCategory = hbDoc.RootElement
                .GetProperty("Categories")
                .EnumerateArray()
                .Any(c => c.GetProperty("Id").GetString() == VitalStimConstants.HandbookInjectorsParentId);
            Assert.True(hasCategory);

            // Therapist sellback cannot exceed Therapist buy price (anti-arbitrage guarantee).
            using JsonDocument therapistDoc = JsonDocument.Parse(File.ReadAllText(therapistBasePath));
            int minBuyPriceCoef = therapistDoc.RootElement
                .GetProperty("loyaltyLevels")
                .EnumerateArray()
                .Min(level => level.GetProperty("buy_price_coef").GetInt32());
            double maxSellbackRoubles = defaults.HandbookPriceRoubles * ((100.0 - minBuyPriceCoef) / 100.0);
            Assert.True(
                maxSellbackRoubles < defaults.TherapistPriceRoubles,
                $"Expected Therapist sellback ({maxSellbackRoubles}) < buy price ({defaults.TherapistPriceRoubles}) in {sptDataDir}.");

            // Flea market anchor templates and craft reagents must have positive prices, and crafted
            // trader sellback must stay strictly below craft reagent cost (anti-arbitrage guarantee).
            using JsonDocument pricesDoc = JsonDocument.Parse(File.ReadAllText(pricesPath));
            Assert.True(pricesDoc.RootElement.TryGetProperty(VitalStimConstants.PropitalTemplateId, out JsonElement propitalPrice));
            Assert.True(propitalPrice.GetDouble() > 0);
            Assert.True(pricesDoc.RootElement.TryGetProperty(VitalStimConstants.CmsTemplateId, out JsonElement cmsPrice));
            Assert.True(cmsPrice.GetDouble() > 0);
            Assert.True(pricesDoc.RootElement.TryGetProperty(VitalStimConstants.PileOfMedsTemplateId, out JsonElement medsPrice));
            Assert.True(pricesDoc.RootElement.TryGetProperty(VitalStimConstants.DisposableSyringeTemplateId, out JsonElement syringePrice));
            double craftReagentFleaCost = propitalPrice.GetDouble() + (2.0 * medsPrice.GetDouble()) + (2.0 * syringePrice.GetDouble());
            double craftBatchSellback = defaults.CraftOutputCount * maxSellbackRoubles;
            Assert.True(
                craftBatchSellback < craftReagentFleaCost,
                $"Expected crafted batch sellback ({craftBatchSellback}) < reagent Flea cost ({craftReagentFleaCost}) in {sptDataDir}.");
            Assert.True(defaults.FleaPriceRoubles >= defaults.TherapistPriceRoubles);

            // globals.json must keep the Stimulator.Buffs schema, never collide with Buffs_VitalStim,
            // and RagFair tax must prevent Therapist -> Flea flipping even with Intel Center Lv3 (-30% tax).
            using JsonDocument globalsDoc = JsonDocument.Parse(File.ReadAllText(globalsPath));
            JsonElement ragFairConfig = globalsDoc.RootElement.GetProperty("config").GetProperty("RagFair");
            double itemTaxRate = ragFairConfig.GetProperty("communityItemTax").GetDouble();
            double reqTaxRate = ragFairConfig.GetProperty("communityRequirementTax").GetDouble();
            double liveAnchoredFlea = Math.Max(
                defaults.HandbookPriceRoubles,
                Math.Round((propitalPrice.GetDouble() + cmsPrice.GetDouble()) * defaults.FleaPriceAnchorMultiplier));
            foreach ((string label, double listedPrice) in new[]
            {
                ("fixed Flea", defaults.FleaPriceRoubles),
                ("live-anchored Flea", liveAnchoredFlea),
            })
            {
                Assert.True(
                    listedPrice >= defaults.TherapistPriceRoubles,
                    $"Expected {label} price ({listedPrice}) >= Therapist price ({defaults.TherapistPriceRoubles}) in {sptDataDir}.");
                double baseTax = ComputeRagFairListingTax(defaults.HandbookPriceRoubles, listedPrice, itemTaxRate, reqTaxRate);
                double intelCenter3Net = listedPrice - (baseTax * 0.7);
                Assert.True(
                    intelCenter3Net < defaults.TherapistPriceRoubles,
                    $"Expected {label} net after IC3 RagFair tax ({intelCenter3Net:F0}) < Therapist buy ({defaults.TherapistPriceRoubles}) in {sptDataDir}.");
            }
            JsonElement buffsObj = globalsDoc.RootElement
                .GetProperty("config")
                .GetProperty("Health")
                .GetProperty("Effects")
                .GetProperty("Stimulator")
                .GetProperty("Buffs");
            Assert.False(buffsObj.TryGetProperty(VitalStimConstants.BuffKey, out _));
            HashSet<string> vanillaBuffTypes = buffsObj
                .EnumerateObject()
                .SelectMany(prop => prop.Value.EnumerateArray())
                .Select(entry => entry.GetProperty("BuffType").GetString() ?? string.Empty)
                .ToHashSet(StringComparer.Ordinal);
            foreach (StimulatorBuffModel customBuff in VitalStimRegistrar.BuildStimulatorBuffs(defaults))
            {
                Assert.Contains(customBuff.BuffType, vanillaBuffTypes);
            }

            // Hideout production recipes must not collide with MedstationRecipeId.
            using JsonDocument prodDoc = JsonDocument.Parse(File.ReadAllText(productionPath));
            bool recipeCollision = prodDoc.RootElement
                .GetProperty("recipes")
                .EnumerateArray()
                .Any(r => r.TryGetProperty("_id", out JsonElement idEl) && idEl.GetString() == VitalStimConstants.MedstationRecipeId);
            Assert.False(recipeCollision);

            // Real The Lab static & loose loot tables must contain donor SJ12 / Propital spawns so loot injection matches real pools.
            string labStaticRaw = File.ReadAllText(labStaticLootPath);
            string labLooseRaw = File.ReadAllText(labLooseLootPath);
            Assert.Contains(VitalStimConstants.DonorStimTemplateId, labStaticRaw, StringComparison.Ordinal);
            Assert.Contains(VitalStimConstants.PropitalTemplateId, labStaticRaw, StringComparison.Ordinal);
            Assert.Contains(VitalStimConstants.DonorStimTemplateId, labLooseRaw, StringComparison.Ordinal);

            using JsonDocument labStaticDoc = JsonDocument.Parse(labStaticRaw);
            Dictionary<MongoId, StaticLootDetails> parsedStatic = [];
            foreach (JsonProperty containerProp in labStaticDoc.RootElement.EnumerateObject())
            {
                if (!MongoId.IsValidMongoId(containerProp.Name)
                    || !containerProp.Value.TryGetProperty("itemDistribution", out JsonElement distArray))
                {
                    continue;
                }

                List<ItemDistribution> items = [];
                foreach (JsonElement distEntry in distArray.EnumerateArray())
                {
                    string? tpl = distEntry.GetProperty("tpl").GetString();
                    float prob = (float)distEntry.GetProperty("relativeProbability").GetDouble();
                    if (!string.IsNullOrWhiteSpace(tpl) && MongoId.IsValidMongoId(tpl))
                    {
                        items.Add(new ItemDistribution { Tpl = new MongoId(tpl), RelativeProbability = prob });
                    }
                }

                parsedStatic[new MongoId(containerProp.Name)] = new StaticLootDetails { ItemDistribution = items };
            }

            int injectedContainers = VitalStimRegistrar.ApplyStaticLootSpawns(parsedStatic, defaults);
            Assert.True(injectedContainers > 0, $"Expected > 0 Labs static containers matched in {sptDataDir}.");
        }
    }

    private static double ComputeRagFairListingTax(
        double baseValue,
        double listedPrice,
        double itemTaxPercent,
        double reqTaxPercent)
    {
        double po = Math.Log10(baseValue / listedPrice);
        double pr = Math.Log10(listedPrice / baseValue);
        if (listedPrice >= baseValue)
        {
            pr = Math.Pow(pr, 1.08);
        }
        else
        {
            po = Math.Pow(po, 1.08);
        }

        return (baseValue * (itemTaxPercent / 100.0) * Math.Pow(4.0, po))
            + (listedPrice * (reqTaxPercent / 100.0) * Math.Pow(4.0, pr));
    }

    private static List<string> DiscoverLiveSptDataDirectories()
    {
        List<string> rawCandidates = [];

        foreach (string envVar in new[] { "SPT5_DATA_DIR", "SPT4_DATA_DIR", "SPT_DATA_DIR", "SPT_DATA_PATH", "SPT5_DIR", "SPT4_DIR", "SPT_DIR" })
        {
            string? val = Environment.GetEnvironmentVariable(envVar);
            if (!string.IsNullOrWhiteSpace(val))
            {
                rawCandidates.Add(val.Trim());
            }
        }

        string repoRoot = VitalStimTestHelpers.FindRepoRoot();
        string dotEnvPath = System.IO.Path.Combine(repoRoot, ".env");
        if (File.Exists(dotEnvPath))
        {
            foreach (string rawLine in File.ReadAllLines(dotEnvPath))
            {
                string line = rawLine.Trim();
                if (line.Length == 0 || line.StartsWith('#'))
                {
                    continue;
                }

                int eqIndex = line.IndexOf('=', StringComparison.Ordinal);
                if (eqIndex <= 0)
                {
                    continue;
                }

                string key = line[..eqIndex].Trim();
                string val = line[(eqIndex + 1)..].Trim().Trim('"', '\'');
                if (val.Length > 0 && key is "SPT5_DATA_DIR" or "SPT4_DATA_DIR" or "SPT_DATA_DIR" or "SPT_DATA_PATH" or "SPT5_DIR" or "SPT4_DIR" or "SPT_DIR")
                {
                    rawCandidates.Add(val);
                }
            }
        }

        List<string> resolved = [];
        foreach (string candidate in rawCandidates)
        {
            string directDb = System.IO.Path.Combine(candidate, "database");
            if (Directory.Exists(directDb))
            {
                resolved.Add(System.IO.Path.GetFullPath(candidate));
                continue;
            }

            string runtimeData = System.IO.Path.Combine(candidate, "SPT_Runtime", "SPT_Data");
            if (Directory.Exists(System.IO.Path.Combine(runtimeData, "database")))
            {
                resolved.Add(System.IO.Path.GetFullPath(runtimeData));
            }
        }

        return resolved.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }
}
