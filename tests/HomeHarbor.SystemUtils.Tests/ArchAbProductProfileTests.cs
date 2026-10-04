using HomeHarbor.Tooling;

namespace HomeHarbor.SystemUtils.Tests;

[TestClass]
public sealed class ArchAbProductProfileTests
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
    public void BootState_Uses_Profile_Path_And_Atomically_Clears_OneShot_On_Default()
    {
        var esp = Path.Combine(Path.GetTempPath(), "arch-ab-profile-" + Guid.NewGuid().ToString("N"));
        try
        {
            BootState.Initialize(esp, Breakwater);
            BootState.SetOneShot(esp, Breakwater, "B", "B");
            BootState.SetDefault(esp, Breakwater, "B", "A");

            var state = BootState.Read(esp, Breakwater);
            Assert.AreEqual("B", state.DefaultSlot);
            Assert.AreEqual("A", state.DefaultRootSlot);
            Assert.IsNull(state.NextSlot);
            Assert.IsNull(state.NextRootSlot);
            Assert.IsNull(state.NextMode);
            Assert.IsTrue(File.Exists(Path.Combine(esp, "EFI", "Breakwater", "boot_state.json")));
            Assert.IsFalse(File.Exists(Path.Combine(esp, "EFI", "HomeHarbor", "boot_state.json")));
        }
        finally
        {
            if (Directory.Exists(esp))
            {
                Directory.Delete(esp, recursive: true);
            }
        }
    }

    [TestMethod]
    public void Efi_Variable_Names_Are_Profile_Aware()
    {
        Assert.AreEqual(
            EfiBootVariables.VendorGuid + "-BreakwaterBootNext",
            Breakwater.FullEfiVariableName("BootNext"));
    }

    [TestMethod]
    public void Runtime_Prefix_RoundTrips_Separately_From_Product_Identity()
    {
        var path = Path.Combine(Path.GetTempPath(), "arch-ab-profile-" + Guid.NewGuid().ToString("N") + ".json");
        try
        {
            var product = Breakwater with { PackagePrefix = "bw-package" };
            product.Write(path);
            var loaded = ArchAbProductProfile.Load(path);
            Assert.AreEqual("breakwater", loaded.Id);
            Assert.AreEqual("bw-package", loaded.RuntimePrefix);
            Assert.AreEqual("bw-package-data", loaded.DataCrypttabName);
            Assert.AreEqual(Breakwater.EfiVariableName("BootNext"), loaded.EfiVariableName("BootNext"));
            Assert.DoesNotContain("runtimePrefix", File.ReadAllText(path));
            Assert.AreEqual("breakwater", Breakwater.RuntimePrefix);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [TestMethod]
    [DataRow("")]
    [DataRow(".")]
    [DataRow("..")]
    [DataRow("../escape")]
    [DataRow("bad prefix")]
    [DataRow("bad\\prefix")]
    public void Runtime_Prefix_Rejects_Unsafe_Path_Tokens(string prefix)
        => Assert.ThrowsExactly<InvalidOperationException>(() =>
            (Breakwater with { PackagePrefix = prefix }).Validate());

    [TestMethod]
    public void Kernel_Channel_Allows_Product_Defined_Safe_Channel()
    {
        Assert.AreEqual("network", KernelChannel.Require("NETWORK"));
        Assert.Throws<InvalidOperationException>(() => KernelChannel.Require("../../network"));
    }
}
