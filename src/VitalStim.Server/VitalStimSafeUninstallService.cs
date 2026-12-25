using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Eft.Profile;
using SPTarkov.Server.Core.Models.Eft.Ragfair;
using SPTarkov.Server.Core.Servers;
using SPTarkov.Server.Core.Services.Commerce;

namespace VitalStim.Server;

public sealed record ProfileScrubReport(
    int PmcInventoryRemoved,
    int ScavInventoryRemoved,
    int DialogueAttachmentRemoved,
    int InsuranceRemoved,
    int BtrDeliveryRemoved,
    int HideoutProductionRemoved,
    int RagfairOfferRemoved,
    int UserBuildItemRemoved,
    int WishlistRemoved,
    int EncyclopediaRemoved,
    int FastPanelRefsRemoved,
    int InsuredItemRefsRemoved,
    int RefundableItemCount)
{
    public int TotalChanges =>
        PmcInventoryRemoved
        + ScavInventoryRemoved
        + DialogueAttachmentRemoved
        + InsuranceRemoved
        + BtrDeliveryRemoved
        + HideoutProductionRemoved
        + RagfairOfferRemoved
        + UserBuildItemRemoved
        + WishlistRemoved
        + EncyclopediaRemoved
        + FastPanelRefsRemoved
        + InsuredItemRefsRemoved;
}

public static class VitalStimSafeUninstallService
{
    public static ProfileScrubReport ScrubProfile(
        SptProfile profile,
        MongoId templateId,
        MongoId recipeId)
    {
        ArgumentNullException.ThrowIfNull(profile);

        (int pmcInv, int pmcFast, int pmcInsured) = ScrubCharacterInventory(profile.CharacterData?.PmcData, templateId);
        (int scavInv, int scavFast, int scavInsured) = ScrubCharacterInventory(profile.CharacterData?.ScavData, templateId);

        (int dialogueRemoved, int dialogueRefundable) = ScrubDialogues(profile.DialogueRecords, templateId);
        int insuranceRemoved = ScrubInsuranceList(profile.InsuranceList, templateId);
        int btrRemoved = ScrubBtrDeliveryList(profile.BtrDeliveryList, templateId);
        int hideoutProdRemoved = ScrubHideoutProductions(profile.CharacterData?.PmcData?.Hideout, templateId, recipeId);
        (int ragfairOffersRemoved, int ragfairRefundable) = ScrubRagfairOffers(profile.CharacterData?.PmcData?.RagfairInfo, templateId);
        int userBuildRemoved = ScrubUserBuilds(profile.UserBuildData, templateId);

        int wishlistRemoved = ScrubWishlist(profile.CharacterData?.PmcData, templateId)
            + ScrubWishlist(profile.CharacterData?.ScavData, templateId);
        int encyclopediaRemoved = ScrubEncyclopedia(profile.CharacterData?.PmcData, templateId)
            + ScrubEncyclopedia(profile.CharacterData?.ScavData, templateId);

        int refundableItems = pmcInv + scavInv + dialogueRefundable + insuranceRemoved + btrRemoved + ragfairRefundable;

        return new ProfileScrubReport(
            PmcInventoryRemoved: pmcInv,
            ScavInventoryRemoved: scavInv,
            DialogueAttachmentRemoved: dialogueRemoved,
            InsuranceRemoved: insuranceRemoved,
            BtrDeliveryRemoved: btrRemoved,
            HideoutProductionRemoved: hideoutProdRemoved,
            RagfairOfferRemoved: ragfairOffersRemoved,
            UserBuildItemRemoved: userBuildRemoved,
            WishlistRemoved: wishlistRemoved,
            EncyclopediaRemoved: encyclopediaRemoved,
            FastPanelRefsRemoved: pmcFast + scavFast,
            InsuredItemRefsRemoved: pmcInsured + scavInsured,
            RefundableItemCount: refundableItems);
    }

