#Requires -Version 7.0
<#
.SYNOPSIS
    Bumps versions, validates, builds, tests, packages, and optionally publishes Vital Stim releases for SPT 5.0.x or SPT 4.1.x.
.DESCRIPTION
    Supports version bumping (-BumpVersion), local Forge-compliant deterministic packaging (-PackageOnly),
    and verified GitHub Release publishing:
    1. Selects target track via -Target (Spt50 default -> 2.x.x / ~5.0.0, or Spt41 -> 1.x.x / ~4.1.0).
    2. Validates config.json UTF-8 JSON syntax and required fields.
    3. Verifies bare SemVer, Forge Mod::GUID_REGEX, Directory.Build.props, VitalStimConstants.cs, VitalStimPlugin.cs,
       ClientPluginInfo.cs, README.md, CHANGELOG.md, and .github/ISSUE_TEMPLATE/bug_report.yml version parity.
    4. Runs Release unit tests (unless -SkipTests or -ZipPath is passed) and performs clean Release builds of both
       VitalStim.Server and the optional VitalStim.Client plugin.
    5. Verifies compiled PE metadata and track-specific assembly references for VitalStim.dll (server-only, zero client
       refs), VitalStim.Client.Core.dll, and VitalStim.Client.dll, enforcing the exact 6-file staging allowlist
       (rejecting .pdb, .deps.json, .cs, and .bundle files).
    6. Produces and re-verifies an ordinally sorted deterministic POSIX-path VitalStim-<Version>.zip archive containing
       SPT_Runtime/user/mods/VitalStim/ and optional BepInEx/plugins/VitalStim/.
    7. When not -PackageOnly, verifies clean git state on origin/main and publishes/updates the GitHub Release via gh CLI.
#>
param(
    [ValidateSet("Spt50", "Spt41")]
    [string]$Target = "Spt50",
    [switch]$PackageOnly,
    [switch]$SkipTests,
    [switch]$Overwrite,
    [string]$TagName,
    [string]$BumpVersion,
    [string]$ZipPath,
    [string]$OutputDir
)

$ErrorActionPreference = "Stop"

$repoRoot = $PSScriptRoot
if ([string]::IsNullOrWhiteSpace($repoRoot)) {
    $repoRoot = (Get-Location).ProviderPath
}

$isSpt41 = ($Target -eq "Spt41")
$expectedSptRange = if ($isSpt41) { "~4.1.0" } else { "~5.0.0" }
$expectedSptMajor = if ($isSpt41) { 4 } else { 5 }

$propsPath = [System.IO.Path]::Combine($repoRoot, "Directory.Build.props")
$slnPath = [System.IO.Path]::Combine($repoRoot, "VitalStim.slnx")
$csprojPath = [System.IO.Path]::Combine($repoRoot, "src", "VitalStim.Server", "VitalStim.Server.csproj")
$clientCsprojPath = [System.IO.Path]::Combine($repoRoot, "src", "VitalStim.Client", "VitalStim.Client.csproj")
$clientPluginInfoPath = [System.IO.Path]::Combine($repoRoot, "src", "VitalStim.Client", "ClientPluginInfo.cs")
$clientPluginSpt50Path = [System.IO.Path]::Combine($repoRoot, "src", "VitalStim.Client", "VitalStimClientPlugin.Spt50.cs")
$clientPluginSpt41Path = [System.IO.Path]::Combine($repoRoot, "src", "VitalStim.Client", "VitalStimClientPlugin.Spt41.cs")
$testCsprojPath = [System.IO.Path]::Combine($repoRoot, "tests", "VitalStim.Tests", "VitalStim.Tests.csproj")
$constantsPath = [System.IO.Path]::Combine($repoRoot, "src", "VitalStim.Server", "VitalStimConstants.cs")
$pluginPath = [System.IO.Path]::Combine($repoRoot, "src", "VitalStim.Server", "VitalStimPlugin.cs")
$configPath = [System.IO.Path]::Combine($repoRoot, "config.json")
$licensePath = [System.IO.Path]::Combine($repoRoot, "LICENSE")
$readmePath = [System.IO.Path]::Combine($repoRoot, "README.md")
$changelogPath = [System.IO.Path]::Combine($repoRoot, "CHANGELOG.md")
$bugReportTemplatePath = [System.IO.Path]::Combine($repoRoot, ".github", "ISSUE_TEMPLATE", "bug_report.yml")
$distRootPath = [System.IO.Path]::Combine($repoRoot, "dist", $Target)
$distModPath = [System.IO.Path]::Combine($distRootPath, "SPT_Runtime", "user", "mods", "VitalStim")
$distClientPath = [System.IO.Path]::Combine($distRootPath, "BepInEx", "plugins", "VitalStim")

$semverPattern = '^(\d+\.\d+\.\d+)$'
$forgeGuidPattern = '^[a-z0-9-]+(\.[a-z0-9-]+)*$'
$utf8NoBom = [System.Text.UTF8Encoding]::new($false)

foreach ($requiredPath in @(
    $propsPath, $slnPath, $csprojPath, $clientCsprojPath, $clientPluginInfoPath,
    $clientPluginSpt50Path, $clientPluginSpt41Path, $testCsprojPath, $constantsPath,
    $pluginPath, $configPath, $licensePath, $readmePath, $changelogPath, $bugReportTemplatePath
)) {
    if (-not (Test-Path -LiteralPath $requiredPath -PathType Leaf)) {
        throw "Required file not found: '$requiredPath'"
    }
}

function Get-TrackVersionFromProps {
    param(
        [Parameter(Mandatory = $true)][xml]$PropsXml,
        [Parameter(Mandatory = $true)][string]$TrackTarget
    )

    foreach ($pg in @($PropsXml.Project.PropertyGroup)) {
        $cond = if ($null -ne $pg.Attributes["Condition"]) { $pg.Attributes["Condition"].Value } else { "" }
        if ($cond -match [regex]::Escape("'`$(SptTarget)' == '$TrackTarget'") -and -not [string]::IsNullOrWhiteSpace($pg.VitalStimTrackVersion)) {
            return $pg.VitalStimTrackVersion.Trim()
        }
    }

    throw "Could not find <VitalStimTrackVersion> for SptTarget '$TrackTarget' in '$propsPath'."
}

