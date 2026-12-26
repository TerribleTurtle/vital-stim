using System.Reflection;
using System.Text.Json;
using SPTarkov.DI.Annotations;

namespace VitalStim.Server;

public sealed record VitalStimConfig
{
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// Item use count / MedKit resource pool. Default 1 for a single-shot surgical stimulant.
    /// </summary>
    public int MaxHpResource { get; set; } = 1;

    public double UseTimeSeconds { get; set; } = 2.0;

    /// <summary>
    /// Minimum retained max HP percentage after restoring a destroyed limb (vanilla CMS = 25, Surv12 = 60).
    /// Higher numbers retain MORE max HP.
    /// </summary>
    public double HealthPenaltyMin { get; set; } = 15.0;

    /// <summary>
    /// Maximum retained max HP percentage after restoring a destroyed limb (vanilla CMS = 45, Surv12 = 72).
    /// Higher numbers retain MORE max HP.
    /// </summary>
    public double HealthPenaltyMax { get; set; } = 30.0;

    public string BackgroundColor { get; set; } = "violet";

    /// <summary>
    /// Immediate Energy delta applied during injection via <c>effects_health</c> (scales linearly on every use).
    /// </summary>
    public double UpfrontEnergyCost { get; set; } = -15.0;

    /// <summary>
    /// Immediate Hydration delta applied during injection via <c>effects_health</c> (scales linearly on every use).
    /// </summary>
    public double UpfrontHydrationCost { get; set; } = -30.0;

    public bool EnableStimulatorBuffs { get; set; } = true;

    public double RegenHealthRatePerSecond { get; set; }

    public double RegenDurationSeconds { get; set; }

    public double DebuffDelaySeconds { get; set; }

    /// <summary>
    /// Painkiller-proof <c>MaxStamina</c> debuff applied to both leg and arm stamina capacity.
    /// </summary>
    public double StaminaCapPenalty { get; set; } = -25.0;

    /// <summary>
    /// Painkiller-proof <c>StaminaRate</c> debuff slowing leg and arm stamina recovery.
    /// </summary>
    public double StaminaRatePenalty { get; set; } = -1.5;

    public double StaminaCrashDurationSeconds { get; set; } = 35.0;

    public double TremorDurationSeconds { get; set; } = 45.0;

    public double EnergyDrainPerSecond { get; set; }

    public double HydrationDrainPerSecond { get; set; }

    public double DrainDurationSeconds { get; set; }

    public double HandbookPriceRoubles { get; set; } = 48000.0;

    public double FleaPriceRoubles { get; set; } = 95000.0;

    /// <summary>
    /// When true, derives the flea market price dynamically from live Propital + CMS prices
    /// multiplied by <see cref="FleaPriceAnchorMultiplier"/> (falling back to <see cref="FleaPriceRoubles"/>).
    /// </summary>
    public bool UseLiveFleaPriceAnchor { get; set; }

    public double FleaPriceAnchorMultiplier { get; set; } = 1.05;

    public bool AddTherapistOffer { get; set; } = true;

    public double TherapistPriceRoubles { get; set; } = 88000.0;

    public int TherapistLoyaltyLevel { get; set; } = 3;

    public int TherapistBuyLimit { get; set; } = 2;

    public bool EnableMedstationCraft { get; set; } = true;

    public int MedstationLevel { get; set; } = 2;

    public double CraftTimeSeconds { get; set; } = 4200.0;

    public int CraftOutputCount { get; set; } = 2;

    public bool EnableLootSpawns { get; set; } = true;

    public double LootSpawnWeightMultiplier { get; set; } = 0.35;

    public bool SafeUninstallMode { get; set; }

    public bool SafeUninstallRefundRoubles { get; set; } = true;

