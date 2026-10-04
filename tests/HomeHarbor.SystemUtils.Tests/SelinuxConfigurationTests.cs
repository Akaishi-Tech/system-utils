using System.Text.Json;
using HomeHarbor.Tooling;

namespace HomeHarbor.SystemUtils.Tests;

[TestClass]
public sealed class SelinuxConfigurationTests
{
    [TestMethod]
    public void Immutable_Seed_Uses_Consumer_Policy_And_Path()
    {
        var root = CreateRoot();
        try
        {
            var store = Directory.CreateDirectory(Path.Combine(root, "var", "lib", "selinux", "fixture-policy")).FullName;
            File.WriteAllText(Path.Combine(store, "policy"), "fixture module contents");
            var digest = SelinuxPolicyStoreSynchronizer.PrepareImmutableSeed(
                root, "fixture-policy", "/usr/lib/fixture/policy-store");
            var seed = Path.Combine(root, "usr", "lib", "fixture", "policy-store");
            Assert.IsFalse(Directory.Exists(store));
            Assert.AreEqual("fixture module contents", File.ReadAllText(Path.Combine(seed, "policy")));
            Assert.AreEqual(digest, SelinuxPolicyStoreSynchronizer.RequireValidSeed(seed));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [TestMethod]
    [DataRow("../escape", "/usr/lib/fixture/policy-store")]
    [DataRow("fixture", "/usr/../etc/policy-store")]
    [DataRow("fixture", "/var/lib/selinux/fixture")]
    public void Immutable_Seed_Rejects_Unsafe_Consumer_Paths(string policyType, string seedPath)
        => Assert.ThrowsExactly<InvalidOperationException>(() =>
            SelinuxPolicyStoreSynchronizer.PrepareImmutableSeed("/unused", policyType, seedPath));

    [TestMethod]
    public void Immutable_Seed_Rejects_Symbolic_Parent_Before_Changing_Files()
    {
        var root = CreateRoot();
        try
        {
            var outside = Directory.CreateDirectory(Path.Combine(root, "outside")).FullName;
            File.WriteAllText(Path.Combine(outside, "sentinel"), "keep");
            Directory.CreateSymbolicLink(Path.Combine(root, "usr"), outside);
            Assert.ThrowsExactly<InvalidOperationException>(() =>
                SelinuxPolicyStoreSynchronizer.PrepareImmutableSeed(root, "fixture", "/usr/lib/seed"));
            Assert.AreEqual("keep", File.ReadAllText(Path.Combine(outside, "sentinel")));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [TestMethod]
    public void Runtime_Configuration_Has_No_Product_Fallback()
    {
        var root = CreateRoot();
        try
        {
            Assert.ThrowsExactly<DirectoryNotFoundException>(() => SelinuxRuntimeConfiguration.Load(root));
            var configuration = new SelinuxRuntimeConfiguration("fixture", "/usr/lib/fixture/store", "/fixture-data",
                [new SelinuxRequiredDirectory("/var/lib/fixture", "0750", "root", "fixture")]);
            var path = Path.Combine(root, "etc", "arch-ab", "selinux-runtime.json");
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, JsonSerializer.Serialize(configuration));
            var loaded = SelinuxRuntimeConfiguration.Load(root);
            Assert.AreEqual("fixture", loaded.PolicyType);
            Assert.AreEqual("/var/lib/fixture", loaded.RequiredDirectories[0].Path);
            Assert.ThrowsExactly<InvalidOperationException>(() => (configuration with { RequiredDirectories = [] }).Validate());
            Assert.ThrowsExactly<InvalidOperationException>(() => (configuration with { DataRootPath = "/" }).Validate());
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    private static string CreateRoot()
        => Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "arch-ab-selinux-test-" + Guid.NewGuid().ToString("N"))).FullName;
}