function Get-TrackPreprocessorBlock {
    param(
        [Parameter(Mandatory = $true)][string]$SourceText,
        [Parameter(Mandatory = $true)][bool]$ForSpt41,
        [Parameter(Mandatory = $true)][string]$SourcePath
    )

    $ifBlock = [regex]::Match($SourceText, '(?s)#if\s+SPT41\b(?<spt41>.*?)#else\b(?<spt50>.*?)#endif\b')
    if (-not $ifBlock.Success) {
        throw "Could not locate '#if SPT41 ... #else ... #endif' version block in '$SourcePath'."
    }

    return $(if ($ForSpt41) { $ifBlock.Groups["spt41"].Value } else { $ifBlock.Groups["spt50"].Value })
}

if (-not [string]::IsNullOrWhiteSpace($BumpVersion)) {
    if ($Overwrite -or $PackageOnly -or $SkipTests -or -not [string]::IsNullOrWhiteSpace($TagName) -or -not [string]::IsNullOrWhiteSpace($ZipPath) -or -not [string]::IsNullOrWhiteSpace($OutputDir)) {
        throw "-BumpVersion cannot be combined with -Overwrite, -PackageOnly, -SkipTests, -TagName, -ZipPath, or -OutputDir."
    }

    $newVersion = $BumpVersion.Trim()
    if ($newVersion.StartsWith("v", [System.StringComparison]::OrdinalIgnoreCase)) {
        throw "Pass bare SemVer to -BumpVersion without a leading 'v' (e.g. '2.0.1', not '$newVersion')."
    }
    if ($newVersion -notmatch $semverPattern) {
        throw "Invalid bare SemVer '$newVersion' for -BumpVersion (Forge requires X.Y.Z without hyphen prereleases)."
    }

    [xml]$existingPropsXml = [System.IO.File]::ReadAllText($propsPath, [System.Text.Encoding]::UTF8)
    $oldTrackVersion = Get-TrackVersionFromProps -PropsXml $existingPropsXml -TrackTarget $Target

    $existingChangelog = [System.IO.File]::ReadAllText($changelogPath, [System.Text.Encoding]::UTF8)
    $escapedNewVer = [regex]::Escape($newVersion)
    if ($existingChangelog -match "(?m)^## \[$escapedNewVer\](?:\s|$)") {
        throw "CHANGELOG.md already contains a section for '## [$newVersion]'."
    }

    Write-Host "Bumping Vital Stim ($Target) from $oldTrackVersion to $newVersion..."

    # 1. Directory.Build.props (<VitalStimTrackVersion> for selected track)
    $propsRaw = [System.IO.File]::ReadAllText($propsPath, [System.Text.Encoding]::UTF8)
    $escapedCond = [regex]::Escape("Condition=""'`$(SptTarget)' == '$Target'""")
    $propsPattern = "(?s)($escapedCond[^>]*>(?:(?!</PropertyGroup>).)*?<VitalStimTrackVersion>)[^<]+(</VitalStimTrackVersion>)"
    if ($propsRaw -notmatch $propsPattern) {
        throw "Could not match <VitalStimTrackVersion> block for '$Target' in '$propsPath'."
    }
    $propsUpdated = [regex]::Replace($propsRaw, $propsPattern, "`${1}$newVersion`${2}", 1)
    [System.IO.File]::WriteAllText($propsPath, $propsUpdated, $utf8NoBom)

    # 2. VitalStimConstants.cs (#if SPT41 or #else ModVersion)
    $constantsRaw = [System.IO.File]::ReadAllText($constantsPath, [System.Text.Encoding]::UTF8)
    $constPattern = if ($isSpt41) {
        '(?s)(#if\s+SPT41\b.*?public const string ModVersion\s*=\s*")[^"]+(";.*?#else\b)'
    } else {
        '(?s)(#else\b.*?public const string ModVersion\s*=\s*")[^"]+(";.*?#endif\b)'
    }
    if ($constantsRaw -notmatch $constPattern) {
        throw "Could not match ModVersion constant for '$Target' in '$constantsPath'."
    }
    $constantsUpdated = [regex]::Replace($constantsRaw, $constPattern, "`${1}$newVersion`${2}", 1)
    [System.IO.File]::WriteAllText($constantsPath, $constantsUpdated, $utf8NoBom)

    # 3. ClientPluginInfo.cs (#if SPT41 or #else Version)
    $clientInfoRaw = [System.IO.File]::ReadAllText($clientPluginInfoPath, [System.Text.Encoding]::UTF8)
    $clientInfoPattern = if ($isSpt41) {
        '(?s)(#if\s+SPT41\b.*?public const string Version\s*=\s*")[^"]+(";.*?#else\b)'
    } else {
        '(?s)(#else\b.*?public const string Version\s*=\s*")[^"]+(";.*?#endif\b)'
    }
    if ($clientInfoRaw -notmatch $clientInfoPattern) {
        throw "Could not match Version constant for '$Target' in '$clientPluginInfoPath'."
    }
    $clientInfoUpdated = [regex]::Replace($clientInfoRaw, $clientInfoPattern, "`${1}$newVersion`${2}", 1)
    [System.IO.File]::WriteAllText($clientPluginInfoPath, $clientInfoUpdated, $utf8NoBom)

    # 4. README.md track archive references (+ Ready banner on Spt50)
    $readmeRaw = [System.IO.File]::ReadAllText($readmePath, [System.Text.Encoding]::UTF8)
    $escapedOldZip = [regex]::Escape("VitalStim-$oldTrackVersion.zip")
    if ($readmeRaw -notmatch $escapedOldZip) {
        throw "README.md does not contain expected old archive reference 'VitalStim-$oldTrackVersion.zip'."
    }
    $readmeUpdated = [regex]::Replace($readmeRaw, $escapedOldZip, "VitalStim-$newVersion.zip")
    if (-not $isSpt41) {
        $readmeUpdated = [regex]::Replace($readmeUpdated, '\[VitalStim\] Ready v\d+\.\d+\.\d+', "[VitalStim] Ready v$newVersion")
        $bugRaw = [System.IO.File]::ReadAllText($bugReportTemplatePath, [System.Text.Encoding]::UTF8)
        $bugPattern = '(?ms)(^\s*id:\s*mod-version\s*\r?\n(?:(?!^\s*-\s*type:).)*?^\s*placeholder:\s*")[^"]+(")'
        if ($bugRaw -notmatch $bugPattern) {
            throw "Could not match mod-version placeholder in '$bugReportTemplatePath'."
        }
        $bugUpdated = [regex]::Replace($bugRaw, $bugPattern, "`${1}$newVersion`${2}", 1)
        [System.IO.File]::WriteAllText($bugReportTemplatePath, $bugUpdated, $utf8NoBom)
    }
    [System.IO.File]::WriteAllText($readmePath, $readmeUpdated, $utf8NoBom)

    # 5. CHANGELOG.md prepend new isolated section
    $firstHeadingMatch = [regex]::Match($existingChangelog, '(?m)^## \[')
    if (-not $firstHeadingMatch.Success) {
        throw "Could not find an existing '## [...]' release heading in '$changelogPath'."
    }
    $sptLineLabel = if ($isSpt41) { "4.1.x" } else { "5.0.x" }
    $newSection = @(
        "## [$newVersion]"
        ""
        "> SPT ``$sptLineLabel`` (``.NET 10``) · Standalone Server + Optional Walking Client Plugin · Mid-Wipe Safe"
        "> Extract ``VitalStim-$newVersion.zip`` into your SPT root folder (the folder containing ``SPT_Runtime/``) so files land in ``SPT_Runtime/user/mods/VitalStim/`` and optional ``BepInEx/plugins/VitalStim/``."
        ""
        "### Changes"
        "<!-- TODO: Replace this line with accurate release notes for $newVersion before packaging -->"
        ""
        ""
    ) -join "`n"
    $updatedChangelog = $existingChangelog.Substring(0, $firstHeadingMatch.Index) + $newSection + $existingChangelog.Substring($firstHeadingMatch.Index)
    [System.IO.File]::WriteAllText($changelogPath, $updatedChangelog, $utf8NoBom)

    Write-Host "Bumped Vital Stim ($Target) to $newVersion. Fill in CHANGELOG.md and run './release.ps1 -Target $Target -PackageOnly'."
    exit 0
}

