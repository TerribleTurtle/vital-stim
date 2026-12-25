using System.Diagnostics;
using System.IO.Compression;
using System.Text;
using VitalStim.Client.Core;
using VitalStim.Server;

namespace VitalStim.Tests;

public sealed class VitalStimReleaseScriptTests
{
    [Fact]
    public void ServerAndClientCsproj_IsolateReleaseOutputPathsBySptTarget()
    {
        string repoRoot = FindRepoRoot();
        string serverCsprojPath = Path.Combine(repoRoot, "src", "VitalStim.Server", "VitalStim.Server.csproj");
        string serverXml = File.ReadAllText(serverCsprojPath, Encoding.UTF8);

        Assert.Contains(@"..\..\dist\$(SptTarget)\SPT_Runtime\user\mods\VitalStim\", serverXml, StringComparison.Ordinal);
        Assert.DoesNotContain(@"..\..\dist\SPT_Runtime\user\mods\VitalStim\", serverXml, StringComparison.Ordinal);

        string clientCsprojPath = Path.Combine(repoRoot, "src", "VitalStim.Client", "VitalStim.Client.csproj");
        string clientXml = File.ReadAllText(clientCsprojPath, Encoding.UTF8);

        Assert.Contains(@"..\..\dist\$(SptTarget)\BepInEx\plugins\VitalStim\", clientXml, StringComparison.Ordinal);
        Assert.DoesNotContain(@"..\..\dist\BepInEx\plugins\VitalStim\", clientXml, StringComparison.Ordinal);
    }

    [Fact]
    public void ReleaseScript_BumpVersion_UpdatesBothSpt50AndSpt41TracksIndependently()
    {
        string repoRoot = FindRepoRoot();
        string tempRepo = Path.Combine(Path.GetTempPath(), $"vitalstim_bump_{Guid.NewGuid():N}");

        try
        {
            CopyReleaseWorkspaceSkeleton(repoRoot, tempRepo);

            (int exit50, string out50) = RunPwshReleaseScript(tempRepo, "-Target", "Spt50", "-BumpVersion", "2.0.1");
            Assert.True(exit50 == 0, $"Expected Spt50 -BumpVersion to exit 0, got {exit50}:\n{out50}");

            (int exit41, string out41) = RunPwshReleaseScript(tempRepo, "-Target", "Spt41", "-BumpVersion", "1.0.1");
            Assert.True(exit41 == 0, $"Expected Spt41 -BumpVersion to exit 0, got {exit41}:\n{out41}");

            string props = File.ReadAllText(Path.Combine(tempRepo, "Directory.Build.props"), Encoding.UTF8);
            Assert.Contains("<VitalStimTrackVersion>2.0.1</VitalStimTrackVersion>", props, StringComparison.Ordinal);
            Assert.Contains("<VitalStimTrackVersion>1.0.1</VitalStimTrackVersion>", props, StringComparison.Ordinal);

            string constants = File.ReadAllText(Path.Combine(tempRepo, "src", "VitalStim.Server", "VitalStimConstants.cs"), Encoding.UTF8);
            Assert.Contains("public const string ModVersion = \"1.0.1\";", constants, StringComparison.Ordinal);
            Assert.Contains("public const string ModVersion = \"2.0.1\";", constants, StringComparison.Ordinal);

            string clientInfo = File.ReadAllText(Path.Combine(tempRepo, "src", "VitalStim.Client", "ClientPluginInfo.cs"), Encoding.UTF8);
            Assert.Contains("public const string Version = \"1.0.1\";", clientInfo, StringComparison.Ordinal);
            Assert.Contains("public const string Version = \"2.0.1\";", clientInfo, StringComparison.Ordinal);

            string readme = File.ReadAllText(Path.Combine(tempRepo, "README.md"), Encoding.UTF8);
            Assert.Contains("VitalStim-2.0.1.zip", readme, StringComparison.Ordinal);
            Assert.Contains("VitalStim-1.0.1.zip", readme, StringComparison.Ordinal);
            Assert.Contains("[VitalStim] Ready v2.0.1", readme, StringComparison.Ordinal);

            string bugReport = File.ReadAllText(Path.Combine(tempRepo, ".github", "ISSUE_TEMPLATE", "bug_report.yml"), Encoding.UTF8);
            Assert.Contains("placeholder: \"2.0.1\"", bugReport, StringComparison.Ordinal);

            string changelog = File.ReadAllText(Path.Combine(tempRepo, "CHANGELOG.md"), Encoding.UTF8);
            Assert.Contains("## [2.0.1]", changelog, StringComparison.Ordinal);
            Assert.Contains("## [1.0.1]", changelog, StringComparison.Ordinal);
        }
        finally
        {
            if (Directory.Exists(tempRepo))
            {
                Directory.Delete(tempRepo, recursive: true);
            }
        }
    }

    [Fact]
    public void ReleaseScript_ZipPathPackageOnly_EnforcesServerAndClientDllMetadataAndConfigPayloads()
    {
        string repoRoot = FindRepoRoot();
        string tempDir = Path.Combine(Path.GetTempPath(), $"vitalstim_zipcheck_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);

#if SPT41
        const string currentTarget = "Spt41";
        const string currentZipName = "VitalStim-1.0.0.zip";
#else
        const string currentTarget = "Spt50";
        const string currentZipName = "VitalStim-2.0.0.zip";
#endif

        string validServerDllPath = typeof(ModMetadata).Assembly.Location;
        string validClientCoreDllPath = typeof(SurgicalStimWalkPolicy).Assembly.Location;
        string validClientDllPath = Path.Combine(repoRoot, "dist", currentTarget, "BepInEx", "plugins", "VitalStim", "VitalStim.Client.dll");
        Assert.True(File.Exists(validClientDllPath), $"Expected compiled client plugin at '{validClientDllPath}'. Run 'dotnet build VitalStim.slnx -c Release -p:SptTarget={currentTarget}' first.");

        string wrongDllPath = typeof(VitalStimReleaseScriptTests).Assembly.Location;
        byte[] licenseBytes = File.ReadAllBytes(Path.Combine(repoRoot, "LICENSE"));
        byte[] validServerBytes = File.ReadAllBytes(validServerDllPath);
        byte[] validClientCoreBytes = File.ReadAllBytes(validClientCoreDllPath);
        byte[] validClientBytes = File.ReadAllBytes(validClientDllPath);
        byte[] wrongBytes = File.ReadAllBytes(wrongDllPath);
        byte[] validConfigBytes = Encoding.UTF8.GetBytes(File.ReadAllText(Path.Combine(repoRoot, "config.json"), Encoding.UTF8));

        try
        {
            // 1. Valid 6-entry archive for the active track passes offline -ZipPath -PackageOnly verification.
            string validZip = Path.Combine(tempDir, "valid", currentZipName);
            WriteTestArchive(validZip, licenseBytes, validClientCoreBytes, validClientBytes, validServerBytes, validConfigBytes);
            (int okExit, string okOut) = RunPwshReleaseScript(repoRoot, "-Target", currentTarget, "-ZipPath", validZip, "-PackageOnly");
            Assert.True(okExit == 0, $"Expected valid pre-built zip to pass, got {okExit}:\n{okOut}");

            // 2. Archive containing a mismatched server assembly is rejected.
            string badServerZip = Path.Combine(tempDir, "badserver", currentZipName);
            WriteTestArchive(badServerZip, licenseBytes, validClientCoreBytes, validClientBytes, wrongBytes, validConfigBytes);
            (int badServerExit, string badServerOut) = RunPwshReleaseScript(repoRoot, "-Target", currentTarget, "-ZipPath", badServerZip, "-PackageOnly");
            Assert.NotEqual(0, badServerExit);
            Assert.Contains("VitalStim.dll", badServerOut, StringComparison.Ordinal);

            // 3. Archive containing a mismatched client core assembly is rejected.
            string badCoreZip = Path.Combine(tempDir, "badcore", currentZipName);
            WriteTestArchive(badCoreZip, licenseBytes, wrongBytes, validClientBytes, validServerBytes, validConfigBytes);
            (int badCoreExit, string badCoreOut) = RunPwshReleaseScript(repoRoot, "-Target", currentTarget, "-ZipPath", badCoreZip, "-PackageOnly");
            Assert.NotEqual(0, badCoreExit);
            Assert.Contains("VitalStim.Client.Core.dll", badCoreOut, StringComparison.Ordinal);

            // 4. Archive containing a mismatched client assembly is rejected.
            string badClientZip = Path.Combine(tempDir, "badclient", currentZipName);
            WriteTestArchive(badClientZip, licenseBytes, validClientCoreBytes, wrongBytes, validServerBytes, validConfigBytes);
            (int badClientExit, string badClientOut) = RunPwshReleaseScript(repoRoot, "-Target", currentTarget, "-ZipPath", badClientZip, "-PackageOnly");
            Assert.NotEqual(0, badClientExit);
            Assert.Contains("VitalStim.Client.dll", badClientOut, StringComparison.Ordinal);

            // 5. Cross-track archive is rejected (e.g. Spt50 binaries inside VitalStim-1.0.0.zip or Spt41 binaries inside VitalStim-2.0.0.zip).
            const string oppositeTarget = currentTarget == "Spt41" ? "Spt50" : "Spt41";
            const string oppositeZipName = currentTarget == "Spt41" ? "VitalStim-2.0.0.zip" : "VitalStim-1.0.0.zip";
            string crossTrackZip = Path.Combine(tempDir, "crosstrack", oppositeZipName);
            WriteTestArchive(crossTrackZip, licenseBytes, validClientCoreBytes, validClientBytes, validServerBytes, validConfigBytes);
            (int crossExit, string crossOut) = RunPwshReleaseScript(repoRoot, "-Target", oppositeTarget, "-ZipPath", crossTrackZip, "-PackageOnly");
            Assert.NotEqual(0, crossExit);
            Assert.Contains("AssemblyVersion", crossOut, StringComparison.Ordinal);

            // 6. Archive containing an incomplete/corrupted config.json payload is rejected.
            string badCfgZip = Path.Combine(tempDir, "badcfg", currentZipName);
            WriteTestArchive(badCfgZip, licenseBytes, validClientCoreBytes, validClientBytes, validServerBytes, Encoding.UTF8.GetBytes("{\"enabled\":true}"));
            (int badCfgExit, string badCfgOut) = RunPwshReleaseScript(repoRoot, "-Target", currentTarget, "-ZipPath", badCfgZip, "-PackageOnly");
            Assert.NotEqual(0, badCfgExit);
            Assert.Contains("config.json", badCfgOut, StringComparison.Ordinal);
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }

    private static void WriteTestArchive(
        string zipPath,
        byte[] licenseBytes,
        byte[] clientCoreDllBytes,
        byte[] clientDllBytes,
        byte[] serverDllBytes,
        byte[] configBytes)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(zipPath)!);
        DateTimeOffset epoch = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

        using FileStream fs = new(zipPath, FileMode.Create, FileAccess.ReadWrite, FileShare.None);
        using ZipArchive archive = new(fs, ZipArchiveMode.Create, leaveOpen: false);

        // Entries written in exact ordinal order.
        foreach ((string entryName, byte[] payload) in new[]
        {
            ("BepInEx/plugins/VitalStim/LICENSE", licenseBytes),
            ("BepInEx/plugins/VitalStim/VitalStim.Client.Core.dll", clientCoreDllBytes),
            ("BepInEx/plugins/VitalStim/VitalStim.Client.dll", clientDllBytes),
            ("SPT_Runtime/user/mods/VitalStim/LICENSE", licenseBytes),
            ("SPT_Runtime/user/mods/VitalStim/VitalStim.dll", serverDllBytes),
            ("SPT_Runtime/user/mods/VitalStim/config.json", configBytes),
        })
        {
            ZipArchiveEntry entry = archive.CreateEntry(entryName, CompressionLevel.Optimal);
            entry.LastWriteTime = epoch;
            using Stream s = entry.Open();
            s.Write(payload, 0, payload.Length);
        }
    }

    private static void CopyReleaseWorkspaceSkeleton(string srcRoot, string dstRoot)
    {
        string[] relativeFiles =
        [
            "release.ps1",
            "Directory.Build.props",
            "VitalStim.slnx",
            "config.json",
            "LICENSE",
            "README.md",
            "CHANGELOG.md",
            Path.Combine(".github", "ISSUE_TEMPLATE", "bug_report.yml"),
            Path.Combine("src", "VitalStim.Server", "VitalStim.Server.csproj"),
            Path.Combine("src", "VitalStim.Server", "VitalStimConstants.cs"),
            Path.Combine("src", "VitalStim.Server", "VitalStimPlugin.cs"),
            Path.Combine("src", "VitalStim.Client", "VitalStim.Client.csproj"),
            Path.Combine("src", "VitalStim.Client", "ClientPluginInfo.cs"),
            Path.Combine("src", "VitalStim.Client", "VitalStimClientPlugin.Spt50.cs"),
            Path.Combine("src", "VitalStim.Client", "VitalStimClientPlugin.Spt41.cs"),
            Path.Combine("tests", "VitalStim.Tests", "VitalStim.Tests.csproj"),
        ];

        foreach (string rel in relativeFiles)
        {
            string dstPath = Path.Combine(dstRoot, rel);
            Directory.CreateDirectory(Path.GetDirectoryName(dstPath)!);
            File.Copy(Path.Combine(srcRoot, rel), dstPath, overwrite: true);
        }
    }

    private static (int ExitCode, string Output) RunPwshReleaseScript(string workingRoot, params string[] scriptArgs)
    {
        ProcessStartInfo psi = new()
        {
            FileName = "pwsh",
            WorkingDirectory = workingRoot,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        psi.ArgumentList.Add("-NoProfile");
        psi.ArgumentList.Add("-File");
        psi.ArgumentList.Add(Path.Combine(workingRoot, "release.ps1"));
        foreach (string arg in scriptArgs)
        {
            psi.ArgumentList.Add(arg);
        }

        using Process proc = Process.Start(psi)
            ?? throw new InvalidOperationException("Failed to start pwsh.");
        string stdout = proc.StandardOutput.ReadToEnd();
        string stderr = proc.StandardError.ReadToEnd();
        proc.WaitForExit();
        return (proc.ExitCode, $"{stdout}\n{stderr}");
    }

    private static string FindRepoRoot()
    {
        DirectoryInfo? current = new(AppContext.BaseDirectory);
        while (current is not null)
        {
            if (File.Exists(Path.Combine(current.FullName, "VitalStim.slnx")))
            {
                return current.FullName;
            }

            current = current.Parent;
        }

        throw new DirectoryNotFoundException($"Could not locate VitalStim.slnx above '{AppContext.BaseDirectory}'.");
    }
}