    internal void CopyFrom(VitalStimConfig source)
    {
        ArgumentNullException.ThrowIfNull(source);

        Enabled = source.Enabled;
        MaxHpResource = source.MaxHpResource;
        UseTimeSeconds = source.UseTimeSeconds;
        HealthPenaltyMin = source.HealthPenaltyMin;
        HealthPenaltyMax = source.HealthPenaltyMax;
        BackgroundColor = source.BackgroundColor;
        UpfrontEnergyCost = source.UpfrontEnergyCost;
        UpfrontHydrationCost = source.UpfrontHydrationCost;
        EnableStimulatorBuffs = source.EnableStimulatorBuffs;
        RegenHealthRatePerSecond = source.RegenHealthRatePerSecond;
        RegenDurationSeconds = source.RegenDurationSeconds;
        DebuffDelaySeconds = source.DebuffDelaySeconds;
        StaminaCapPenalty = source.StaminaCapPenalty;
        StaminaRatePenalty = source.StaminaRatePenalty;
        StaminaCrashDurationSeconds = source.StaminaCrashDurationSeconds;
        TremorDurationSeconds = source.TremorDurationSeconds;
        EnergyDrainPerSecond = source.EnergyDrainPerSecond;
        HydrationDrainPerSecond = source.HydrationDrainPerSecond;
        DrainDurationSeconds = source.DrainDurationSeconds;
        HandbookPriceRoubles = source.HandbookPriceRoubles;
        FleaPriceRoubles = source.FleaPriceRoubles;
        UseLiveFleaPriceAnchor = source.UseLiveFleaPriceAnchor;
        FleaPriceAnchorMultiplier = source.FleaPriceAnchorMultiplier;
        AddTherapistOffer = source.AddTherapistOffer;
        TherapistPriceRoubles = source.TherapistPriceRoubles;
        TherapistLoyaltyLevel = source.TherapistLoyaltyLevel;
        TherapistBuyLimit = source.TherapistBuyLimit;
        EnableMedstationCraft = source.EnableMedstationCraft;
        MedstationLevel = source.MedstationLevel;
        CraftTimeSeconds = source.CraftTimeSeconds;
        CraftOutputCount = source.CraftOutputCount;
        EnableLootSpawns = source.EnableLootSpawns;
        LootSpawnWeightMultiplier = source.LootSpawnWeightMultiplier;
        SafeUninstallMode = source.SafeUninstallMode;
        SafeUninstallRefundRoubles = source.SafeUninstallRefundRoubles;
    }
}

[Injectable(InjectionType.Singleton)]
public sealed class VitalStimConfigState
{
    private readonly Lock _syncRoot = new();
    private readonly VitalStimConfig _runtimeConfig = new();
    private VitalStimConfig _current = new();
    private string _configFilePath;

    public VitalStimConfigState()
    {
        string modDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location)
            ?? AppContext.BaseDirectory;
        _configFilePath = Path.Combine(modDir, VitalStimConstants.ConfigFileName);
    }

    /// <summary>
    /// Isolated snapshot for thread-safe runtime readers (e.g., location loot transformers).
    /// </summary>
    public VitalStimConfig Current
    {
        get
        {
            lock (_syncRoot)
            {
                return _current;
            }
        }
    }

    /// <summary>
    /// Persistent mutable instance registered with SPT's SIC <c>ConfigEditorService</c>, which
    /// serializes the pre-captured <c>Registration.RuntimeConfig</c> reference back to the web UI
    /// after invoking <c>ApplyToRuntimeAsync</c>.
    /// </summary>
    public VitalStimConfig RuntimeConfig => _runtimeConfig;

    public string ConfigFilePath
    {
        get
        {
            lock (_syncRoot)
            {
                return _configFilePath;
            }
        }
    }

    public void ConfigurePath(string configFilePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(configFilePath);
        lock (_syncRoot)
        {
            _configFilePath = configFilePath;
        }
    }

    public (VitalStimConfig Config, IReadOnlyList<string> Warnings) Update(VitalStimConfig candidate)
    {
        ArgumentNullException.ThrowIfNull(candidate);
        (VitalStimConfig sanitized, IReadOnlyList<string> warnings) = VitalStimConfigLoader.Sanitize(candidate);
        lock (_syncRoot)
        {
            _current = sanitized;
            _runtimeConfig.CopyFrom(sanitized);
        }

        return (sanitized, warnings);
    }
}

