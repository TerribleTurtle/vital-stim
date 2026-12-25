using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Models.Spt.Mod;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Models.Spt.Tables.Globals;

namespace VitalStim.Server;

public static class VitalStimRegistrar
{
    public static NewItemFromCloneDetails BuildCloneDetails(VitalStimConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);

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
            FleaPriceRoubles = config.FleaPriceRoubles,
            AddToWeaponShelf = false,
            Locales = new Dictionary<string, LocaleDetails>
            {
                ["en"] = new LocaleDetails
                {
                    Name = "Vital Stim surgical injector",
                    ShortName = "SURG",
                    Description =
                        "Single-use emergency field surgery stimulant injector. Rapidly restores a destroyed limb "
                        + "under fire at a steep permanent max-HP penalty, followed by a brief micro-regeneration "
                        + "burst and delayed tremor and metabolic crash.",
                },
            },
            OverrideProperties = new TemplateItemProperties
            {
                MaxHpResource = config.MaxHpResource,
                MedUseTime = config.UseTimeSeconds,
                HpResourceRate = 0,
                BackgroundColor = config.BackgroundColor,
                StimulatorBuffs = config.EnableStimulatorBuffs ? VitalStimConstants.BuffKey : string.Empty,
                EffectsDamage = new Dictionary<DamageEffectType, EffectsDamageProperties>
                {
                    [DamageEffectType.DestroyedPart] = new EffectsDamageProperties
                    {
                        Delay = 0,
                        Duration = 0,
                        FadeOut = 0,
                        HealthPenaltyMin = config.HealthPenaltyMin,
                        HealthPenaltyMax = config.HealthPenaltyMax,
                    },
                },
            },
        };
    }

    public static List<StimulatorBuff> BuildStimulatorBuffs(VitalStimConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);

        if (!config.EnableStimulatorBuffs)
        {
            return [];
        }

        List<StimulatorBuff> buffs = [];

        if (config.RegenHealthRatePerSecond > 0 && config.RegenDurationSeconds > 0)
        {
            buffs.Add(new StimulatorBuff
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

        if (config.TremorDurationSeconds > 0)
        {
            buffs.Add(new StimulatorBuff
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
            buffs.Add(new StimulatorBuff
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
            buffs.Add(new StimulatorBuff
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

        List<StimulatorBuff> buffs = BuildStimulatorBuffs(config);
        Dictionary<string, List<StimulatorBuff>> buffMap = globalTable.Configuration.Health.Effects.Stimulator.Buffs;
        buffMap[VitalStimConstants.BuffKey] = buffs;
        return buffs.Count;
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
                    Type = "ItemRequirement",
                    Count = config.TherapistPriceRoubles,
                    Template = new MongoId(VitalStimConstants.RoublesTemplateId),
                },
            ],
        ];

        therapist.Assort.LoyalLevelItems[offerId] = config.TherapistLoyaltyLevel;
        return true;
    }
}