    public static int CountRemainingReferences(
        SptProfile profile,
        MongoId templateId,
        MongoId recipeId)
    {
        ArgumentNullException.ThrowIfNull(profile);

        int count = 0;

        count += CountCharacterReferences(profile.CharacterData?.PmcData, templateId, recipeId);
        count += CountCharacterReferences(profile.CharacterData?.ScavData, templateId, recipeId);

        if (profile.DialogueRecords is not null)
        {
            foreach (Dialogue dialogue in profile.DialogueRecords.Values)
            {
                if (dialogue?.Messages is null)
                {
                    continue;
                }

                foreach (Message message in dialogue.Messages)
                {
                    if (message?.Items?.Data is not null)
                    {
                        count += message.Items.Data.Count(item => item.Template == templateId);
                    }
                }
            }
        }

        if (profile.InsuranceList is not null)
        {
            foreach (Insurance insurance in profile.InsuranceList)
            {
                if (insurance?.Items is not null)
                {
                    count += insurance.Items.Count(item => item.Template == templateId);
                }
            }
        }

        if (profile.BtrDeliveryList is not null)
        {
            foreach (BtrDelivery delivery in profile.BtrDeliveryList)
            {
                if (delivery?.Items is not null)
                {
                    count += delivery.Items.Count(item => item.Template == templateId);
                }
            }
        }

        if (profile.UserBuildData is not null)
        {
            if (profile.UserBuildData.EquipmentBuilds is not null)
            {
                foreach (EquipmentBuild build in profile.UserBuildData.EquipmentBuilds)
                {
                    if (build?.Items is not null)
                    {
                        count += build.Items.Count(item => item.Template == templateId);
                    }
                }
            }

            if (profile.UserBuildData.WeaponBuilds is not null)
            {
                foreach (WeaponBuild build in profile.UserBuildData.WeaponBuilds)
                {
                    if (build?.Items is not null)
                    {
                        count += build.Items.Count(item => item.Template == templateId);
                    }
                }
            }
        }

        return count;
    }

    public static List<Item> BuildRefundRoubleItems(int itemCount, double handbookPriceRoubles)
    {
        if (itemCount <= 0 || !double.IsFinite(handbookPriceRoubles) || handbookPriceRoubles <= 0)
        {
            return [];
        }

        long totalRoubles = (long)Math.Round(itemCount * handbookPriceRoubles);
        if (totalRoubles <= 0)
        {
            return [];
        }

        List<Item> stacks = [];
        MongoId roublesTpl = new(VitalStimConstants.RoublesTemplateId);

        long remaining = totalRoubles;
        while (remaining > 0)
        {
            long stackSize = Math.Min(remaining, VitalStimConstants.RoublesMaxStack);
            stacks.Add(new Item
            {
                Id = new MongoId(),
                Template = roublesTpl,
                Upd = new Upd
                {
                    StackObjectsCount = stackSize,
                },
            });
            remaining -= stackSize;
        }

        return stacks;
    }

    private static (int ItemsRemoved, int FastPanelRemoved, int InsuredRemoved) ScrubCharacterInventory(
        PmcData? character,
        MongoId templateId)
    {
        if (character?.Inventory?.Items is null)
        {
            return (0, 0, 0);
        }

        List<Item> items = character.Inventory.Items;
        HashSet<MongoId> removedIds = CollectMatchingAndDescendantIds(items, templateId);
        if (removedIds.Count == 0)
        {
            return (0, 0, 0);
        }

        int itemsRemoved = items.RemoveAll(item => removedIds.Contains(item.Id));

        int fastPanelRemoved = 0;
        if (character.Inventory.FastPanel is not null)
        {
            List<string> staleKeys = character.Inventory.FastPanel
                .Where(kvp => removedIds.Contains(kvp.Value))
                .Select(kvp => kvp.Key)
                .ToList();

            foreach (string key in staleKeys)
            {
                if (character.Inventory.FastPanel.Remove(key))
                {
                    fastPanelRemoved++;
                }
            }
        }

        if (character.Inventory.FavoriteItems is not null)
        {
            List<MongoId> remainingFavorites = character.Inventory.FavoriteItems
                .Where(id => !removedIds.Contains(id))
                .ToList();
            character.Inventory.FavoriteItems = remainingFavorites;
        }

        int insuredRemoved = 0;
        if (character.InsuredItems is not null)
        {
            insuredRemoved = character.InsuredItems.RemoveAll(insured =>
                insured.ItemId.HasValue && removedIds.Contains(insured.ItemId.Value));
        }

        return (itemsRemoved, fastPanelRemoved, insuredRemoved);
    }