if (-not [string]::IsNullOrWhiteSpace($ZipPath) -and ($SkipTests -or -not [string]::IsNullOrWhiteSpace($OutputDir))) {
    throw "-ZipPath cannot be combined with -SkipTests or -OutputDir."
}

function Assert-ValidConfigJsonText {
    param(
        [Parameter(Mandatory = $true)][string]$RawJson,
        [Parameter(Mandatory = $true)][string]$SourceLabel
    )

    try {
        $doc = [System.Text.Json.JsonDocument]::Parse($RawJson)
    } catch {
        throw "$SourceLabel is not valid UTF-8 JSON: $($_.Exception.Message)"
    }

    try {
        if ($doc.RootElement.ValueKind -ne [System.Text.Json.JsonValueKind]::Object) {
            throw "$SourceLabel root must be a JSON object."
        }
        $requiredKeys = @(
            "enabled", "maxHpResource", "useTimeSeconds", "healthPenaltyMin", "healthPenaltyMax",
            "backgroundColor", "upfrontEnergyCost", "upfrontHydrationCost", "enableStimulatorBuffs",
            "regenHealthRatePerSecond", "regenDurationSeconds", "debuffDelaySeconds",
            "staminaCapPenalty", "staminaRatePenalty", "staminaCrashDurationSeconds",
            "tremorDurationSeconds", "energyDrainPerSecond", "hydrationDrainPerSecond",
            "drainDurationSeconds", "handbookPriceRoubles", "fleaPriceRoubles", "useLiveFleaPriceAnchor",
            "fleaPriceAnchorMultiplier", "addTherapistOffer", "therapistPriceRoubles", "therapistLoyaltyLevel",
            "therapistBuyLimit", "enableMedstationCraft", "medstationLevel", "craftTimeSeconds",
            "craftOutputCount", "enableLootSpawns", "lootSpawnWeightMultiplier", "safeUninstallMode",
            "safeUninstallRefundRoubles"
        )
        $presentKeys = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::Ordinal)
        foreach ($prop in $doc.RootElement.EnumerateObject()) {
            [void]$presentKeys.Add($prop.Name)
        }
        foreach ($key in $requiredKeys) {
            if (-not $presentKeys.Contains($key)) {
                throw "$SourceLabel is missing required property '$key'."
            }
        }
        if ($presentKeys.Count -ne $requiredKeys.Count) {
            $extra = @($presentKeys | Where-Object { $requiredKeys -notcontains $_ }) -join ", "
            throw "$SourceLabel contains unexpected property/properties: $extra"
        }
    } finally {
        $doc.Dispose()
    }
}

function Assert-ValidAssemblyMetadata {
    param(
        [Parameter(Mandatory = $true)][string]$DllPath,
        [Parameter(Mandatory = $true)][string]$ExpectedAssemblyName,
        [Parameter(Mandatory = $true)][string]$SourceLabel
    )

    $asmName = [System.Reflection.AssemblyName]::GetAssemblyName($DllPath)
    if ($asmName.Name -ne $ExpectedAssemblyName) {
        throw "$SourceLabel AssemblyName '$($asmName.Name)' must equal '$ExpectedAssemblyName'."
    }
    $builtAsmVersion = $asmName.Version
    if ($null -eq $builtAsmVersion -or "$($builtAsmVersion.Major).$($builtAsmVersion.Minor).$($builtAsmVersion.Build)" -ne $version) {
        throw "$SourceLabel AssemblyVersion '$builtAsmVersion' does not match '$Target' track version '$version'."
    }
    $builtFileVer = [System.Diagnostics.FileVersionInfo]::GetVersionInfo($DllPath)
    $builtFileCore = "$($builtFileVer.FileMajorPart).$($builtFileVer.FileMinorPart).$($builtFileVer.FileBuildPart)"
    if ($builtFileCore -ne $version) {
        throw "$SourceLabel FileVersion '$($builtFileVer.FileVersion)' does not match '$Target' track version '$version'."
    }
    $builtProductVer = if ($null -ne $builtFileVer.ProductVersion) { $builtFileVer.ProductVersion.Trim() } else { "" }
    if ($builtProductVer -ne $version -and -not $builtProductVer.StartsWith("$version+", [System.StringComparison]::Ordinal)) {
        throw "$SourceLabel ProductVersion '$builtProductVer' does not match '$Target' track version '$version'."
    }
}

function Get-AssemblyReferenceMap {
    param(
        [Parameter(Mandatory = $true)][string]$DllPath
    )

    $refs = [System.Collections.Generic.Dictionary[string, System.Version]]::new([System.StringComparer]::Ordinal)
    $dllStream = [System.IO.File]::OpenRead($DllPath)
    try {
        $peReader = [System.Reflection.PortableExecutable.PEReader]::new($dllStream)
        try {
            $metaReader = [System.Reflection.Metadata.PEReaderExtensions]::GetMetadataReader($peReader)
            foreach ($refHandle in $metaReader.AssemblyReferences) {
                $asmRef = $metaReader.GetAssemblyReference($refHandle)
                $refName = $metaReader.GetString($asmRef.Name)
                $refs[$refName] = $asmRef.Version
            }
        } finally {
            $peReader.Dispose()
        }
    } finally {
        $dllStream.Dispose()
    }

    return $refs
}

