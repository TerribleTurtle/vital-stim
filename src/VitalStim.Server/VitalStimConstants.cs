namespace VitalStim.Server;

public static class VitalStimConstants
{
    public const string ModGuid = "com.terribleturtle.vitalstim";
    public const string ModName = "VitalStim";
    public const string ModAuthor = "TerribleTurtle";
    public const string ModVersion = "0.1.0";
    public const string SptVersionRange = "~5.0.0";
    public const string ModLicense = "MIT";

    // Deterministic mod-owned 24-hex MongoIds ("694e" + hex("vitalstim") + suffix).
    public const string VitalStimTemplateId = "694e766974616c7374696d01";
    public const string TherapistAssortItemId = "694e766974616c7374696d02";

    // Verified vanilla SPT 5.0 / 4.1 IDs.
    // Donor: SJ12 TGLabs combat stimulant injector (non-Samples, clean loot/container prefabs, empty effects_damage).
    public const string DonorStimTemplateId = "637b612fb7afa97bfc3d7005";
    public const string StimulatorParentId = "5448f3a64bdc2d60728b456a";
    public const string HandbookInjectorsParentId = "5b47574386f77428ca22b33a";
    public const string TherapistTraderId = "54cb57776803fa99248b456e";
    public const string RoublesTemplateId = "5449016a4bdc2d6f028b456f";

    public const string InternalItemName = "item_stimulator_vital_stim";
    public const string BuffKey = "Buffs_VitalStim";
    public const string ConfigFileName = "config.json";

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
}
