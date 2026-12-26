using System;
using BepInEx.Configuration;
using VitalStim.Client.Core;

namespace VitalStim.Client;

internal sealed class VitalStimClientConfig
{
    private const string GeneralSection = "General";
    private const string DiagnosticsSection = "Diagnostics";

    public ConfigEntry<bool> AllowWalkingWhileInjecting { get; }
    public ConfigEntry<bool> VerboseDiagnosticLogging { get; }

    public VitalStimClientConfig(
        ConfigFile config,
        Action<ConfigEntryBase> drawPlayerLimbBleedBlackButtons)
    {
        AllowWalkingWhileInjecting = config.Bind(
            GeneralSection,
            "Allow Walking While Injecting",
            SurgicalStimWalkPolicy.DefaultAllowWalkingWhileInjecting,
            new ConfigDescription(
                "Allow walking (sprint, jump, and prone remain blocked) while injecting surgical stimulators such as Vital Stim (SURG). Standard surgery kits (CMS, Surv12) and leg-fracture splints remain stationary.",
                null,
                new ConfigurationManagerAttributes { Order = 20 }));

        VerboseDiagnosticLogging = config.Bind(
            DiagnosticsSection,
            "Verbose Diagnostic Logging",
            false,
            new ConfigDescription(
                "Log surgical stimulator movement-lock suppression and targeting decisions to BepInEx LogOutput.log. Keep disabled during normal play.",
                null,
                new ConfigurationManagerAttributes
                {
                    IsAdvanced = true,
                    Order = 20,
                }));

        config.Bind(
            DiagnosticsSection,
            "Bleed-Black Player Limb",
            string.Empty,
            new ConfigDescription(
                "In-raid self-test only: bleed-black player Stomach, RightLeg, or LeftArm via vanilla DestroyBodyPart(..., LightBleeding).",
                null,
                new ConfigurationManagerAttributes
                {
                    IsAdvanced = true,
                    HideDefaultButton = true,
                    Order = 10,
                    CustomDrawer = drawPlayerLimbBleedBlackButtons,
                }));
    }
}
