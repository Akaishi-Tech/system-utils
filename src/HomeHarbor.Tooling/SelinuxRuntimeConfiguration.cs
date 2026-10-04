using System.Text.Json;

namespace HomeHarbor.Tooling;

public sealed record SelinuxRequiredDirectory(string Path, string Mode, string Owner, string Group);
public sealed record SelinuxManagedPath(string Path, bool Required = false);

/// <summary>Consumer-owned SELinux runtime paths and directory requirements.</summary>
public sealed record SelinuxRuntimeConfiguration(
    string PolicyType,
    string ImmutableSeedPath,
    string DataRootPath,
    IReadOnlyList<SelinuxRequiredDirectory> RequiredDirectories,
    IReadOnlyList<SelinuxManagedPath>? ManagedPaths = null,
    IReadOnlyList<string>? DataManagedPaths = null)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public const string FilePath = "/etc/arch-ab/selinux-runtime.json";

    public static SelinuxRuntimeConfiguration Load(string root = "/")
    {
        var path = Path.Combine(Path.GetFullPath(root), FilePath.TrimStart('/'));
        _ = RootPathGuard.RequireNoSymlinkComponents(path, "SELinux runtime configuration");
        using var stream = File.OpenRead(path);
        return (JsonSerializer.Deserialize<SelinuxRuntimeConfiguration>(stream, JsonOptions)
            ?? throw new InvalidOperationException("SELinux runtime configuration is empty: " + path)).Validate();
    }

    public SelinuxRuntimeConfiguration Validate()
    {
        RequirePolicyType(PolicyType);
        RequireAbsolutePath(ImmutableSeedPath, nameof(ImmutableSeedPath));
        RequireAbsolutePath(DataRootPath, nameof(DataRootPath));
        if (!ImmutableSeedPath.StartsWith("/usr/", StringComparison.Ordinal))
        {
            throw new InvalidOperationException("SELinux immutable seed must be below /usr");
        }
        if (RequiredDirectories is null || RequiredDirectories.Count == 0)
        {
            throw new InvalidOperationException("SELinux runtime configuration must declare required directories");
        }
        foreach (var directory in RequiredDirectories)
        {
            ArgumentNullException.ThrowIfNull(directory);
            RequireAbsolutePath(directory.Path, "SELinux required directory");
            if (directory.Mode is null || directory.Mode.Length is < 3 or > 4 ||
                directory.Mode.Any(character => character is < '0' or > '7') ||
                string.IsNullOrWhiteSpace(directory.Owner) || string.IsNullOrWhiteSpace(directory.Group))
            {
                throw new InvalidOperationException("SELinux required directories need an octal mode, owner and group");
            }
        }
        foreach (var managedPath in ManagedPaths ?? [])
        {
            ArgumentNullException.ThrowIfNull(managedPath);
            RequireAbsolutePath(managedPath.Path, "SELinux managed path");
        }
        foreach (var dataPath in DataManagedPaths ?? [])
        {
            RequireAbsolutePath(dataPath, "SELinux managed data path");
            if (!SecurityGuards.IsInsideDirectory(dataPath, DataRootPath))
            {
                throw new InvalidOperationException("SELinux managed data paths must stay inside the data root");
            }
        }
        return this;
    }

    internal static void RequirePolicyType(string policyType)
    {
        if (string.IsNullOrWhiteSpace(policyType) || policyType is "." or ".." ||
            policyType.Any(character => !char.IsAsciiLetterOrDigit(character) && character is not ('-' or '_' or '.')))
        {
            throw new InvalidOperationException("SELinux policy type must be a safe directory name");
        }
    }

    internal static void RequireAbsolutePath(string path, string label)
    {
        if (string.IsNullOrWhiteSpace(path) || !path.StartsWith('/') || path == "/" ||
            path.Contains('\\') || path.Split('/').Skip(1).Any(part => part is "" or "." or "..") ||
            path.Any(char.IsControl))
        {
            throw new InvalidOperationException(label + " must be an absolute path without traversal");
        }
    }
}
