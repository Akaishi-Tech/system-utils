using System.CommandLine;
using System.Security.Cryptography;
using System.Text.Json;
using HomeHarbor.Tooling;

namespace HomeHarbor.SystemUtils.Tests;

[TestClass]
public sealed class OtaProductProfileTests
{
    private static readonly ArchAbProductProfile Breakwater = new(
        "breakwater",
        "Breakwater",
        "EFI/Breakwater",
        "EFI/Breakwater/boot_state.json",
        "breakwater",
        "BREAKWATER",
        "Breakwater",
        EfiBootVariables.VendorGuid);

    [TestMethod]
    public void Package_Prefix_Drives_Runtime_Paths_And_Bundle_Names()
    {
        var profile = Breakwater with { PackagePrefix = "bw-package" };
        Assert.IsTrue(OtaApplyCommand.ValidBundleTop("bw-package-system-ota-1.2.3", profile));
        Assert.IsTrue(OtaApplyCommand.ValidBundleTop("bw-package-kernel-network-ota-1.2.3", profile));
        Assert.IsFalse(OtaApplyCommand.ValidBundleTop("breakwater-system-ota-1.2.3", profile));
        var command = OtaApplyCommand.CreateCommand(new RecordingRunner(), profile);
        var parsed = command.Parse(["unused.tar.gz"]);
        Assert.IsEmpty(parsed.Errors);
        string? DefaultValue(string name)
            => parsed.GetValue((Option<string>)command.Options.Single(option => option.Name == name));
        Assert.AreEqual("/etc/bw-package/release.pub.pem", DefaultValue("--public-key"));
        Assert.AreEqual("/var/lib/bw-package/ota", DefaultValue("--state-dir"));
        Assert.AreEqual("/var/lib/bw-package/ota/work", DefaultValue("--work-dir"));
        Assert.AreEqual("/run/bw-package-boot/boot.env", DefaultValue("--boot-env"));
        Assert.AreEqual("/var/lib/bw-package/security/data-unlock.json", DefaultValue("--data-unlock-metadata"));
        Assert.AreEqual("breakwater", profile.Id);
    }

