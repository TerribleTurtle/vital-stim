using System.Text.Json;

namespace VitalStim.Server;

public sealed record VitalStimConfig
{
    public bool Enabled { get; init; } = true;

    /// <summary>
    /// Item use count / MedKit resource pool. Default 1 for single-shot surgical stim;
    /// set to 0 during Wave 1 spike testing to compare Stimulator-native single-use behavior.
    /// </summary>
    public int MaxHpResource { get; init; } = 1;

    public double UseTimeSeconds { get; init; } = 2.0;

    /// <summary>
    /// Minimum retained max HP percentage after restoring a destroyed limb (vanilla CMS = 25, Surv12 = 60).
    /// Higher numbers retain MORE max HP.
    /// </summary>
    public double HealthPenaltyMin { get; init; } = 15.0;

    /// <summary>
    /// Maximum retained max HP percentage after restoring a destroyed limb (vanilla CMS = 45, Surv12 = 72).
    /// Higher numbers retain MORE max HP.
    /// </summary>
    public double HealthPenaltyMax { get; init; } = 30.0;

    public string BackgroundColor { get; init; } = "violet";

    public bool EnableStimulatorBuffs { get; init; } = true;

    public double RegenHealthRatePerSecond { get; init; } = 1.5;

    public double RegenDurationSeconds { get; init; } = 10.0;

    public double DebuffDelaySeconds { get; init; } = 20.0;

    public double TremorDurationSeconds { get; init; } = 30.0;

    public double EnergyDrainPerSecond { get; init; } = -0.5;

    public double HydrationDrainPerSecond { get; init; } = -0.5;

    public double DrainDurationSeconds { get; init; } = 20.0;

    public double HandbookPriceRoubles { get; init; } = 25000.0;

    public double FleaPriceRoubles { get; init; } = 50000.0;

    public bool AddTherapistOffer { get; init; } = true;

    public double TherapistPriceRoubles { get; init; } = 50000.0;

    public int TherapistLoyaltyLevel { get; init; } = 1;

    public int TherapistBuyLimit { get; init; } = 3;
}