function Assert-ValidVitalStimDll {
    param(
        [Parameter(Mandatory = $true)][string]$DllPath,
        [Parameter(Mandatory = $true)][string]$SourceLabel
    )

    Assert-ValidAssemblyMetadata -DllPath $DllPath -ExpectedAssemblyName "VitalStim" -SourceLabel $SourceLabel

    $refs = Get-AssemblyReferenceMap -DllPath $DllPath
    if (-not $refs.ContainsKey("SPTarkov.Server.Core")) {
        throw "$SourceLabel does not reference SPTarkov.Server.Core."
    }
    $sptCoreVer = $refs["SPTarkov.Server.Core"]
    if ($sptCoreVer.Major -ne $expectedSptMajor) {
        throw "$SourceLabel references SPTarkov.Server.Core v$sptCoreVer, expected major version $expectedSptMajor for target '$Target'."
    }
    foreach ($refName in $refs.Keys) {
        if ($refName -match 'BepInEx|UnityEngine|Il2Cpp|WTT|VitalStim\.Client') {
            throw "Forbidden client or third-party mod assembly reference '$refName' found in $SourceLabel."
        }
    }
}

function Assert-ValidVitalStimClientCoreDll {
    param(
        [Parameter(Mandatory = $true)][string]$DllPath,
        [Parameter(Mandatory = $true)][string]$SourceLabel
    )

    Assert-ValidAssemblyMetadata -DllPath $DllPath -ExpectedAssemblyName "VitalStim.Client.Core" -SourceLabel $SourceLabel

    $refs = Get-AssemblyReferenceMap -DllPath $DllPath
    foreach ($refName in $refs.Keys) {
        if ($refName -match 'BepInEx|UnityEngine|Assembly-CSharp|Il2Cpp|SPTarkov|SPTushonka|WTT') {
            throw "Pure client core assembly $SourceLabel must not reference '$refName'."
        }
    }
}

function Assert-ValidVitalStimClientDll {
    param(
        [Parameter(Mandatory = $true)][string]$DllPath,
        [Parameter(Mandatory = $true)][string]$SourceLabel
    )

    Assert-ValidAssemblyMetadata -DllPath $DllPath -ExpectedAssemblyName "VitalStim.Client" -SourceLabel $SourceLabel

    $refs = Get-AssemblyReferenceMap -DllPath $DllPath
    if (-not $refs.ContainsKey("VitalStim.Client.Core")) {
        throw "$SourceLabel does not reference VitalStim.Client.Core."
    }
    foreach ($refName in $refs.Keys) {
        if ($refName -match 'SPTarkov\.Server|WTT') {
            throw "Forbidden server or third-party mod assembly reference '$refName' found in $SourceLabel."
        }
    }

    if ($isSpt41) {
        if (-not $refs.ContainsKey("BepInEx") -or -not $refs.ContainsKey("spt-reflection")) {
            throw "$SourceLabel (Spt41) must reference Mono 'BepInEx' and 'spt-reflection'."
        }
        if ($refs.ContainsKey("BepInEx.Unity.IL2CPP") -or $refs.ContainsKey("Il2CppInterop.Runtime")) {
            throw "$SourceLabel (Spt41) must not reference SPT 5.0 IL2CPP assemblies."
        }
    } else {
        if (-not $refs.ContainsKey("BepInEx.Unity.IL2CPP") -or -not $refs.ContainsKey("SPTushonka.Reflection")) {
            throw "$SourceLabel (Spt50) must reference IL2CPP 'BepInEx.Unity.IL2CPP' and 'SPTushonka.Reflection'."
        }
        if ($refs.ContainsKey("BepInEx") -or $refs.ContainsKey("spt-reflection")) {
            throw "$SourceLabel (Spt50) must not reference legacy SPT 4.1 Mono assemblies."
        }
    }
}

# 1. Validate config.json syntax and required fields
Write-Host "Validating config.json..."
$configRaw = [System.IO.File]::ReadAllText($configPath, [System.Text.Encoding]::UTF8)
Assert-ValidConfigJsonText -RawJson $configRaw -SourceLabel "config.json"

# 2. Verify cross-file version, GUID, and SPT range parity
[xml]$propsXml = [System.IO.File]::ReadAllText($propsPath, [System.Text.Encoding]::UTF8)
$version = Get-TrackVersionFromProps -PropsXml $propsXml -TrackTarget $Target
$spt50Version = Get-TrackVersionFromProps -PropsXml $propsXml -TrackTarget "Spt50"
if ($version -notmatch $semverPattern) {
    throw "Track version '$version' for '$Target' is not bare SemVer (expected X.Y.Z without hyphen prereleases for Forge compatibility)."
}

$constantsText = [System.IO.File]::ReadAllText($constantsPath, [System.Text.Encoding]::UTF8)
$guidMatch = [regex]::Match($constantsText, 'public const string ModGuid\s*=\s*"([^"]+)";')
if (-not $guidMatch.Success) {
    throw "Could not parse ModGuid in '$constantsPath'."
}
$modGuid = $guidMatch.Groups[1].Value.Trim()
if ($modGuid -notmatch $forgeGuidPattern) {
    throw "ModGuid '$modGuid' does not match Forge Mod::GUID_REGEX ('$forgeGuidPattern')."
}

$trackBlock = Get-TrackPreprocessorBlock -SourceText $constantsText -ForSpt41 $isSpt41 -SourcePath $constantsPath
$constVerMatch = [regex]::Match($trackBlock, 'public const string ModVersion\s*=\s*"([^"]+)";')
$constRangeMatch = [regex]::Match($trackBlock, 'public const string SptVersionRange\s*=\s*"([^"]+)";')
if (-not $constVerMatch.Success -or -not $constRangeMatch.Success) {
    throw "Could not parse ModVersion / SptVersionRange for '$Target' in '$constantsPath'."
}
if ($constVerMatch.Groups[1].Value.Trim() -ne $version) {
    throw "Version mismatch for '$Target': Directory.Build.props is '$version', whereas VitalStimConstants.ModVersion is '$($constVerMatch.Groups[1].Value.Trim())'."
}
if ($constRangeMatch.Groups[1].Value.Trim() -ne $expectedSptRange) {
    throw "SptVersionRange mismatch for '$Target': expected '$expectedSptRange', got '$($constRangeMatch.Groups[1].Value.Trim())'."
}