    [TestMethod]
    public void Breakwater_Profile_Drives_Bundle_And_Release_Anchors()
    {
        Assert.IsTrue(OtaApplyCommand.ValidBundleTop("breakwater-system-ota-1.2.3", Breakwater));
        Assert.IsTrue(OtaApplyCommand.ValidBundleTop("breakwater-kernel-network-ota-1.2.3", Breakwater));
        Assert.IsFalse(OtaApplyCommand.ValidBundleTop("homeharbor-system-ota-1.2.3", Breakwater));
        Assert.IsFalse(OtaApplyCommand.ValidBundleTop("breakwaterish-system-ota-1.2.3", Breakwater));

        var root = CreateTempDirectory();
        try
        {
            var osRelease = Path.Combine(root, "os-release");
            var cmdline = Path.Combine(root, "cmdline");
            File.WriteAllText(osRelease, "BREAKWATER_RELEASE_SEQUENCE=41\n");
            File.WriteAllText(cmdline, "quiet breakwater.release_sequence=42 breakwater.slot=A\n");

            var anchors = OtaApplyCommand.TrustedCurrentReleaseAnchors(
                osRelease,
                cmdline,
                Breakwater,
                allowSequenceBootstrap: false);

            Assert.AreEqual(41, anchors.Root);
            Assert.AreEqual(42, anchors.Kernel);
            Assert.IsNull(ReleaseSequence.ReadOptionalOsRelease(osRelease, ArchAbProductProfile.HomeHarbor));
            Assert.IsNull(ReleaseSequence.ReadOptionalKernelCommandLine(cmdline, ArchAbProductProfile.HomeHarbor));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [TestMethod]
    public void Signed_Bootloader_Hash_Selects_Exactly_One_Non_Fallback_Efi()
    {
        var root = CreateTempDirectory();
        try
        {
            var selector = WritePayload(root, "unsigned-name-from-bundle.efi", "selector");
            var hash = Hash(selector);
            File.WriteAllText(selector + ".sha256", hash + "  ignored-name.efi\n");
            _ = WritePayload(root, "boot.efi", "selector");
            _ = WritePayload(root, "BOOTX64.EFI", "selector");
            _ = WritePayload(root, "mmx64.efi", "selector");

            var selected = OtaApplyCommand.FindUniqueBootloaderPayload(root, hash);

            Assert.AreEqual(selector, selected.Path);
            Assert.AreEqual(hash, selected.Sha256);

            var mismatch = Assert.ThrowsExactly<InvalidOperationException>(() =>
                OtaApplyCommand.FindUniqueBootloaderPayload(root, new string('a', 64)));
            Assert.Contains("does not contain", mismatch.Message);

            File.WriteAllText(selector + ".sha256", new string('b', 64) + "\n");
            var sidecarMismatch = Assert.ThrowsExactly<InvalidOperationException>(() =>
                OtaApplyCommand.FindUniqueBootloaderPayload(root, hash));
            Assert.Contains("sidecar does not match", sidecarMismatch.Message);
            File.WriteAllText(selector + ".sha256", hash + "\n");

            var duplicate = WritePayload(root, "duplicate.efi", "selector");
            File.WriteAllText(duplicate + ".sha256", hash + "\n");
            var ambiguous = Assert.ThrowsExactly<InvalidOperationException>(() =>
                OtaApplyCommand.FindUniqueBootloaderPayload(root, hash));
            Assert.Contains("multiple", ambiguous.Message);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [TestMethod]
    public async Task Breakwater_Esp_Installer_Updates_Canonical_And_Real_Fallback_Paths()
    {
        var root = CreateTempDirectory();
        try
        {
            var esp = Directory.CreateDirectory(Path.Combine(root, "esp")).FullName;
            var selector = WritePayload(root, "selector.efi", "new selector");
            var fallback = WritePayload(root, "fallback.efi", "new fallback");
            var runner = new RecordingRunner();

            await OtaEspBootAssetInstaller.InstallKernelAssetsAsync(
                runner,
                Breakwater,
                esp,
                selector,
                Hash(selector),
                fallback,
                Hash(fallback),
                null,
                null,
                "raw-uki",
                dryRun: false,
                CancellationToken.None);

            Assert.AreEqual(
                "new selector",
                await File.ReadAllTextAsync(Path.Combine(esp, "EFI", "Breakwater", "BreakwaterBoot.efi")));
            Assert.AreEqual(
                "new fallback",
                await File.ReadAllTextAsync(Path.Combine(esp, "EFI", "BOOT", "BOOTX64.EFI")));
            Assert.IsFalse(File.Exists(Path.Combine(esp, "EFI", "HomeHarbor", "HomeHarborBoot.efi")));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [TestMethod]
    public async Task Breakwater_Efi_OneShot_Uses_Profile_Variable_Name()
    {
        var runner = new RecordingRunner();

        await EfiBootVariables.SetOneShotAsync(
            runner,
            Breakwater,
            "B",
            "A",
            cancellationToken: CancellationToken.None);

        var call = Assert.ContainsSingle(runner.Calls);
        Assert.AreEqual("efivar", call.FileName);
        Assert.Contains(Breakwater.FullEfiVariableName("BootNext"), call.Arguments);
    }

    [TestMethod]
    public async Task Breakwater_Apply_State_Survives_Boot_Current_Handoff_And_Commits()
    {
        var root = CreateTempDirectory();
        try
        {
            var state = Directory.CreateDirectory(Path.Combine(root, "state")).FullName;
            var esp = Directory.CreateDirectory(Path.Combine(root, "esp")).FullName;
            var run = Path.Combine(root, "run");
            var bootEnv = Path.Combine(root, "boot.env");
            BootState.Initialize(esp, Breakwater);
            var pendingPath = Path.Combine(state, "pending.json");
            var pendingJson = JsonSerializer.Serialize(new
            {
                productId = "breakwater",
                targetBootSlot = "B",
                targetRootSlot = "B",
                targetRecoverySlot = "B",
                rootLogical = "root_b",
                rootDescriptorDigest = "root-digest",
                modulesLogical = "modules_b",
                modulesDescriptorDigest = "modules-digest",
                firmwareLogical = "firmware_b",
                firmwareDescriptorDigest = "firmware-digest",
                vbmetaPartition = "vbmeta_b",
                vbmetaDigest = "vbmeta-digest"
            });
            var applyRunner = new RecordingRunner();

            await OtaApplyCommand.StageBootSelectionAsync(
                applyRunner,
                Breakwater,
                esp,
                pendingPath,
                pendingJson,
                "B",
                "B",
                CancellationToken.None);

            var staged = BootState.Read(esp, Breakwater);
            Assert.AreEqual("A", staged.DefaultSlot);
            Assert.AreEqual("B", staged.NextSlot);
            Assert.AreEqual("B", staged.NextRootSlot);
            CollectionAssert.AreEqual(
                new[] { "efivar", "sync", "sync", "efivar" },
                applyRunner.Calls.Select(static call => call.FileName).ToArray());
            Assert.AreEqual(string.Empty, applyRunner.Calls[0].Payload);
            CollectionAssert.AreEqual(new[] { "-f", state }, applyRunner.Calls[1].Arguments);
            CollectionAssert.AreEqual(new[] { "-f", esp }, applyRunner.Calls[2].Arguments);
            Assert.Contains(Breakwater.FullEfiVariableName("BootNext"), applyRunner.Calls[3].Arguments);
            Assert.AreEqual("normal:B:B", applyRunner.Calls[3].Payload);

            // The init helper translates the selector's BootCurrent EFI handoff into
            // this protected environment before the healthy-boot committer runs.
            await File.WriteAllTextAsync(
                bootEnv,
                """
                BREAKWATER_BOOT_SLOT=B
                BREAKWATER_SLOT=B
                BREAKWATER_ROOT_LOGICAL=root_b
                BREAKWATER_ROOT_DESCRIPTOR_DIGEST=root-digest
                BREAKWATER_MODULES_LOGICAL=modules_b
                BREAKWATER_MODULES_DESCRIPTOR_DIGEST=modules-digest
                BREAKWATER_FIRMWARE_LOGICAL=firmware_b
                BREAKWATER_FIRMWARE_DESCRIPTOR_DIGEST=firmware-digest
                BREAKWATER_VBMETA_PARTITION=vbmeta_b
                BREAKWATER_VBMETA_DIGEST=vbmeta-digest
                """);

            var result = await OtaCommitter.CommitAsync(
                new OtaCommitOptions(state, esp, bootEnv, run),
                new RecordingRunner(),
                Breakwater,
                CancellationToken.None);

            Assert.AreEqual(0, result);
            Assert.IsFalse(File.Exists(Path.Combine(state, "pending.json")));
            Assert.IsTrue(File.Exists(Path.Combine(state, "last-committed.json")));
            Assert.IsTrue(File.Exists(Path.Combine(run, "last-committed-ota")));
            var committed = BootState.Read(esp, Breakwater);
            Assert.AreEqual("B", committed.DefaultSlot);
            Assert.AreEqual("B", committed.DefaultRootSlot);
            Assert.AreEqual("B", committed.RecoverySlot);
            Assert.IsFalse(File.Exists(Path.Combine(esp, "EFI", "HomeHarbor", "boot_state.json")));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [TestMethod]
    public async Task Pending_Durability_Failure_Rolls_Back_Before_Any_Target_Is_Armed()
    {
        var root = CreateTempDirectory();
        try
        {
            var state = Directory.CreateDirectory(Path.Combine(root, "state")).FullName;
            var esp = Directory.CreateDirectory(Path.Combine(root, "esp")).FullName;
            BootState.Initialize(esp, Breakwater);
            var original = BootState.Read(esp, Breakwater);
            var runner = new SequenceRunner(0, 1, 0);

            _ = await Assert.ThrowsExactlyAsync<InvalidOperationException>(() =>
                OtaApplyCommand.StageBootSelectionAsync(
                    runner,
                    Breakwater,
                    esp,
                    Path.Combine(state, "pending.json"),
                    "{}",
                    "B",
                    "B",
                    CancellationToken.None));

            Assert.AreEqual(original, BootState.Read(esp, Breakwater));
            Assert.IsFalse(File.Exists(Path.Combine(state, "pending.json")));
            CollectionAssert.AreEqual(
                new[] { "efivar", "sync", "sync" },
                runner.Calls.Select(static call => call.FileName).ToArray());
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [TestMethod]
    public async Task Uncertain_BootNext_Activation_Retains_Matching_Commit_State_For_Recovery()
    {
        var root = CreateTempDirectory();
        try
        {
            var state = Directory.CreateDirectory(Path.Combine(root, "state")).FullName;
            var esp = Directory.CreateDirectory(Path.Combine(root, "esp")).FullName;
            BootState.Initialize(esp, Breakwater);
            var pending = Path.Combine(state, "pending.json");
            var runner = new SequenceRunner(0, 0, 0, 1);

            var failure = await Assert.ThrowsExactlyAsync<InvalidOperationException>(() =>
                OtaApplyCommand.StageBootSelectionAsync(
                    runner,
                    Breakwater,
                    esp,
                    pending,
                    "{}",
                    "B",
                    "B",
                    CancellationToken.None));

            Assert.Contains("retained staged state", failure.Message);
            Assert.IsTrue(File.Exists(pending));
            var retained = BootState.Read(esp, Breakwater);
            Assert.AreEqual("B", retained.NextSlot);
            Assert.AreEqual("B", retained.NextRootSlot);
            CollectionAssert.AreEqual(
                new[] { "efivar", "sync", "sync", "efivar" },
                runner.Calls.Select(static call => call.FileName).ToArray());
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [TestMethod]
    public async Task Uncertain_Esp_Durability_Retains_Matching_Pending_State_Without_Arming_Efi()
    {
        var root = CreateTempDirectory();
        try
        {
            var state = Directory.CreateDirectory(Path.Combine(root, "state")).FullName;
            var esp = Directory.CreateDirectory(Path.Combine(root, "esp")).FullName;
            BootState.Initialize(esp, Breakwater);
            var pending = Path.Combine(state, "pending.json");
            var runner = new SequenceRunner(0, 0, 1);

            var failure = await Assert.ThrowsExactlyAsync<InvalidOperationException>(() =>
                OtaApplyCommand.StageBootSelectionAsync(
                    runner,
                    Breakwater,
                    esp,
                    pending,
                    "{}",
                    "B",
                    "B",
                    CancellationToken.None));

            Assert.Contains("retained matching pending state", failure.Message);
            Assert.IsTrue(File.Exists(pending));
            var retained = BootState.Read(esp, Breakwater);
            Assert.AreEqual("B", retained.NextSlot);
            Assert.AreEqual("B", retained.NextRootSlot);
            CollectionAssert.AreEqual(
                new[] { "efivar", "sync", "sync" },
                runner.Calls.Select(static call => call.FileName).ToArray());
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    private static string CreateTempDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), "arch-ab-product-ota-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }

    private static string WritePayload(string root, string name, string content)
    {
        var path = Path.Combine(root, name);
        File.WriteAllText(path, content);
        return path;
    }

    private static string Hash(string path)
        => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant();

    private sealed class RecordingRunner : ICommandRunner
    {
        public List<Call> Calls { get; } = [];

        public Task<CommandResult> RunAsync(
            string fileName,
            IEnumerable<string> arguments,
            CommandRunOptions? options = null,
            CancellationToken cancellationToken = default)
        {
            var commandArguments = arguments.ToArray();
            var payload = fileName == "efivar" ? ReadEfivarPayload(commandArguments) : null;
            Calls.Add(new Call(fileName, commandArguments, payload));
            return Task.FromResult(new CommandResult(0, string.Empty, string.Empty, fileName));
        }

        private static string? ReadEfivarPayload(string[] arguments)
        {
            var fileIndex = Array.IndexOf(arguments, "-f");
            return fileIndex >= 0 && fileIndex + 1 < arguments.Length
                ? File.ReadAllText(arguments[fileIndex + 1])
                : null;
        }
    }

    private sealed class SequenceRunner(params int[] exitCodes) : ICommandRunner
    {
        private readonly Queue<int> _exitCodes = new(exitCodes);

        public List<Call> Calls { get; } = [];

        public Task<CommandResult> RunAsync(
            string fileName,
            IEnumerable<string> arguments,
            CommandRunOptions? options = null,
            CancellationToken cancellationToken = default)
        {
            Calls.Add(new Call(fileName, [.. arguments], null));
            var exitCode = _exitCodes.Count > 0 ? _exitCodes.Dequeue() : 0;
            return Task.FromResult(new CommandResult(exitCode, string.Empty, "failed", fileName));
        }
    }

    private sealed record Call(string FileName, string[] Arguments, string? Payload);
}
