namespace VitalStim.Server;

public static class VitalStimConstants
{
    public const string ModGuid = "com.terribleturtle.vitalstim";
    public const string ModName = "VitalStim";
    public const string ModAuthor = "TerribleTurtle";
    public const string ModLicense = "MIT";
    public const string ModUrl = "https://github.com/TerribleTurtle/vital-stim";

#if SPT41
    public const string ModVersion = "1.0.0";
    public const string SptVersionRange = "~4.1.0";
#else
    public const string ModVersion = "2.0.0";
    public const string SptVersionRange = "~5.0.0";
#endif

    // Deterministic mod-owned 24-hex MongoIds ("694e" + hex("vitalstim") + suffix).
    public const string VitalStimTemplateId = "694e766974616c7374696d01";
    public const string TherapistAssortItemId = "694e766974616c7374696d02";
    public const string MedstationRecipeId = "694e766974616c7374696d03";

    // Verified vanilla SPT 5.0 / 4.1 IDs.
    // Donor: SJ12 TGLabs combat stimulant injector (non-Samples, clean loot/container prefabs, empty effects_damage).
    public const string DonorStimTemplateId = "637b612fb7afa97bfc3d7005";
    public const string StimulatorParentId = "5448f3a64bdc2d60728b456a";
    public const string HandbookInjectorsParentId = "5b47574386f77428ca22b33a";
    public const string TherapistTraderId = "54cb57776803fa99248b456e";
    public const string RoublesTemplateId = "5449016a4bdc2d6f028b456f";

    // Verified vanilla balance anchors & non-durability-cheesable Medstation craft reagents.
    public const string PropitalTemplateId = "5c0e530286f7747fa1419862";
    public const string CmsTemplateId = "5d02778e86f774203e7dedbe";
    public const string MorphineTemplateId = "544fb3f34bdc2d03748b456a";
    public const string PileOfMedsTemplateId = "5d1b3a5d86f774252167ba22";
    public const string DisposableSyringeTemplateId = "5d1b3f2d86f774253763b735";

    // Verified vanilla medical static containers (Medcase / Medbag SMU06 / Medical Supply Crate).
    public const string MedBoxContainerId = "5909d4c186f7746ad34e805a";
    public const string MedBagContainerId = "5909d24f86f77466f56e6855";
    public const string MedCrateContainerId = "5d6fe50986f77449d97f7463";

    public const int RoublesMaxStack = 500_000;

    public const string InternalItemName = "item_stimulator_vital_stim";
    public const string BuffKey = "Buffs_VitalStim";
    public const string ConfigFileName = "config.json";
    public const string SicConfigId = "vital-stim";
    public const string SicDisplayName = "Vital Stim";

    public static readonly IReadOnlySet<string> ValidBackgroundColors = new HashSet<string>(StringComparer.Ordinal)
    {
        "black",
        "blue",
        "default",
        "green",
        "grey",
        "orange",
        "red",
        "violet",
        "yellow",
    };

    public static readonly IReadOnlySet<string> MedicalContainerIds = new HashSet<string>(StringComparer.Ordinal)
    {
        MedBoxContainerId,
        MedBagContainerId,
        MedCrateContainerId,
    };

    /// <summary>
    /// Ordered weight-anchor fallback inside medical static containers:
    /// Propital (SPT 4.1 Medbag/Crate) -> CMS (SPT 5.0 Medbag/Medcase/Crate) -> Morphine (SPT 4.1 MedBox).
    /// </summary>
    public static readonly IReadOnlyList<string> MedicalContainerAnchorTemplateIds =
    [
        PropitalTemplateId,
        CmsTemplateId,
        MorphineTemplateId,
    ];

    /// <summary>
    /// Non-extractive tutorial and non-raid map keys skipped when attaching loot spawn transformers.
    /// </summary>
    public static readonly IReadOnlySet<string> ExcludedLootLocationKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "sandbox_start",
        "develop",
        "hideout",
        "privatearea",
        "suburbs",
        "terminal_ui",
        "town",
    };
}