$clientInfoText = [System.IO.File]::ReadAllText($clientPluginInfoPath, [System.Text.Encoding]::UTF8)
$clientGuidMatch = [regex]::Match($clientInfoText, 'public const string Guid\s*=\s*"([^"]+)";')
if (-not $clientGuidMatch.Success -or $clientGuidMatch.Groups[1].Value.Trim() -ne $modGuid) {
    throw "ClientPluginInfo.Guid in '$clientPluginInfoPath' must match server ModGuid '$modGuid'."
}
$clientTrackBlock = Get-TrackPreprocessorBlock -SourceText $clientInfoText -ForSpt41 $isSpt41 -SourcePath $clientPluginInfoPath
$clientVerMatch = [regex]::Match($clientTrackBlock, 'public const string Version\s*=\s*"([^"]+)";')
if (-not $clientVerMatch.Success -or $clientVerMatch.Groups[1].Value.Trim() -ne $version) {
    throw "Version mismatch for '$Target': ClientPluginInfo.Version must equal '$version'."
}

$activeClientPluginPath = if ($isSpt41) { $clientPluginSpt41Path } else { $clientPluginSpt50Path }
$activeClientPluginText = [System.IO.File]::ReadAllText($activeClientPluginPath, [System.Text.Encoding]::UTF8)
if ($activeClientPluginText -notmatch '\[BepInPlugin\(\s*ClientPluginInfo\.Guid\s*,\s*ClientPluginInfo\.Name\s*,\s*ClientPluginInfo\.Version\s*\)\]') {
    throw "Client plugin entrypoint '$activeClientPluginPath' must declare [BepInPlugin(ClientPluginInfo.Guid, ClientPluginInfo.Name, ClientPluginInfo.Version)]."
}

$pluginText = [System.IO.File]::ReadAllText($pluginPath, [System.Text.Encoding]::UTF8)
if ($pluginText -notmatch 'SemanticVersioning\.Version\s+Version\s*\{[^}]*\}\s*=\s*(?:new\s+SemanticVersioning\.Version|new)\(\s*VitalStimConstants\.ModVersion\s*\)') {
    throw "ModMetadata.Version in '$pluginPath' must initialize directly from 'VitalStimConstants.ModVersion' for Forge static IL scanning."
}
if ($pluginText -notmatch 'SemanticVersioning\.Range\s+SptVersion\s*\{[^}]*\}\s*=\s*(?:new\s+SemanticVersioning\.Range|new)\(\s*VitalStimConstants\.SptVersionRange\s*\)') {
    throw "ModMetadata.SptVersion in '$pluginPath' must initialize directly from 'VitalStimConstants.SptVersionRange'."
}

$releaseTag = if ([string]::IsNullOrWhiteSpace($TagName)) { $version } else { $TagName.Trim() }
$normalizedTag = if ($releaseTag.StartsWith("v", [System.StringComparison]::OrdinalIgnoreCase)) { $releaseTag.Substring(1) } else { $releaseTag }
if ($normalizedTag -ne $version) {
    throw "Release tag '$releaseTag' does not match '$Target' version '$version'."
}

$zipName = "VitalStim-$version.zip"
$readmeText = [System.IO.File]::ReadAllText($readmePath, [System.Text.Encoding]::UTF8)
if (-not $readmeText.Contains($zipName, [System.StringComparison]::Ordinal)) {
    throw "README.md does not reference expected archive '$zipName'."
}
if (-not $readmeText.Contains("[VitalStim] Ready v$spt50Version", [System.StringComparison]::Ordinal)) {
    throw "README.md does not reference expected startup console banner '[VitalStim] Ready v$spt50Version'."
}

if (-not $isSpt41) {
    $bugReportText = [System.IO.File]::ReadAllText($bugReportTemplatePath, [System.Text.Encoding]::UTF8)
    $bugVerMatch = [regex]::Match($bugReportText, '(?ms)^\s*id:\s*mod-version\s*\r?\n(?:(?!^\s*-\s*type:).)*?^\s*placeholder:\s*"([^"]+)"')
    if (-not $bugVerMatch.Success -or $bugVerMatch.Groups[1].Value.Trim() -ne $version) {
        throw "bug_report.yml mod-version placeholder does not match Spt50 version '$version'."
    }
}

$changelogText = [System.IO.File]::ReadAllText($changelogPath, [System.Text.Encoding]::UTF8)
$escapedVer = [regex]::Escape($version)
$changelogHeaderMatches = [regex]::Matches($changelogText, "(?m)^## \[$escapedVer\](?:\s|$)")
if ($changelogHeaderMatches.Count -ne 1) {
    throw "CHANGELOG.md must contain exactly one '## [$version]' section (found $($changelogHeaderMatches.Count))."
}
$sectionStart = $changelogHeaderMatches[0].Index + $changelogHeaderMatches[0].Length
$nextHeaderMatch = [regex]::Match($changelogText.Substring($sectionStart), '(?m)^## \[')
$releaseNotesBody = if ($nextHeaderMatch.Success) {
    $changelogText.Substring($sectionStart, $nextHeaderMatch.Index).Trim()
} else {
    $changelogText.Substring($sectionStart).Trim()
}
if ([string]::IsNullOrWhiteSpace($releaseNotesBody) -or $releaseNotesBody.Contains("<!-- TODO", [System.StringComparison]::OrdinalIgnoreCase)) {
    throw "CHANGELOG.md section '## [$version]' is empty or still contains a TODO placeholder."
}
if (-not $releaseNotesBody.Contains($zipName, [System.StringComparison]::Ordinal)) {
    throw "CHANGELOG.md section '## [$version]' does not reference expected archive '$zipName'."
}

Write-Host "Validated Vital Stim v$version ($Target, SPT $expectedSptRange, GUID: $modGuid)."