    private static (int Removed, int Refundable) ScrubDialogues(Dictionary<MongoId, Dialogue>? dialogues, MongoId templateId)
    {
        if (dialogues is null)
        {
            return (0, 0);
        }

        int removed = 0;
        int refundable = 0;
        foreach (Dialogue dialogue in dialogues.Values)
        {
            if (dialogue?.Messages is null)
            {
                continue;
            }

            foreach (Message message in dialogue.Messages)
            {
                if (message?.Items?.Data is null)
                {
                    continue;
                }

                HashSet<MongoId> removedIds = CollectMatchingAndDescendantIds(message.Items.Data, templateId);
                if (removedIds.Count == 0)
                {
                    continue;
                }

                bool claimableReward = message.HasRewards == true && message.RewardCollected != true;
                int removedHere = message.Items.Data.RemoveAll(item => removedIds.Contains(item.Id));
                removed += removedHere;
                if (claimableReward)
                {
                    refundable += removedHere;
                }

                if (message.Items.Data.Count == 0 && message.HasRewards == true)
                {
                    message.HasRewards = false;
                    message.RewardCollected = true;
                }
            }
        }

        return (removed, refundable);
    }

    private static int ScrubInsuranceList(List<Insurance>? insuranceList, MongoId templateId)
    {
        if (insuranceList is null)
        {
            return 0;
        }

        int removed = 0;
        foreach (Insurance insurance in insuranceList)
        {
            if (insurance?.Items is null)
            {
                continue;
            }

            HashSet<MongoId> removedIds = CollectMatchingAndDescendantIds(insurance.Items, templateId);
            if (removedIds.Count > 0)
            {
                removed += insurance.Items.RemoveAll(item => removedIds.Contains(item.Id));
            }
        }

        return removed;
    }

    private static int ScrubBtrDeliveryList(List<BtrDelivery>? btrList, MongoId templateId)
    {
        if (btrList is null)
        {
            return 0;
        }

        int removed = 0;
        foreach (BtrDelivery delivery in btrList)
        {
            if (delivery?.Items is null)
            {
                continue;
            }

            HashSet<MongoId> removedIds = CollectMatchingAndDescendantIds(delivery.Items, templateId);
            if (removedIds.Count > 0)
            {
                removed += delivery.Items.RemoveAll(item => removedIds.Contains(item.Id));
            }
        }

        return removed;
    }

    private static int ScrubHideoutProductions(Hideout? hideout, MongoId templateId, MongoId recipeId)
    {
        if (hideout?.Production is null)
        {
            return 0;
        }

        List<MongoId> keysToRemove = [];

        foreach ((MongoId key, Production? production) in hideout.Production)
        {
            bool matchesRecipe = key == recipeId || production?.RecipeId == recipeId;
            bool matchesProduct = production?.Products?.Any(item => item.Template == templateId) == true;
            bool matchesGiven = production?.GivenItemsInStart?.Any(item => item.Template == templateId) == true;
            bool matchesTools = production?.SptRequiredTools?.Any(item => item.Template == templateId) == true;

            if (matchesRecipe || matchesProduct || matchesGiven || matchesTools)
            {
                keysToRemove.Add(key);
            }
        }

        int removed = 0;
        foreach (MongoId key in keysToRemove)
        {
            if (hideout.Production.Remove(key))
            {
                removed++;
            }
        }

        return removed;
    }