public static class VitalStimConfigLoader
{
    public static readonly JsonSerializerOptions WriteSerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
    };

    private static readonly JsonDocumentOptions DocumentOptions = new()
    {
        CommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    public static (VitalStimConfig Config, IReadOnlyList<string> Warnings) LoadFromFile(string configPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(configPath);

        if (!File.Exists(configPath))
        {
            return (new VitalStimConfig(), [$"Config file not found at '{configPath}'; using defaults."]);
        }

        string rawJson = File.ReadAllText(configPath);
        return ParseAndValidate(rawJson, configPath);
    }

    public static async Task SaveToFileAsync(
        string configPath,
        VitalStimConfig config,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(configPath);
        ArgumentNullException.ThrowIfNull(config);

        string? directory = Path.GetDirectoryName(configPath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        string json = JsonSerializer.Serialize(config, WriteSerializerOptions);
        string tempPath = $"{configPath}.{Guid.NewGuid():N}.tmp";
        try
        {
            await File.WriteAllTextAsync(tempPath, json + Environment.NewLine, cancellationToken).ConfigureAwait(false);
            File.Move(tempPath, configPath, overwrite: true);
        }
        finally
        {
            if (File.Exists(tempPath))
            {
                File.Delete(tempPath);
            }
        }
    }

    /// <summary>
    /// Parses JSON with per-field salvage: an invalid value type on one field resets only that field
    /// to its default and preserves all other valid user settings.
    /// </summary>
    public static (VitalStimConfig Config, IReadOnlyList<string> Warnings) ParseAndValidate(
        string rawJson,
        string sourceLabel = VitalStimConstants.ConfigFileName)
    {
        List<string> warnings = [];
        VitalStimConfig defaults = new();

        JsonDocument doc;
        try
        {
            doc = JsonDocument.Parse(rawJson, DocumentOptions);
        }
        catch (JsonException ex)
        {
            warnings.Add($"Failed to parse '{sourceLabel}' ({ex.Message}); falling back to defaults.");
            return (defaults, warnings);
        }

        using (doc)
        {
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
            {
                warnings.Add($"'{sourceLabel}' root must be a JSON object; falling back to defaults.");
                return (defaults, warnings);
            }

            Dictionary<string, JsonElement> fields = new(StringComparer.OrdinalIgnoreCase);
            foreach (JsonProperty prop in doc.RootElement.EnumerateObject())
            {
                fields[prop.Name] = prop.Value;
            }

            VitalStimConfig parsed = new()
            {
                Enabled = ReadBool(fields, "enabled", defaults.Enabled, warnings),
                MaxHpResource = ReadInt(fields, "maxHpResource", defaults.MaxHpResource, warnings),
                UseTimeSeconds = ReadDouble(fields, "useTimeSeconds", defaults.UseTimeSeconds, warnings),
                HealthPenaltyMin = ReadDouble(fields, "healthPenaltyMin", defaults.HealthPenaltyMin, warnings),
                HealthPenaltyMax = ReadDouble(fields, "healthPenaltyMax", defaults.HealthPenaltyMax, warnings),
                BackgroundColor = ReadString(fields, "backgroundColor", defaults.BackgroundColor, warnings),
                UpfrontEnergyCost = ReadDouble(fields, "upfrontEnergyCost", defaults.UpfrontEnergyCost, warnings),
                UpfrontHydrationCost = ReadDouble(fields, "upfrontHydrationCost", defaults.UpfrontHydrationCost, warnings),
                EnableStimulatorBuffs = ReadBool(fields, "enableStimulatorBuffs", defaults.EnableStimulatorBuffs, warnings),
                RegenHealthRatePerSecond = ReadDouble(fields, "regenHealthRatePerSecond", defaults.RegenHealthRatePerSecond, warnings),
                RegenDurationSeconds = ReadDouble(fields, "regenDurationSeconds", defaults.RegenDurationSeconds, warnings),
                DebuffDelaySeconds = ReadDouble(fields, "debuffDelaySeconds", defaults.DebuffDelaySeconds, warnings),
                StaminaCapPenalty = ReadDouble(fields, "staminaCapPenalty", defaults.StaminaCapPenalty, warnings),
                StaminaRatePenalty = ReadDouble(fields, "staminaRatePenalty", defaults.StaminaRatePenalty, warnings),
                StaminaCrashDurationSeconds = ReadDouble(fields, "staminaCrashDurationSeconds", defaults.StaminaCrashDurationSeconds, warnings),
                TremorDurationSeconds = ReadDouble(fields, "tremorDurationSeconds", defaults.TremorDurationSeconds, warnings),
                EnergyDrainPerSecond = ReadDouble(fields, "energyDrainPerSecond", defaults.EnergyDrainPerSecond, warnings),
                HydrationDrainPerSecond = ReadDouble(fields, "hydrationDrainPerSecond", defaults.HydrationDrainPerSecond, warnings),
                DrainDurationSeconds = ReadDouble(fields, "drainDurationSeconds", defaults.DrainDurationSeconds, warnings),
                HandbookPriceRoubles = ReadDouble(fields, "handbookPriceRoubles", defaults.HandbookPriceRoubles, warnings),
                FleaPriceRoubles = ReadDouble(fields, "fleaPriceRoubles", defaults.FleaPriceRoubles, warnings),
                UseLiveFleaPriceAnchor = ReadBool(fields, "useLiveFleaPriceAnchor", defaults.UseLiveFleaPriceAnchor, warnings),
                FleaPriceAnchorMultiplier = ReadDouble(fields, "fleaPriceAnchorMultiplier", defaults.FleaPriceAnchorMultiplier, warnings),
                AddTherapistOffer = ReadBool(fields, "addTherapistOffer", defaults.AddTherapistOffer, warnings),
                TherapistPriceRoubles = ReadDouble(fields, "therapistPriceRoubles", defaults.TherapistPriceRoubles, warnings),
                TherapistLoyaltyLevel = ReadInt(fields, "therapistLoyaltyLevel", defaults.TherapistLoyaltyLevel, warnings),
                TherapistBuyLimit = ReadInt(fields, "therapistBuyLimit", defaults.TherapistBuyLimit, warnings),
                EnableMedstationCraft = ReadBool(fields, "enableMedstationCraft", defaults.EnableMedstationCraft, warnings),
                MedstationLevel = ReadInt(fields, "medstationLevel", defaults.MedstationLevel, warnings),
                CraftTimeSeconds = ReadDouble(fields, "craftTimeSeconds", defaults.CraftTimeSeconds, warnings),
                CraftOutputCount = ReadInt(fields, "craftOutputCount", defaults.CraftOutputCount, warnings),
                EnableLootSpawns = ReadBool(fields, "enableLootSpawns", defaults.EnableLootSpawns, warnings),
                LootSpawnWeightMultiplier = ReadDouble(fields, "lootSpawnWeightMultiplier", defaults.LootSpawnWeightMultiplier, warnings),
                SafeUninstallMode = ReadBool(fields, "safeUninstallMode", defaults.SafeUninstallMode, warnings),
                SafeUninstallRefundRoubles = ReadBool(fields, "safeUninstallRefundRoubles", defaults.SafeUninstallRefundRoubles, warnings),
            };

            return Sanitize(parsed, warnings);
        }
    }

    public static (VitalStimConfig Config, IReadOnlyList<string> Warnings) Sanitize(
        VitalStimConfig raw,
        List<string>? existingWarnings = null)
    {
        ArgumentNullException.ThrowIfNull(raw);
        VitalStimConfig defaults = new();
        List<string> warnings = existingWarnings ?? [];

        int maxHpResource = ClampInt(raw.MaxHpResource, 0, 100, "maxHpResource", warnings);

        double useTime = raw.UseTimeSeconds;
        if (!double.IsFinite(useTime) || useTime < 0.5 || useTime > 60.0)
        {
            warnings.Add($"useTimeSeconds ({useTime}) must be within [0.5, 60]; reset to {defaults.UseTimeSeconds:0.0}.");
            useTime = defaults.UseTimeSeconds;
        }

        double penMin = ClampFinite(raw.HealthPenaltyMin, 1.0, 100.0, defaults.HealthPenaltyMin, "healthPenaltyMin", warnings);
        double penMax = ClampFinite(raw.HealthPenaltyMax, 1.0, 100.0, defaults.HealthPenaltyMax, "healthPenaltyMax", warnings);
        if (penMin > penMax)
        {
            warnings.Add($"healthPenaltyMin ({penMin}) exceeded healthPenaltyMax ({penMax}); swapped values.");
            (penMin, penMax) = (penMax, penMin);
        }

        string bgColor = string.IsNullOrWhiteSpace(raw.BackgroundColor) ? defaults.BackgroundColor : raw.BackgroundColor.Trim().ToLowerInvariant();
        if (!VitalStimConstants.ValidBackgroundColors.Contains(bgColor))
        {
            warnings.Add($"backgroundColor ('{raw.BackgroundColor}') is not a valid vanilla color; reset to '{defaults.BackgroundColor}'.");
            bgColor = defaults.BackgroundColor;
        }

        double upfrontEnergy = ClampFinite(raw.UpfrontEnergyCost, -100.0, 100.0, defaults.UpfrontEnergyCost, "upfrontEnergyCost", warnings);
        double upfrontHydration = ClampFinite(raw.UpfrontHydrationCost, -100.0, 100.0, defaults.UpfrontHydrationCost, "upfrontHydrationCost", warnings);
        double regenRate = ClampFinite(raw.RegenHealthRatePerSecond, 0.0, 50.0, defaults.RegenHealthRatePerSecond, "regenHealthRatePerSecond", warnings);
        double regenDuration = ClampFinite(raw.RegenDurationSeconds, 0.0, 600.0, defaults.RegenDurationSeconds, "regenDurationSeconds", warnings);
        double debuffDelay = ClampFinite(raw.DebuffDelaySeconds, 0.0, 600.0, defaults.DebuffDelaySeconds, "debuffDelaySeconds", warnings);
        double staminaCapPenalty = ClampFinite(raw.StaminaCapPenalty, -100.0, 100.0, defaults.StaminaCapPenalty, "staminaCapPenalty", warnings);
        double staminaRatePenalty = ClampFinite(raw.StaminaRatePenalty, -10.0, 10.0, defaults.StaminaRatePenalty, "staminaRatePenalty", warnings);
        double staminaCrashDuration = ClampFinite(raw.StaminaCrashDurationSeconds, 0.0, 600.0, defaults.StaminaCrashDurationSeconds, "staminaCrashDurationSeconds", warnings);
        double tremorDuration = ClampFinite(raw.TremorDurationSeconds, 0.0, 600.0, defaults.TremorDurationSeconds, "tremorDurationSeconds", warnings);
        double energyDrain = ClampFinite(raw.EnergyDrainPerSecond, -10.0, 10.0, defaults.EnergyDrainPerSecond, "energyDrainPerSecond", warnings);
        double hydrationDrain = ClampFinite(raw.HydrationDrainPerSecond, -10.0, 10.0, defaults.HydrationDrainPerSecond, "hydrationDrainPerSecond", warnings);
        double drainDuration = ClampFinite(raw.DrainDurationSeconds, 0.0, 600.0, defaults.DrainDurationSeconds, "drainDurationSeconds", warnings);
        double handbookPrice = ClampFinite(raw.HandbookPriceRoubles, 1.0, 10_000_000.0, defaults.HandbookPriceRoubles, "handbookPriceRoubles", warnings);
        double fleaPrice = ClampFinite(raw.FleaPriceRoubles, 1.0, 10_000_000.0, defaults.FleaPriceRoubles, "fleaPriceRoubles", warnings);
        double fleaAnchorMultiplier = ClampFinite(raw.FleaPriceAnchorMultiplier, 0.1, 5.0, defaults.FleaPriceAnchorMultiplier, "fleaPriceAnchorMultiplier", warnings);
        double therapistPrice = ClampFinite(raw.TherapistPriceRoubles, 1.0, 10_000_000.0, defaults.TherapistPriceRoubles, "therapistPriceRoubles", warnings);
        int loyaltyLevel = ClampInt(raw.TherapistLoyaltyLevel, 1, 4, "therapistLoyaltyLevel", warnings);
        int buyLimit = ClampInt(raw.TherapistBuyLimit, 0, 1000, "therapistBuyLimit", warnings);
        int medstationLevel = ClampInt(raw.MedstationLevel, 1, 3, "medstationLevel", warnings);
        double craftTime = ClampFinite(raw.CraftTimeSeconds, 60.0, 86400.0, defaults.CraftTimeSeconds, "craftTimeSeconds", warnings);
        int craftOutputCount = ClampInt(raw.CraftOutputCount, 1, 10, "craftOutputCount", warnings);
        double lootWeightMultiplier = ClampFinite(raw.LootSpawnWeightMultiplier, 0.0, 5.0, defaults.LootSpawnWeightMultiplier, "lootSpawnWeightMultiplier", warnings);

        VitalStimConfig sanitized = raw with
        {
            MaxHpResource = maxHpResource,
            UseTimeSeconds = useTime,
            HealthPenaltyMin = penMin,
            HealthPenaltyMax = penMax,
            BackgroundColor = bgColor,
            UpfrontEnergyCost = upfrontEnergy,
            UpfrontHydrationCost = upfrontHydration,
            RegenHealthRatePerSecond = regenRate,
            RegenDurationSeconds = regenDuration,
            DebuffDelaySeconds = debuffDelay,
            StaminaCapPenalty = staminaCapPenalty,
            StaminaRatePenalty = staminaRatePenalty,
            StaminaCrashDurationSeconds = staminaCrashDuration,
            TremorDurationSeconds = tremorDuration,
            EnergyDrainPerSecond = energyDrain,
            HydrationDrainPerSecond = hydrationDrain,
            DrainDurationSeconds = drainDuration,
            HandbookPriceRoubles = handbookPrice,
            FleaPriceRoubles = fleaPrice,
            FleaPriceAnchorMultiplier = fleaAnchorMultiplier,
            TherapistPriceRoubles = therapistPrice,
            TherapistLoyaltyLevel = loyaltyLevel,
            TherapistBuyLimit = buyLimit,
            MedstationLevel = medstationLevel,
            CraftTimeSeconds = craftTime,
            CraftOutputCount = craftOutputCount,
            LootSpawnWeightMultiplier = lootWeightMultiplier,
        };

        return (sanitized, warnings);
    }

    private static bool ReadBool(
        Dictionary<string, JsonElement> fields,
        string name,
        bool fallback,
        List<string> warnings)
    {
        if (!fields.TryGetValue(name, out JsonElement element))
        {
            return fallback;
        }

        if (element.ValueKind is JsonValueKind.True or JsonValueKind.False)
        {
            return element.GetBoolean();
        }

        warnings.Add($"Field '{name}' expected boolean (got {element.ValueKind}); reset to {fallback}.");
        return fallback;
    }

    private static int ReadInt(
        Dictionary<string, JsonElement> fields,
        string name,
        int fallback,
        List<string> warnings)
    {
        if (!fields.TryGetValue(name, out JsonElement element))
        {
            return fallback;
        }

        if (element.ValueKind == JsonValueKind.Number && element.TryGetInt32(out int value))
        {
            return value;
        }

        warnings.Add($"Field '{name}' expected integer (got {element.ValueKind}); reset to {fallback}.");
        return fallback;
    }

    private static double ReadDouble(
        Dictionary<string, JsonElement> fields,
        string name,
        double fallback,
        List<string> warnings)
    {
        if (!fields.TryGetValue(name, out JsonElement element))
        {
            return fallback;
        }

        if (element.ValueKind == JsonValueKind.Number && element.TryGetDouble(out double value))
        {
            return value;
        }

        warnings.Add($"Field '{name}' expected number (got {element.ValueKind}); reset to {fallback}.");
        return fallback;
    }

    private static string ReadString(
        Dictionary<string, JsonElement> fields,
        string name,
        string fallback,
        List<string> warnings)
    {
        if (!fields.TryGetValue(name, out JsonElement element))
        {
            return fallback;
        }

        if (element.ValueKind == JsonValueKind.String)
        {
            return element.GetString() ?? fallback;
        }

        warnings.Add($"Field '{name}' expected string (got {element.ValueKind}); reset to '{fallback}'.");
        return fallback;
    }

    private static int ClampInt(
        int value,
        int min,
        int max,
        string fieldName,
        List<string> warnings)
    {
        if (value < min || value > max)
        {
            int clamped = Math.Clamp(value, min, max);
            warnings.Add($"{fieldName} ({value}) out of range [{min}, {max}]; clamped to {clamped}.");
            return clamped;
        }

        return value;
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