if (-not $PackageOnly) {
    Write-Host "Verifying clean git working tree and pushed HEAD against origin/main or tag '$releaseTag'..."
    $dirtyStatus = @(& git @("-C", $repoRoot, "status", "--porcelain"))
    if ($LASTEXITCODE -ne 0) {
        throw "git status failed with exit code $LASTEXITCODE."
    }
    if ($dirtyStatus.Count -gt 0) {
        $preview = ($dirtyStatus | Select-Object -First 10) -join "; "
        throw "Refusing to publish GitHub Release from a dirty working tree: $preview"
    }

    $localHead = (& git @("-C", $repoRoot, "rev-parse", "HEAD")).Trim()
    if ($LASTEXITCODE -ne 0 -or [string]::IsNullOrWhiteSpace($localHead)) {
        throw "Failed to resolve local HEAD commit SHA."
    }

    & git @("-C", $repoRoot, "fetch", "origin", "main", "--quiet")
    if ($LASTEXITCODE -ne 0) {
        throw "git fetch origin main failed with exit code $LASTEXITCODE."
    }
    $originMain = (& git @("-C", $repoRoot, "rev-parse", "FETCH_HEAD")).Trim()
    if ($LASTEXITCODE -ne 0 -or [string]::IsNullOrWhiteSpace($originMain)) {
        throw "Failed to resolve fetched origin/main commit SHA."
    }

    $headMatchesRemote = ($localHead -eq $originMain)
    if (-not $headMatchesRemote) {
        $prevFetchEap = $ErrorActionPreference
        $ErrorActionPreference = "Continue"
        try {
            & git @("-C", $repoRoot, "fetch", "origin", "refs/tags/$releaseTag", "--quiet") *> $null
            $tagFetchExit = $LASTEXITCODE
        } finally {
            $ErrorActionPreference = $prevFetchEap
        }

        if ($tagFetchExit -eq 0) {
            $originTagCommit = (& git @("-C", $repoRoot, "rev-parse", "FETCH_HEAD^{commit}")).Trim()
            if ($LASTEXITCODE -eq 0 -and $originTagCommit -eq $localHead) {
                $prevAncEap = $ErrorActionPreference
                $ErrorActionPreference = "Continue"
                try {
                    & git @("-C", $repoRoot, "merge-base", "--is-ancestor", $localHead, $originMain) *> $null
                    $isOnMainExit = $LASTEXITCODE
                } finally {
                    $ErrorActionPreference = $prevAncEap
                }
                if ($isOnMainExit -ne 0) {
                    throw "Refusing to publish GitHub Release: tag 'refs/tags/$releaseTag' ($localHead) is not an ancestor of origin/main ($originMain)."
                }
                $headMatchesRemote = $true
            }
        }
    }

    if (-not $headMatchesRemote) {
        throw "Refusing to publish GitHub Release: local HEAD ($localHead) does not match origin/main ($originMain) or a pushed tag on origin/main."
    }
}

$expectedEntries = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::Ordinal)
@(
    "BepInEx/plugins/VitalStim/LICENSE",
    "BepInEx/plugins/VitalStim/VitalStim.Client.Core.dll",
    "BepInEx/plugins/VitalStim/VitalStim.Client.dll",
    "SPT_Runtime/user/mods/VitalStim/LICENSE",
    "SPT_Runtime/user/mods/VitalStim/VitalStim.dll",
    "SPT_Runtime/user/mods/VitalStim/config.json"
) | ForEach-Object { [void]$expectedEntries.Add($_) }

Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem, System.Reflection.Metadata

if ([string]::IsNullOrWhiteSpace($ZipPath)) {
    Write-Host "Building Vital Stim v$version server + optional client ($Target, Release)..."
    if (Test-Path -LiteralPath $distRootPath) {
        Remove-Item -LiteralPath $distRootPath -Recurse -Force
    }
    & dotnet @("build", $csprojPath, "-c", "Release", "--no-incremental", "--nologo", "-p:SptTarget=$Target")
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet build VitalStim.Server ($Target) failed with exit code $LASTEXITCODE."
    }
    & dotnet @("build", $clientCsprojPath, "-c", "Release", "--no-incremental", "--nologo", "-p:SptTarget=$Target")
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet build VitalStim.Client ($Target) failed with exit code $LASTEXITCODE."
    }

    if (-not $SkipTests) {
        Write-Host "Running test suite ($Target, Release)..."
        & dotnet @("test", $testCsprojPath, "-c", "Release", "--nologo", "-p:SptTarget=$Target")
        if ($LASTEXITCODE -ne 0) {
            throw "dotnet test ($Target) failed with exit code $LASTEXITCODE."
        }
    }

    if (-not (Test-Path -LiteralPath $distModPath)) {
        throw "Expected server build output directory '$distModPath' was not created."
    }
    if (-not (Test-Path -LiteralPath $distClientPath)) {
        throw "Expected client build output directory '$distClientPath' was not created."
    }

    $distRootFull = [System.IO.Path]::GetFullPath($distRootPath)
    $stagePrefix = $distRootFull.TrimEnd('\', '/') + [System.IO.Path]::DirectorySeparatorChar
    $stagedFiles = @(Get-ChildItem -LiteralPath $distRootFull -File -Recurse)

    $forbiddenFiles = @($stagedFiles | Where-Object {
        $_.Name -like "*.pdb" -or
        $_.Name -like "*.deps.json" -or
        $_.Name -like "*.cs" -or
        $_.Name -like "*.bundle"
    })
    if ($forbiddenFiles.Count -gt 0) {
        $badList = ($forbiddenFiles | ForEach-Object { $_.FullName }) -join ", "
        throw "Forbidden debug, dependency, source, or bundle files staged in dist: $badList"
    }

    $seenEntries = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::Ordinal)
    $entryPairs = [System.Collections.Generic.List[PSCustomObject]]::new()

    foreach ($file in $stagedFiles) {
        if (-not $file.FullName.StartsWith($stagePrefix, [System.StringComparison]::Ordinal)) {
            throw "Staged file '$($file.FullName)' is outside '$stagePrefix'."
        }
        $relPosix = $file.FullName.Substring($stagePrefix.Length).Replace('\', '/')
        if (-not $expectedEntries.Contains($relPosix)) {
            throw "Unexpected file staged in dist: '$relPosix'"
        }
        [void]$seenEntries.Add($relPosix)
        $entryPairs.Add([PSCustomObject]@{
            FullName  = $file.FullName
            EntryName = $relPosix
        })
    }

    if ($seenEntries.Count -ne $expectedEntries.Count) {
        $missing = @($expectedEntries | Where-Object { -not $seenEntries.Contains($_) }) -join ", "
        throw "Incomplete staging tree in dist; missing required files: $missing"
    }

    $entryPairs.Sort([System.Comparison[PSCustomObject]]{
        param($a, $b)
        [System.StringComparer]::Ordinal.Compare($a.EntryName, $b.EntryName)
    })

    # Verify compiled server + client DLL PE metadata and track-specific assembly references
    $builtServerDllPath = [System.IO.Path]::Combine($distModPath, "VitalStim.dll")
    $builtClientCoreDllPath = [System.IO.Path]::Combine($distClientPath, "VitalStim.Client.Core.dll")
    $builtClientDllPath = [System.IO.Path]::Combine($distClientPath, "VitalStim.Client.dll")
    Write-Host "Verifying compiled server and client DLL PE metadata and track references..."
    Assert-ValidVitalStimDll -DllPath $builtServerDllPath -SourceLabel "Staged VitalStim.dll"
    Assert-ValidVitalStimClientCoreDll -DllPath $builtClientCoreDllPath -SourceLabel "Staged VitalStim.Client.Core.dll"
    Assert-ValidVitalStimClientDll -DllPath $builtClientDllPath -SourceLabel "Staged VitalStim.Client.dll"

    $resolvedOutputDir = if ([string]::IsNullOrWhiteSpace($OutputDir)) {
        $repoRoot
    } else {
        $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputDir)
    }
    if (-not (Test-Path -LiteralPath $resolvedOutputDir)) {
        [void](New-Item -ItemType Directory -Path $resolvedOutputDir -Force)
    }

    $resolvedZipPath = [System.IO.Path]::Combine($resolvedOutputDir, $zipName)
    if (Test-Path -LiteralPath $resolvedZipPath) {
        Remove-Item -LiteralPath $resolvedZipPath -Force
    }

    Write-Host "Creating deterministic POSIX zip archive at $resolvedZipPath..."
    $deterministicZipEpoch = [System.DateTimeOffset]::new(2026, 1, 1, 0, 0, 0, [System.TimeSpan]::Zero)
    $zipStream = [System.IO.File]::Open($resolvedZipPath, [System.IO.FileMode]::CreateNew, [System.IO.FileAccess]::ReadWrite, [System.IO.FileShare]::None)
    try {
        $archive = [System.IO.Compression.ZipArchive]::new($zipStream, [System.IO.Compression.ZipArchiveMode]::Create, $false)
        try {
            foreach ($pair in $entryPairs) {
                $entry = $archive.CreateEntry($pair.EntryName, [System.IO.Compression.CompressionLevel]::Optimal)
                $entry.LastWriteTime = $deterministicZipEpoch
                $srcStream = [System.IO.File]::OpenRead($pair.FullName)
                try {
                    $dstStream = $entry.Open()
                    try {
                        $srcStream.CopyTo($dstStream)
                    } finally {
                        $dstStream.Dispose()
                    }
                } finally {
                    $srcStream.Dispose()
                }
            }
        } finally {
            $archive.Dispose()
        }
    } finally {
        $zipStream.Dispose()
    }
} else {
    $resolvedZipPath = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($ZipPath)
    if (-not (Test-Path -LiteralPath $resolvedZipPath -PathType Leaf)) {
        throw "Specified -ZipPath archive not found: '$resolvedZipPath'"
    }
    $providedName = [System.IO.Path]::GetFileName($resolvedZipPath)
    if ($providedName -cne $zipName) {
        throw "Specified -ZipPath filename '$providedName' does not match expected '$zipName'."
    }
    Write-Host "Using pre-built release archive at $resolvedZipPath..."
}