public static class VitalStimConfigLoader
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    public static (VitalStimConfig Config, IReadOnlyList<string> Warnings) LoadFromDirectory(string modDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(modDirectory);

        string configPath = Path.Combine(modDirectory, VitalStimConstants.ConfigFileName);
        if (!File.Exists(configPath))
        {
            return (new VitalStimConfig(), [$"Config file not found at '{configPath}'; using defaults."]);
        }

        string rawJson = File.ReadAllText(configPath);
        return ParseAndValidate(rawJson, configPath);
    }

    public static (VitalStimConfig Config, IReadOnlyList<string> Warnings) ParseAndValidate(
        string rawJson,
        string sourceLabel = VitalStimConstants.ConfigFileName)
    {
        List<string> warnings = [];
        VitalStimConfig? parsed;

        try
        {
            parsed = JsonSerializer.Deserialize<VitalStimConfig>(rawJson, SerializerOptions);
        }
        catch (JsonException ex)
        {
            warnings.Add($"Failed to parse '{sourceLabel}' ({ex.Message}); falling back to defaults.");
            return (new VitalStimConfig(), warnings);
        }

        if (parsed is null)
        {
            warnings.Add($"'{sourceLabel}' deserialized to null; using defaults.");
            return (new VitalStimConfig(), warnings);
        }

        return Sanitize(parsed, warnings);
    }

    public static (VitalStimConfig Config, IReadOnlyList<string> Warnings) Sanitize(
        VitalStimConfig raw,
        List<string>? existingWarnings = null)
    {
        ArgumentNullException.ThrowIfNull(raw);
        List<string> warnings = existingWarnings ?? [];

        int maxHpResource = raw.MaxHpResource;
        if (maxHpResource < 0)
        {
            warnings.Add($"maxHpResource ({maxHpResource}) cannot be negative; clamped to 0.");
            maxHpResource = 0;
        }

        double useTime = raw.UseTimeSeconds;
        if (!double.IsFinite(useTime) || useTime < 0.5)
        {
            warnings.Add($"useTimeSeconds ({useTime}) must be >= 0.5; reset to 2.0.");
            useTime = 2.0;
        }

        double penMin = ClampFinite(raw.HealthPenaltyMin, 1.0, 100.0, 15.0, "healthPenaltyMin", warnings);
        double penMax = ClampFinite(raw.HealthPenaltyMax, 1.0, 100.0, 30.0, "healthPenaltyMax", warnings);
        if (penMin > penMax)
        {
            warnings.Add($"healthPenaltyMin ({penMin}) exceeded healthPenaltyMax ({penMax}); swapped values.");
            (penMin, penMax) = (penMax, penMin);
        }

        string bgColor = string.IsNullOrWhiteSpace(raw.BackgroundColor) ? "violet" : raw.BackgroundColor.Trim().ToLowerInvariant();
        if (!VitalStimConstants.ValidBackgroundColors.Contains(bgColor))
        {
            warnings.Add($"backgroundColor ('{raw.BackgroundColor}') is not a valid vanilla color; reset to 'violet'.");
            bgColor = "violet";
        }

        double regenRate = ClampFinite(raw.RegenHealthRatePerSecond, 0.0, 50.0, 1.5, "regenHealthRatePerSecond", warnings);
        double regenDuration = ClampFinite(raw.RegenDurationSeconds, 0.0, 600.0, 10.0, "regenDurationSeconds", warnings);
        double debuffDelay = ClampFinite(raw.DebuffDelaySeconds, 0.0, 600.0, 20.0, "debuffDelaySeconds", warnings);
        double tremorDuration = ClampFinite(raw.TremorDurationSeconds, 0.0, 600.0, 30.0, "tremorDurationSeconds", warnings);
        double energyDrain = ClampFinite(raw.EnergyDrainPerSecond, -10.0, 10.0, -0.5, "energyDrainPerSecond", warnings);
        double hydrationDrain = ClampFinite(raw.HydrationDrainPerSecond, -10.0, 10.0, -0.5, "hydrationDrainPerSecond", warnings);
        double drainDuration = ClampFinite(raw.DrainDurationSeconds, 0.0, 600.0, 20.0, "drainDurationSeconds", warnings);
        double handbookPrice = ClampFinite(raw.HandbookPriceRoubles, 1.0, 10_000_000.0, 25000.0, "handbookPriceRoubles", warnings);
        double fleaPrice = ClampFinite(raw.FleaPriceRoubles, 1.0, 10_000_000.0, 50000.0, "fleaPriceRoubles", warnings);
        double therapistPrice = ClampFinite(raw.TherapistPriceRoubles, 1.0, 10_000_000.0, 50000.0, "therapistPriceRoubles", warnings);

        int loyaltyLevel = raw.TherapistLoyaltyLevel;
        if (loyaltyLevel is < 1 or > 4)
        {
            int clamped = Math.Clamp(loyaltyLevel, 1, 4);
            warnings.Add($"therapistLoyaltyLevel ({loyaltyLevel}) must be 1..4; clamped to {clamped}.");
            loyaltyLevel = clamped;
        }

        int buyLimit = raw.TherapistBuyLimit;
        if (buyLimit < 0)
        {
            warnings.Add($"therapistBuyLimit ({buyLimit}) cannot be negative; clamped to 0.");
            buyLimit = 0;
        }

        VitalStimConfig sanitized = raw with
        {
            MaxHpResource = maxHpResource,
            UseTimeSeconds = useTime,
            HealthPenaltyMin = penMin,
            HealthPenaltyMax = penMax,
            BackgroundColor = bgColor,
            RegenHealthRatePerSecond = regenRate,
            RegenDurationSeconds = regenDuration,
            DebuffDelaySeconds = debuffDelay,
            TremorDurationSeconds = tremorDuration,
            EnergyDrainPerSecond = energyDrain,
            HydrationDrainPerSecond = hydrationDrain,
            DrainDurationSeconds = drainDuration,
            HandbookPriceRoubles = handbookPrice,
            FleaPriceRoubles = fleaPrice,
            TherapistPriceRoubles = therapistPrice,
            TherapistLoyaltyLevel = loyaltyLevel,
            TherapistBuyLimit = buyLimit,
        };

        return (sanitized, warnings);
    }

    private static double ClampFinite(
        double value,
        double min,
        double max,
        double fallback,
        string fieldName,
        List<string> warnings)
    {
        if (!double.IsFinite(value))
        {
            warnings.Add($"{fieldName} was non-finite; reset to {fallback}.");
            return fallback;
        }

        if (value < min || value > max)
        {
            double clamped = Math.Clamp(value, min, max);
            warnings.Add($"{fieldName} ({value}) out of range [{min}, {max}]; clamped to {clamped}.");
            return clamped;
        }

        return value;
    }
}
