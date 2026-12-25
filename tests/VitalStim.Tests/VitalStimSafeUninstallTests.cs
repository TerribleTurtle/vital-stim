using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Eft.Profile;
using SPTarkov.Server.Core.Models.Eft.Ragfair;
using VitalStim.Server;

namespace VitalStim.Tests;

public sealed class VitalStimSafeUninstallTests
{
    [Fact]
    public void ScrubProfile_RemovesAllReferencesAcrossEveryProfileZoneAndPreservesVanillaItems()
    {
        MongoId vitalStimTpl = new(VitalStimConstants.VitalStimTemplateId);
        MongoId recipeId = new(VitalStimConstants.MedstationRecipeId);
        MongoId propitalTpl = new(VitalStimConstants.PropitalTemplateId);
        MongoId cmsTpl = new(VitalStimConstants.CmsTemplateId);

        MongoId pmcStim1 = new();
        MongoId pmcStim2 = new();
        MongoId pmcPropital = new();
        MongoId scavStim = new();
        MongoId scavCms = new();

        SptProfile profile = new()
        {
            CharacterData = new Characters
            {
                PmcData = new PmcData
                {
                    Inventory = new BotBaseInventory
                    {
                        Items =
                        [
                            new Item { Id = pmcStim1, Template = vitalStimTpl, ParentId = "stash" },
                            new Item { Id = pmcStim2, Template = vitalStimTpl, ParentId = "cultist_circle_stash" },
                            new Item { Id = pmcPropital, Template = propitalTpl, ParentId = "stash" },
                        ],
                        FastPanel = new Dictionary<string, MongoId>
                        {
                            ["Item4"] = pmcStim1,
                            ["Item5"] = pmcPropital,
                        },
                        FavoriteItems = [pmcStim1, pmcPropital],
                    },
                    InsuredItems =
                    [
                        new InsuredItem { TId = new MongoId(VitalStimConstants.TherapistTraderId), ItemId = pmcStim1 },
                        new InsuredItem { TId = new MongoId(VitalStimConstants.TherapistTraderId), ItemId = pmcPropital },
                    ],
                    Hideout = new Hideout
                    {
                        Production = new Dictionary<MongoId, Production?>
                        {
                            [recipeId] = new Production
                            {
                                RecipeId = recipeId,
                                Products = [new Item { Id = new MongoId(), Template = vitalStimTpl }],
                            },
                            [new MongoId("5d8f614c9ea122564c316462")] = new Production
                            {
                                RecipeId = new MongoId("5d8f614c9ea122564c316462"),
                                Products = [new Item { Id = new MongoId(), Template = propitalTpl }],
                            },
                        },
                    },
                    RagfairInfo = new RagfairInfo
                    {
                        Offers =
                        [
                            new RagfairOffer
                            {
                                Id = new MongoId(),
                                User = new RagfairOfferUser { Id = new MongoId() },
                                Items = [new Item { Id = new MongoId(), Template = vitalStimTpl }],
                            },
                            new RagfairOffer
                            {
                                Id = new MongoId(),
                                User = new RagfairOfferUser { Id = new MongoId() },
                                Items = [new Item { Id = new MongoId(), Template = propitalTpl }],
                                Requirements =
                                [
                                    new OfferRequirement
                                    {
                                        TemplateId = vitalStimTpl,
                                        Count = 1,
                                    },
                                ],
                            },
                            new RagfairOffer
                            {
                                Id = new MongoId(),
                                User = new RagfairOfferUser { Id = new MongoId() },
                                Items = [new Item { Id = new MongoId(), Template = propitalTpl }],
                            },
                        ],
                    },
                    WishList = new Dictionary<MongoId, int>
                    {
                        [vitalStimTpl] = 0,
                        [propitalTpl] = 0,
                    },
                    Encyclopedia = new Dictionary<MongoId, bool>
                    {
                        [vitalStimTpl] = true,
                        [propitalTpl] = true,
                    },
                },
                ScavData = new PmcData
                {
                    Inventory = new BotBaseInventory
                    {
                        Items =
                        [
                            new Item { Id = scavStim, Template = vitalStimTpl },
                            new Item { Id = scavCms, Template = cmsTpl },
                        ],
                    },
                    WishList = new Dictionary<MongoId, int>
                    {
                        [vitalStimTpl] = 0,
                    },
                    Encyclopedia = new Dictionary<MongoId, bool>
                    {
                        [vitalStimTpl] = true,
                    },
                },
            },
            DialogueRecords = new Dictionary<MongoId, Dialogue>
            {
                [new MongoId(VitalStimConstants.TherapistTraderId)] = new Dialogue
                {
                    Id = new MongoId(VitalStimConstants.TherapistTraderId),
                    Messages =
                    [
                        new Message
                        {
                            Id = new MongoId(),
                            HasRewards = true,
                            RewardCollected = false,
                            Items = new MessageItems
                            {
                                Data =
                                [
                                    new Item { Id = new MongoId(), Template = vitalStimTpl },
                                ],
                            },
                        },
                        new Message
                        {
                            Id = new MongoId(),
                            HasRewards = true,
                            RewardCollected = false,
                            Items = new MessageItems
                            {
                                Data =
                                [
                                    new Item { Id = new MongoId(), Template = vitalStimTpl },
                                    new Item { Id = new MongoId(), Template = propitalTpl },
                                ],
                            },
                        },
                        new Message
                        {
                            Id = new MongoId(),
                            HasRewards = true,
                            RewardCollected = true,
                            Items = new MessageItems
                            {
                                Data =
                                [
                                    new Item { Id = new MongoId(), Template = vitalStimTpl },
                                ],
                            },
                        },
                    ],
                },
            },
            InsuranceList =
            [
                new Insurance
                {
                    Items =
                    [
                        new Item { Id = new MongoId(), Template = vitalStimTpl },
                        new Item { Id = new MongoId(), Template = cmsTpl },
                    ],
                },
            ],
            BtrDeliveryList =
            [
                new BtrDelivery
                {
                    Id = new MongoId(),
                    Items =
                    [
                        new Item { Id = new MongoId(), Template = vitalStimTpl },
                        new Item { Id = new MongoId(), Template = propitalTpl },
                    ],
                },
            ],
            UserBuildData = new UserBuilds
            {
                EquipmentBuilds =
                [
                    new EquipmentBuild
                    {
                        Items =
                        [
                            new Item { Id = new MongoId(), Template = vitalStimTpl },
                            new Item { Id = new MongoId(), Template = propitalTpl },
                        ],
                    },
                ],
                WeaponBuilds = [],
                MagazineBuilds = [],
            },
        };

        ProfileScrubReport report = VitalStimSafeUninstallService.ScrubProfile(profile, vitalStimTpl, recipeId);

        Assert.Equal(2, report.PmcInventoryRemoved);
        Assert.Equal(1, report.ScavInventoryRemoved);
        Assert.Equal(3, report.DialogueAttachmentRemoved);
        Assert.Equal(1, report.InsuranceRemoved);
        Assert.Equal(1, report.BtrDeliveryRemoved);
        Assert.Equal(1, report.HideoutProductionRemoved);
        Assert.Equal(2, report.RagfairOfferRemoved);
        Assert.Equal(1, report.UserBuildItemRemoved);
        Assert.Equal(2, report.WishlistRemoved);
        Assert.Equal(2, report.EncyclopediaRemoved);
        Assert.Equal(1, report.FastPanelRefsRemoved);
        Assert.Equal(1, report.InsuredItemRefsRemoved);
        // Refundable owned items: 2 PMC + 1 Scav + 2 unclaimed Dialogue (not the 1 already-collected) + 1 Insurance + 1 BTR + 1 owned Ragfair (not the barter requirement offer) = 8
        Assert.Equal(8, report.RefundableItemCount);

        // Zero references remain anywhere in the profile.
        Assert.Equal(0, VitalStimSafeUninstallService.CountRemainingReferences(profile, vitalStimTpl, recipeId));

        // Unrelated vanilla items and state remain intact.
        Assert.Single(profile.CharacterData.PmcData.Inventory.Items, i => i.Id == pmcPropital);
        Assert.Single(profile.CharacterData.PmcData.Inventory.FastPanel);
        Assert.Single(profile.CharacterData.PmcData.Inventory.FavoriteItems!);
        Assert.Single(profile.CharacterData.PmcData.InsuredItems);
        Assert.Single(profile.CharacterData.PmcData.Hideout.Production);
        Assert.Single(profile.CharacterData.PmcData.RagfairInfo.Offers);
        Assert.Single(profile.CharacterData.PmcData.WishList);
        Assert.Single(profile.CharacterData.PmcData.Encyclopedia);
        Assert.Single(profile.CharacterData.ScavData.Inventory.Items, i => i.Id == scavCms);

        // Mail that only held Vital Stim has HasRewards cleared; mixed mail keeps Propital.
        List<Message> messages = profile.DialogueRecords[new MongoId(VitalStimConstants.TherapistTraderId)].Messages!;
        Assert.False(messages[0].HasRewards);
        Assert.True(messages[0].RewardCollected);
        Assert.True(messages[1].HasRewards);
        Assert.Single(messages[1].Items!.Data!);
    }

    [Fact]
    public void BuildRefundRoubleItems_SplitsStacksAtMaxRoubleStackSize()
    {
        Assert.Empty(VitalStimSafeUninstallService.BuildRefundRoubleItems(0, 25000));

        List<Item> smallRefund = VitalStimSafeUninstallService.BuildRefundRoubleItems(3, 25000);
        Item singleStack = Assert.Single(smallRefund);
        Assert.Equal(new MongoId(VitalStimConstants.RoublesTemplateId), singleStack.Template);
        Assert.Equal(75000, singleStack.Upd!.StackObjectsCount);

        // 25 * 25,000 = 625,000 RUB -> 500,000 + 125,000
        List<Item> splitRefund = VitalStimSafeUninstallService.BuildRefundRoubleItems(25, 25000);
        Assert.Equal(2, splitRefund.Count);
        Assert.Equal(500000, splitRefund[0].Upd!.StackObjectsCount);
        Assert.Equal(125000, splitRefund[1].Upd!.StackObjectsCount);
    }
}