function Invoke-WithExtractedZipEntry {
    param(
        [Parameter(Mandatory = $true)][System.IO.Compression.ZipArchive]$Archive,
        [Parameter(Mandatory = $true)][string]$EntryName,
        [Parameter(Mandatory = $true)][scriptblock]$Validator
    )

    $tempPath = [System.IO.Path]::Combine([System.IO.Path]::GetTempPath(), "VitalStim_zip_verify_$([Guid]::NewGuid().ToString('N')).dll")
    try {
        $zipEntry = $Archive.GetEntry($EntryName)
        $entryStream = $zipEntry.Open()
        try {
            $tempOut = [System.IO.File]::Open($tempPath, [System.IO.FileMode]::CreateNew, [System.IO.FileAccess]::Write, [System.IO.FileShare]::None)
            try {
                $entryStream.CopyTo($tempOut)
            } finally {
                $tempOut.Dispose()
            }
        } finally {
            $entryStream.Dispose()
        }
        & $Validator $tempPath
    } finally {
        if (Test-Path -LiteralPath $tempPath) {
            Remove-Item -LiteralPath $tempPath -Force -ErrorAction SilentlyContinue
        }
    }
}

# Re-open and verify zip structure, ordinal sorting, POSIX slashes, and non-empty payloads
$verifyArchive = [System.IO.Compression.ZipFile]::OpenRead($resolvedZipPath)
try {
    if ($verifyArchive.Entries.Count -ne $expectedEntries.Count) {
        throw "Zip verification failed: expected $($expectedEntries.Count) entries, got $($verifyArchive.Entries.Count)."
    }
    $verifiedEntries = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::Ordinal)
    $prevEntryName = $null
    foreach ($entry in $verifyArchive.Entries) {
        if ($entry.FullName.Contains('\')) {
            throw "Zip verification failed: backslash found in archive entry '$($entry.FullName)'."
        }
        $inServerDir = $entry.FullName.StartsWith("SPT_Runtime/user/mods/VitalStim/", [System.StringComparison]::Ordinal)
        $inClientDir = $entry.FullName.StartsWith("BepInEx/plugins/VitalStim/", [System.StringComparison]::Ordinal)
        if (-not ($inServerDir -or $inClientDir)) {
            throw "Zip verification failed: entry '$($entry.FullName)' is outside allowed VitalStim directories."
        }
        if (-not $expectedEntries.Contains($entry.FullName)) {
            throw "Zip verification failed: unexpected archive entry '$($entry.FullName)'."
        }
        if ($entry.Length -le 0) {
            throw "Zip verification failed: empty archive entry '$($entry.FullName)'."
        }
        if ($null -ne $prevEntryName -and [System.StringComparer]::Ordinal.Compare($prevEntryName, $entry.FullName) -ge 0) {
            throw "Zip verification failed: entries are not ordinally sorted ('$prevEntryName' before '$($entry.FullName)')."
        }
        $prevEntryName = $entry.FullName
        [void]$verifiedEntries.Add($entry.FullName)
    }
    if ($verifiedEntries.Count -ne $expectedEntries.Count) {
        $missingZip = @($expectedEntries | Where-Object { -not $verifiedEntries.Contains($_) }) -join ", "
        throw "Zip verification failed: missing expected archive entries: $missingZip"
    }

    # Verify archive payload contents symmetrically for fresh and -ZipPath archives.
    foreach ($licEntryName in @("BepInEx/plugins/VitalStim/LICENSE", "SPT_Runtime/user/mods/VitalStim/LICENSE")) {
        $zipLicenseEntry = $verifyArchive.GetEntry($licEntryName)
        $licReader = [System.IO.StreamReader]::new($zipLicenseEntry.Open(), [System.Text.Encoding]::UTF8)
        try {
            $zipLicenseText = $licReader.ReadToEnd()
        } finally {
            $licReader.Dispose()
        }
        if (-not $zipLicenseText.Contains("MIT License", [System.StringComparison]::Ordinal)) {
            throw "Archived '$licEntryName' entry does not contain expected MIT License header."
        }
    }

    $zipConfigEntry = $verifyArchive.GetEntry("SPT_Runtime/user/mods/VitalStim/config.json")
    $cfgReader = [System.IO.StreamReader]::new($zipConfigEntry.Open(), [System.Text.Encoding]::UTF8)
    try {
        $zipConfigText = $cfgReader.ReadToEnd()
    } finally {
        $cfgReader.Dispose()
    }
    Assert-ValidConfigJsonText -RawJson $zipConfigText -SourceLabel "Archived SPT_Runtime/user/mods/VitalStim/config.json"

    Invoke-WithExtractedZipEntry -Archive $verifyArchive -EntryName "SPT_Runtime/user/mods/VitalStim/VitalStim.dll" -Validator {
        param($p) Assert-ValidVitalStimDll -DllPath $p -SourceLabel "Archived SPT_Runtime/user/mods/VitalStim/VitalStim.dll"
    }
    Invoke-WithExtractedZipEntry -Archive $verifyArchive -EntryName "BepInEx/plugins/VitalStim/VitalStim.Client.Core.dll" -Validator {
        param($p) Assert-ValidVitalStimClientCoreDll -DllPath $p -SourceLabel "Archived BepInEx/plugins/VitalStim/VitalStim.Client.Core.dll"
    }
    Invoke-WithExtractedZipEntry -Archive $verifyArchive -EntryName "BepInEx/plugins/VitalStim/VitalStim.Client.dll" -Validator {
        param($p) Assert-ValidVitalStimClientDll -DllPath $p -SourceLabel "Archived BepInEx/plugins/VitalStim/VitalStim.Client.dll"
    }
} finally {
    $verifyArchive.Dispose()
}

