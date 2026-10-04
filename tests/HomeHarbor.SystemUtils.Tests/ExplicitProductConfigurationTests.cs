using HomeHarbor.Tooling;

namespace HomeHarbor.SystemUtils.Tests;

[TestClass]
[DoNotParallelize]
public sealed class ExplicitProductConfigurationTests
{
    [TestMethod]
    public void Legacy_Entrypoints_Require_An_Explicitly_Configured_Product()
    {
        var previous = Environment.GetEnvironmentVariable("ARCH_AB_PRODUCT_PROFILE");
        try
        {
            Environment.SetEnvironmentVariable("ARCH_AB_PRODUCT_PROFILE", null);
            Assert.ThrowsExactly<InvalidOperationException>(() => ArchAbProductProfile.LoadConfigured());
            Assert.ThrowsExactly<InvalidOperationException>(() => BootState.PathForEsp("/tmp/test-esp"));
            Assert.ThrowsExactly<InvalidOperationException>(() => ReleaseSequence.ReadOptionalOsRelease("/missing"));
            Assert.IsNotEmpty(OtaApplyCommand.CreateCommand(new ProcessCommandRunner()).Parse(["unused.tar.gz"]).Errors);
            Assert.ThrowsExactly<InvalidOperationException>(() => _ = ContainerRuntimePaths.DefaultHome);
        }
        finally
        {
            Environment.SetEnvironmentVariable("ARCH_AB_PRODUCT_PROFILE", previous);
        }
    }

    [TestMethod]
    public void Configured_Profile_Drives_Legacy_Entrypoints_And_Boot_Environment()
    {
        var root = Path.Combine(Path.GetTempPath(), "arch-ab-explicit-profile-" + Guid.NewGuid().ToString("N"));
        var previous = Environment.GetEnvironmentVariable("ARCH_AB_PRODUCT_PROFILE");
        try
        {
            Directory.CreateDirectory(root);
            var profile = new ArchAbProductProfile("fixture", "Fixture", "EFI/Fixture", "EFI/Fixture/state.json",
                "fixture", "X", "Fixture", "12345678-9abc-4def-8123-456789abcdef");
            var path = Path.Combine(root, "profile.json");
            profile.Write(path);
            Environment.SetEnvironmentVariable("ARCH_AB_PRODUCT_PROFILE", path);

            Assert.AreEqual(profile, ArchAbProductProfile.LoadConfigured());
            Assert.AreEqual(Path.Combine(root, "EFI", "Fixture", "state.json"), BootState.PathForEsp(root));
            var text = BootEnvironment.ToText(new HomeHarborBootEnvironment(
                "A", "B", "root_b", "6.1", "modules_b", "firmware_b", "vbmeta_b", "v", "r", "m", "f", "1.0"));
            Assert.Contains("X_BOOT_SLOT=A", text);
            Assert.Contains("X_SLOT=B", text);
            Assert.DoesNotContain("HOMEHARBOR", text);
            Assert.AreEqual("/var/lib/fixture-containers", ContainerRuntimePaths.DefaultHome);
        }
        finally
        {
            Environment.SetEnvironmentVariable("ARCH_AB_PRODUCT_PROFILE", previous);
            if (Directory.Exists(root))
            {
                Directory.Delete(root, recursive: true);
            }
        }
    }

    [TestMethod]
    public void Ota_Command_Resolves_Explicit_Profile_After_Parsing()
    {
        var root = Path.Combine(Path.GetTempPath(), "arch-ab-cli-profile-" + Guid.NewGuid().ToString("N"));
        var previous = Environment.GetEnvironmentVariable("ARCH_AB_PRODUCT_PROFILE");
        try
        {
            Directory.CreateDirectory(root);
            var path = Path.Combine(root, "profile.json");
            new ArchAbProductProfile("fixture", "Fixture", "EFI/Fixture", "EFI/Fixture/state.json",
                "fixture", "X", "Fixture", "12345678-9abc-4def-8123-456789abcdef").Write(path);
            Environment.SetEnvironmentVariable("ARCH_AB_PRODUCT_PROFILE", null);
            var command = OtaApplyCommand.CreateCommand(new ProcessCommandRunner());
            Assert.IsEmpty(command.Parse(["unused.tar.gz", "--product-profile", path]).Errors);
            Assert.IsNotEmpty(command.Parse(["unused.tar.gz"]).Errors);
            Assert.IsNotEmpty(command.Parse(["unused.tar.gz", "--product-profile", path + ".missing"]).Errors);

            Environment.SetEnvironmentVariable("ARCH_AB_PRODUCT_PROFILE", path);
            Assert.IsEmpty(command.Parse(["unused.tar.gz"]).Errors);
            Environment.SetEnvironmentVariable("ARCH_AB_PRODUCT_PROFILE", path + ".missing");
            Assert.IsEmpty(command.Parse(["unused.tar.gz", "--product-profile", path]).Errors);
        }
        finally
        {
            Environment.SetEnvironmentVariable("ARCH_AB_PRODUCT_PROFILE", previous);
            if (Directory.Exists(root))
            {
                Directory.Delete(root, recursive: true);
            }
        }
    }

    [TestMethod]
    public void Caddy_Configuration_Requires_Explicit_Safe_Product_Values()
    {
        var text = CaddyTrustConfiguration.HttpSiteBlock("fixture.local", "/fixture-ca.crt");
        Assert.Contains("redir https://fixture.local{uri}", text);
        Assert.Contains("path /fixture-ca.crt", text);
        Assert.ThrowsExactly<InvalidOperationException>(() =>
            CaddyTrustConfiguration.HttpSiteBlock("fixture.local\n}", "/fixture-ca.crt"));
        Assert.ThrowsExactly<InvalidOperationException>(() =>
            CaddyTrustConfiguration.HttpSiteBlock("fixture.local", "/fixture-ca.crt\n}"));
    }
}