    private static (int RemovedOffers, int RefundableItems) ScrubRagfairOffers(RagfairInfo? ragfairInfo, MongoId templateId)
    {
        if (ragfairInfo?.Offers is null)
        {
            return (0, 0);
        }

        int removedOffers = 0;
        int refundableItems = 0;
        List<RagfairOffer> offersToRemove = [];

        foreach (RagfairOffer offer in ragfairInfo.Offers)
        {
            if (offer is null)
            {
                continue;
            }

            int matchingOwned = offer.Items?.Count(item => item.Template == templateId) ?? 0;
            bool matchingRequirement = offer.Requirements?.Any(req => req.TemplateId == templateId) == true;
            if (matchingOwned > 0 || matchingRequirement)
            {
                removedOffers++;
                refundableItems += matchingOwned;
                offersToRemove.Add(offer);
            }
        }

        foreach (RagfairOffer offer in offersToRemove)
        {
            ragfairInfo.Offers.Remove(offer);
        }

        return (removedOffers, refundableItems);
    }

    private static int ScrubUserBuilds(UserBuilds? userBuilds, MongoId templateId)
    {
        if (userBuilds is null)
        {
            return 0;
        }

        int removed = 0;

        if (userBuilds.EquipmentBuilds is not null)
        {
            foreach (EquipmentBuild build in userBuilds.EquipmentBuilds)
            {
                if (build?.Items is null)
                {
                    continue;
                }

                HashSet<MongoId> removedIds = CollectMatchingAndDescendantIds(build.Items, templateId);
                if (removedIds.Count > 0)
                {
                    removed += build.Items.RemoveAll(item => removedIds.Contains(item.Id));
                }
            }
        }

        if (userBuilds.WeaponBuilds is not null)
        {
            foreach (WeaponBuild build in userBuilds.WeaponBuilds)
            {
                if (build?.Items is null)
                {
                    continue;
                }

                HashSet<MongoId> removedIds = CollectMatchingAndDescendantIds(build.Items, templateId);
                if (removedIds.Count > 0)
                {
                    removed += build.Items.RemoveAll(item => removedIds.Contains(item.Id));
                }
            }
        }

        return removed;
    }

    private static int ScrubWishlist(PmcData? character, MongoId templateId)
    {
        if (character?.WishList is null)
        {
            return 0;
        }

        return character.WishList.Remove(templateId) ? 1 : 0;
    }

    private static int ScrubEncyclopedia(PmcData? character, MongoId templateId)
    {
        if (character?.Encyclopedia is null)
        {
            return 0;
        }

        return character.Encyclopedia.Remove(templateId) ? 1 : 0;
    }

    private static int CountCharacterReferences(PmcData? character, MongoId templateId, MongoId recipeId)
    {
        if (character is null)
        {
            return 0;
        }

        int count = 0;

        if (character.Inventory?.Items is not null)
        {
            count += character.Inventory.Items.Count(item => item.Template == templateId);
        }

        if (character.Hideout?.Production is not null)
        {
            foreach ((MongoId key, Production? production) in character.Hideout.Production)
            {
                if (key == recipeId
                    || production?.RecipeId == recipeId
                    || production?.Products?.Any(item => item.Template == templateId) == true
                    || production?.GivenItemsInStart?.Any(item => item.Template == templateId) == true
                    || production?.SptRequiredTools?.Any(item => item.Template == templateId) == true)
                {
                    count++;
                }
            }
        }

        if (character.RagfairInfo?.Offers is not null)
        {
            foreach (RagfairOffer offer in character.RagfairInfo.Offers)
            {
                if (offer?.Items is not null)
                {
                    count += offer.Items.Count(item => item.Template == templateId);
                }

                if (offer?.Requirements is not null)
                {
                    count += offer.Requirements.Count(req => req.TemplateId == templateId);
                }
            }
        }

        if (character.WishList is not null && character.WishList.ContainsKey(templateId))
        {
            count++;
        }

        if (character.Encyclopedia is not null && character.Encyclopedia.ContainsKey(templateId))
        {
            count++;
        }

        return count;
    }

