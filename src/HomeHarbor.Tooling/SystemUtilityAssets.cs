namespace HomeHarbor.Tooling;

public static class SystemUtilityAssets
{
    public const string RootEnvironmentVariable = "ARCH_AB_SYSTEM_UTILS_ROOT";

    public static string ResolveRoot(string consumerRoot)
    {
        var configured = Env.Optional(RootEnvironmentVariable);
        if (!string.IsNullOrWhiteSpace(configured))
        {
            return RequireRoot(configured, RootEnvironmentVariable);
        }

        var root = Path.GetFullPath(consumerRoot);
        var candidates = new[]
        {
            Path.Combine(root, "tools", "system-build", "external", "system-utils"),
            Path.Combine(root, "tools", "system-utils"),
            Path.Combine(root, "external", "system-utils"),
            root
        };
        foreach (var candidate in candidates)
        {
            if (IsRoot(candidate))
            {
                return Path.GetFullPath(candidate);
            }
        }

        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current is not null)
        {
            if (IsRoot(current.FullName))
            {
                return current.FullName;
            }

            current = current.Parent;
        }

        throw new DirectoryNotFoundException(
            "system-utils checkout not found; initialize recursive submodules or set " +
            RootEnvironmentVariable + ".");
    }

    public static string RequireAsset(string consumerRoot, params string[] relativePath)
    {
        var root = ResolveRoot(consumerRoot);
        var path = Path.GetFullPath(Path.Combine([root, .. relativePath]));
        if (!SecurityGuards.IsInsideDirectory(path, root) || !File.Exists(path))
        {
            throw new FileNotFoundException("system-utils asset not found", path);
        }

        return path;
    }

    private static string RequireRoot(string path, string label)
    {
        var fullPath = Path.GetFullPath(path);
        if (!IsRoot(fullPath))
        {
            throw new DirectoryNotFoundException(label + " is not a system-utils checkout: " + fullPath);
        }

        return fullPath;
    }

    private static bool IsRoot(string path)
        => Directory.Exists(path) &&
           File.Exists(Path.Combine(path, "boot", "avb", "homeharbor-avb.c")) &&
           File.Exists(Path.Combine(path, "boot", "init", "homeharbor-verity.c")) &&
           File.Exists(Path.Combine(path, "src", "HomeHarbor.Tooling", "HomeHarbor.Tooling.csproj"));
}
