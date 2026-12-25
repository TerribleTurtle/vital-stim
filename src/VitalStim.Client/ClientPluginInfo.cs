namespace VitalStim.Client;

internal static class ClientPluginInfo
{
    public const string Guid = "com.terribleturtle.vitalstim";
    public const string Name = "Vital Stim";

#if SPT41
    public const string Version = "1.0.0";
#else
    public const string Version = "2.0.0";
#endif
}
