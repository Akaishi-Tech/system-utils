using HomeHarbor.Tooling;

namespace HomeHarbor.SystemUtils.Tests;

[TestClass]
[DoNotParallelize]
public sealed class FileWritesTests
{
    [TestMethod]
    public async Task Managed_mode_writes_do_not_depend_on_Path_or_external_chmod()
    {
        if (!OperatingSystem.IsLinux() && !OperatingSystem.IsMacOS())
        {
            return;
        }

        var root = CreateTempDirectory();
        var originalPath = Environment.GetEnvironmentVariable("PATH");
        try
        {
            var fakeBin = Directory.CreateDirectory(Path.Combine(root, "fake-bin")).FullName;
            var marker = Path.Combine(root, "external-chmod-ran");
            var fakeChmod = Path.Combine(fakeBin, "chmod");
            await File.WriteAllTextAsync(
                fakeChmod,
                "#!/bin/sh\n: > \"" + marker + "\"\nexit 0\n");
            File.SetUnixFileMode(
                fakeChmod,
                UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            Environment.SetEnvironmentVariable("PATH", fakeBin);

            var syncFile = Path.Combine(root, "sync.txt");
            var asyncFile = Path.Combine(root, "async.txt");
            var privateDirectory = Path.Combine(root, "private");
            var copySource = Path.Combine(root, "copy-source.txt");
            var copyDestination = Path.Combine(root, "copy-destination.txt");

            FileWrites.AtomicWriteText(syncFile, "sync", 0644);
            await FileWrites.AtomicWriteTextAsync(asyncFile, "async", 0640);
            FileWrites.EnsureDirectory(privateDirectory, 0700);
            await File.WriteAllTextAsync(copySource, "copy");
            await FileWrites.CopyFileAsync(copySource, copyDestination, 0640);

            Assert.IsFalse(File.Exists(marker), "FileWrites must not execute chmod from PATH.");
            Assert.AreEqual("sync", await File.ReadAllTextAsync(syncFile));
            Assert.AreEqual("async", await File.ReadAllTextAsync(asyncFile));
            Assert.AreEqual("copy", await File.ReadAllTextAsync(copyDestination));
            Assert.AreEqual(Mode0644, File.GetUnixFileMode(syncFile));
            Assert.AreEqual(Mode0640, File.GetUnixFileMode(asyncFile));
            Assert.AreEqual(Mode0700, File.GetUnixFileMode(privateDirectory));
            Assert.AreEqual(Mode0640, File.GetUnixFileMode(copyDestination));
        }
        finally
        {
            Environment.SetEnvironmentVariable("PATH", originalPath);
            Directory.Delete(root, recursive: true);
        }
    }

    [TestMethod]
    public void Invalid_chmod_style_modes_are_rejected_before_mutation()
    {
        var root = CreateTempDirectory();
        try
        {
            foreach (var invalidMode in new[] { -1, 0078, 0680, 0788, 0800, 1000 })
            {
                var path = Path.Combine(root, "mode-" + invalidMode);
                _ = Assert.ThrowsExactly<ArgumentOutOfRangeException>(
                    () => FileWrites.EnsureDirectory(path, invalidMode));
                Assert.IsFalse(Directory.Exists(path));
            }
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    private static readonly UnixFileMode Mode0640 =
        UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead;

    private static readonly UnixFileMode Mode0644 =
        Mode0640 | UnixFileMode.OtherRead;

    private static readonly UnixFileMode Mode0700 =
        UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;

    private static string CreateTempDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), "file-writes-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }
}