    private static HashSet<MongoId> CollectMatchingAndDescendantIds(List<Item> items, MongoId templateId)
    {
        HashSet<MongoId> removedIds = [];
        foreach (Item item in items)
        {
            if (item.Template == templateId)
            {
                removedIds.Add(item.Id);
            }
        }

        if (removedIds.Count == 0)
        {
            return removedIds;
        }

        bool added;
        do
        {
            added = false;
            foreach (Item item in items)
            {
                if (!string.IsNullOrWhiteSpace(item.ParentId)
                    && MongoId.IsValidMongoId(item.ParentId)
                    && removedIds.Contains(new MongoId(item.ParentId))
                    && removedIds.Add(item.Id))
                {
                    added = true;
                }
            }
        }
        while (added);

        return removedIds;
    }
}

/// <summary>
/// Runs after <see cref="OnLoadOrder.SaveCallbacks"/> loads all profiles so <c>safeUninstallMode</c>
/// can actively scrub every profile reference, optionally refund Handbook value in roubles, and persist clean saves.
/// </summary>
[Injectable(TypePriority = OnLoadOrder.SaveCallbacks + 10)]
public sealed class VitalStimSafeUninstallHook(
    VitalStimConfigState configState,
    SaveServer saveServer,
    MailSendService mailSendService,
    ISptLogger<VitalStimSafeUninstallHook> logger) : IOnLoad
{
    public async Task OnLoadAsync(CancellationToken cancellationToken)
    {
        try
        {
            VitalStimConfig config = configState.Current;
            if (!config.SafeUninstallMode)
            {
                return;
            }

            MongoId templateId = new(VitalStimConstants.VitalStimTemplateId);
            MongoId recipeId = new(VitalStimConstants.MedstationRecipeId);
            Dictionary<MongoId, SptProfile> profiles = saveServer.GetProfiles();

            int totalProfiles = profiles.Count;
            int modifiedProfiles = 0;
            int totalChanges = 0;
            long totalRefundedRoubles = 0;

            foreach ((MongoId sessionId, SptProfile profile) in profiles)
            {
                ProfileScrubReport report = VitalStimSafeUninstallService.ScrubProfile(profile, templateId, recipeId);
                if (report.TotalChanges == 0)
                {
                    continue;
                }

                modifiedProfiles++;
                totalChanges += report.TotalChanges;

                if (config.SafeUninstallRefundRoubles && report.RefundableItemCount > 0)
                {
                    List<Item> refundStacks = VitalStimSafeUninstallService.BuildRefundRoubleItems(
                        report.RefundableItemCount,
                        config.HandbookPriceRoubles);
                    if (refundStacks.Count > 0)
                    {
                        long refundAmount = (long)Math.Round(report.RefundableItemCount * config.HandbookPriceRoubles);
                        totalRefundedRoubles += refundAmount;

                        mailSendService.SendSystemMessageToPlayer(
                            sessionId,
                            $"Vital Stim SafeUninstallMode removed {report.RefundableItemCount} injector(s) and refunded {refundAmount:N0} RUB.",
                            refundStacks);
                    }
                }

                await saveServer.SaveProfileAsync(sessionId, cancellationToken).ConfigureAwait(false);
            }

            int remainingReferences = profiles.Values.Sum(profile =>
                VitalStimSafeUninstallService.CountRemainingReferences(profile, templateId, recipeId));

            if (remainingReferences == 0)
            {
                logger.Success(
                    $"[{VitalStimConstants.ModName}] SafeUninstallMode complete: scrubbed {totalChanges} references across "
                    + $"{modifiedProfiles}/{totalProfiles} profiles (refunded {totalRefundedRoubles:N0} RUB) — "
                    + $"0 references remaining across {totalProfiles} profiles — safe to delete mod.");
            }
            else
            {
                logger.Warning(
                    $"[{VitalStimConstants.ModName}] SafeUninstallMode finished with {remainingReferences} remaining references across "
                    + $"{totalProfiles} profiles; inspect profiles before deleting mod.");
            }
        }
        catch (Exception ex)
        {
            logger.Error($"[{VitalStimConstants.ModName}] SafeUninstallMode failed: {ex}");
        }
    }
}