$sha256 = (Get-FileHash -LiteralPath $resolvedZipPath -Algorithm SHA256).Hash.ToLowerInvariant()
Write-Host "Release packaged and verified at $resolvedZipPath ($($expectedEntries.Count) POSIX entries, SHA-256: $sha256)."

if ($PackageOnly) {
    Write-Host "PackageOnly switch set; skipping GitHub Release upload."
    exit 0
}

function Test-GitHubReleaseExists {
    param(
        [Parameter(Mandatory = $true)][string]$Repository,
        [Parameter(Mandatory = $true)][string]$Tag
    )

    $encodedTag = [System.Uri]::EscapeDataString($Tag)
    $prevEap = $ErrorActionPreference
    $ErrorActionPreference = "Continue"
    try {
        $output = (& gh @("api", "repos/$Repository/releases/tags/$encodedTag", "-i") 2>&1 | Out-String)
        $exitCode = $LASTEXITCODE
    } finally {
        $ErrorActionPreference = $prevEap
    }

    if ($exitCode -eq 0) {
        return $true
    }
    if ($output -match '(?m)^HTTP/\S+\s+404\b|\(HTTP 404\)') {
        return $false
    }
    throw "gh api repos/$Repository/releases/tags/$encodedTag failed (exit $exitCode): $($output.Trim())"
}

$repoSlug = if (-not [string]::IsNullOrWhiteSpace($env:GITHUB_REPOSITORY)) {
    $env:GITHUB_REPOSITORY.Trim()
} else {
    $resolved = (& gh @("repo", "view", "--json", "nameWithOwner", "--jq", ".nameWithOwner")).Trim()
    if ($LASTEXITCODE -ne 0 -or [string]::IsNullOrWhiteSpace($resolved)) {
        throw "Failed to resolve GitHub repository slug (owner/repo)."
    }
    $resolved
}

$tempDir = if (-not [string]::IsNullOrWhiteSpace($env:TEMP)) { $env:TEMP } else { [System.IO.Path]::GetTempPath() }
$notesFile = [System.IO.Path]::Combine($tempDir, "VitalStim_release_notes_${version}_$([Guid]::NewGuid().ToString('N')).md")

try {
    [System.IO.File]::WriteAllText($notesFile, $releaseNotesBody + "`n", $utf8NoBom)

    $alternateTag = if ($releaseTag.StartsWith("v", [System.StringComparison]::OrdinalIgnoreCase)) { $releaseTag.Substring(1) } else { "v$releaseTag" }
    if (Test-GitHubReleaseExists -Repository $repoSlug -Tag $alternateTag) {
        throw "Refusing to publish '$releaseTag': a GitHub Release already exists under alternate tag '$alternateTag'."
    }

    $releaseExists = Test-GitHubReleaseExists -Repository $repoSlug -Tag $releaseTag
    if ($releaseExists) {
        if (-not $Overwrite) {
            throw "Release '$releaseTag' already exists. Pass -Overwrite to update existing release assets."
        }
        & gh @("release", "upload", $releaseTag, $resolvedZipPath, "--repo", $repoSlug, "--clobber")
        if ($LASTEXITCODE -ne 0) {
            throw "gh release upload failed with exit code $LASTEXITCODE."
        }
        & gh @("release", "edit", $releaseTag, "--repo", $repoSlug, "--title", $releaseTag, "--notes-file", $notesFile)
        if ($LASTEXITCODE -ne 0) {
            throw "gh release edit failed with exit code $LASTEXITCODE."
        }
        $prevEap = $ErrorActionPreference
        $ErrorActionPreference = "Continue"
        try {
            $vtDispatchOut = (& gh @("workflow", "run", "virustotal-scan.yml", "--repo", $repoSlug, "-f", "tag=$releaseTag") 2>&1 | Out-String)
            $vtDispatchExit = $LASTEXITCODE
        } finally {
            $ErrorActionPreference = $prevEap
        }
        if ($vtDispatchExit -eq 0) {
            Write-Host "Dispatched virustotal-scan.yml for overwritten release '$releaseTag'."
        } else {
            Write-Warning "Could not auto-dispatch virustotal-scan.yml for '$releaseTag' (exit $vtDispatchExit): $($vtDispatchOut.Trim()). Run it manually once the workflow is on the default branch."
        }
    } else {
        $latestFlag = if ($isSpt41) { "--latest=false" } else { "--latest" }
        & gh @("release", "create", $releaseTag, $resolvedZipPath, "--repo", $repoSlug, "--title", $releaseTag, "--target", $localHead, $latestFlag, "--notes-file", $notesFile)
        if ($LASTEXITCODE -ne 0) {
            throw "gh release create failed with exit code $LASTEXITCODE."
        }
    }

    Write-Host "Successfully published $zipName to GitHub Release '$releaseTag'."
} finally {
    if (Test-Path -LiteralPath $notesFile) {
        Remove-Item -LiteralPath $notesFile -Force -ErrorAction SilentlyContinue
    }
}
