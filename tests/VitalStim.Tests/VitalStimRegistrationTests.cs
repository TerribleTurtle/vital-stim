using System.Text.Json;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Models.Spt.Mod;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Models.Spt.Tables.Globals;
using VitalStim.Server;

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
        Assert.True(config.EnableStimulatorBuffs);
        Assert.Equal(25000.0, config.HandbookPriceRoubles);
        Assert.Equal(50000.0, config.FleaPriceRoubles);
        Assert.False(config.UseLiveFleaPriceAnchor);
        Assert.Equal(3, config.TherapistLoyaltyLevel);
        Assert.True(config.EnableMedstationCraft);
        Assert.Equal(2, config.MedstationLevel);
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
    public void RepoConfigJson_LoadsCleanlyWithZeroWarnings()
    {
        string repoRoot = System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));
        (VitalStimConfig config, IReadOnlyList<string> warnings) = VitalStimConfigLoader.LoadFromDirectory(repoRoot);

        Assert.Empty(warnings);
        Assert.True(config.Enabled);
        Assert.Equal(1, config.MaxHpResource);
        Assert.Equal("violet", config.BackgroundColor);
    }

    [Theory]
    [InlineData(1, true, VitalStimConstants.BuffKey)]
    [InlineData(0, true, VitalStimConstants.BuffKey)]
    [InlineData(1, false, "")]
    public void BuildCloneDetails_AppliesSurgeryPropertiesAndSpikeKnobs(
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
        Assert.Contains("stationary", details.Locales["en"].Description, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("full health", details.Locales["en"].Description, StringComparison.OrdinalIgnoreCase);

        Assert.NotNull(details.OverrideProperties);
        Assert.Equal(maxHpResource, details.OverrideProperties.MaxHpResource);
        Assert.Equal(2.0, details.OverrideProperties.MedUseTime);
        Assert.Equal(0, details.OverrideProperties.HpResourceRate);
        Assert.Equal("violet", details.OverrideProperties.BackgroundColor);
        Assert.Equal(expectedBuffKey, details.OverrideProperties.StimulatorBuffs);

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
    public void BuildStimulatorBuffs_ProducesMicroRegenAndDelayedDebuffs()
    {
        List<StimulatorBuff> buffs = VitalStimRegistrar.BuildStimulatorBuffs(new VitalStimConfig());

        Assert.Equal(4, buffs.Count);

        StimulatorBuff regen = Assert.Single(buffs, b => b.BuffType == "HealthRate");
        Assert.Equal(1.5, regen.Value);
        Assert.Equal(10.0, regen.Duration);
        Assert.Equal(1.0, regen.Delay);

        StimulatorBuff tremor = Assert.Single(buffs, b => b.BuffType == "HandsTremor");
        Assert.Equal(20.0, tremor.Delay);
        Assert.Equal(30.0, tremor.Duration);

        StimulatorBuff energy = Assert.Single(buffs, b => b.BuffType == "EnergyRate");
        Assert.Equal(-0.5, energy.Value);
        Assert.Equal(20.0, energy.Delay);
        Assert.Equal(20.0, energy.Duration);

        StimulatorBuff hydration = Assert.Single(buffs, b => b.BuffType == "HydrationRate");
        Assert.Equal(-0.5, hydration.Value);
        Assert.Equal(20.0, hydration.Delay);
        Assert.Equal(20.0, hydration.Duration);
    }

    [Fact]
    public void BuildStimulatorBuffs_WhenDisabled_ReturnsEmptyList()
    {
        List<StimulatorBuff> buffs = VitalStimRegistrar.BuildStimulatorBuffs(new VitalStimConfig { EnableStimulatorBuffs = false });

        Assert.Empty(buffs);
    }

    [Fact]
    public void AddTherapistOffer_IsIdempotentAndWritesExpectedAssortEntry()
    {
        Trader therapist = new()
        {
            Base = new TraderBase { Id = new MongoId(VitalStimConstants.TherapistTraderId), Name = "Therapist" },
            Dialogue = [],
            QuestAssort = [],
            Assort = new TraderAssort
            {
                Items = [],
                BarterScheme = [],
                LoyalLevelItems = [],
            },
        };

        TradersTable table = new()
        {
            [new MongoId(VitalStimConstants.TherapistTraderId)] = therapist,
        };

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
    public void LiveSptData_VerifiesDonorStimInjectorCaseHandbookAndCmsRetentionContract()
    {
        string[] candidateDataDirs =
        [
            Environment.GetEnvironmentVariable("SPT_DATA_DIR") ?? string.Empty,
            Environment.GetEnvironmentVariable("SPT_DATA_PATH") ?? string.Empty,
            @"D:\real5\SPT_Runtime\SPT_Data",
            @"D:\SPT4.1.7\SPT_Runtime\SPT_Data",
        ];

        List<string> availableDirs = candidateDataDirs
            .Where(path => !string.IsNullOrWhiteSpace(path) && Directory.Exists(System.IO.Path.Combine(path, "database")))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (availableDirs.Count == 0)
        {
            return;
        }

        VitalStimConfig defaults = new();

        foreach (string sptDataDir in availableDirs)
        {
            string itemsPath = System.IO.Path.Combine(sptDataDir, "database", "templates", "items.json");
            string handbookPath = System.IO.Path.Combine(sptDataDir, "database", "templates", "handbook.json");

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
        }
    }
}
