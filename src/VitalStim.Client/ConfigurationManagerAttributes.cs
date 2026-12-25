using BepInEx.Configuration;

namespace VitalStim.Client;

/// <summary>
/// Attribute tag inspected via reflection (type name and public fields) by BepInEx ConfigurationManager.
/// </summary>
internal sealed class ConfigurationManagerAttributes
{
    public bool? IsAdvanced;
    public int? Order;
}
