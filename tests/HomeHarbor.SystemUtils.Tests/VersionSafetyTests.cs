using HomeHarbor.Tooling;

namespace HomeHarbor.SystemUtils.Tests;

[TestClass]
public sealed class VersionSafetyTests
{
    [TestMethod]
    [DataRow(".")]
    [DataRow("..")]
    [DataRow("../1.0")]
    [DataRow("1.0/..")]
    public void Version_Rejects_Directory_Selectors(string version)
        => Assert.IsFalse(SecurityGuards.IsSafeVersion(version));

    [TestMethod]
    [DataRow("1.2.3")]
    [DataRow("1.2.3-dev")]
    [DataRow("release_1")]
    public void Version_Accepts_Artifact_Names(string version)
        => Assert.IsTrue(SecurityGuards.IsSafeVersion(version));
}
