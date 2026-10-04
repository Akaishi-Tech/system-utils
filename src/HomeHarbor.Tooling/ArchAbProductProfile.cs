using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace HomeHarbor.Tooling;

/// <summary>
/// Product-specific names used by the reusable Arch A/B boot and update code.
/// Callers must supply a profile or configure ARCH_AB_PRODUCT_PROFILE.
/// </summary>
public sealed partial record ArchAbProductProfile(
    string Id,
    string DisplayName,
    string EfiDirectory,
    string BootStatePath,
    string KernelParameterPrefix,
    string EnvironmentPrefix,
    string EfiVariablePrefix,
    string EfiVendorGuid)
{
    public string? PackagePrefix { get; init; }

    [JsonIgnore]
    public string RuntimePrefix => PackagePrefix ?? Id;

    public static ArchAbProductProfile HomeHarbor { get; } = new(
        "homeharbor",
        "HomeHarbor",
        "EFI/HomeHarbor",
        "EFI/HomeHarbor/boot_state.json",
        "homeharbor",
        "HOMEHARBOR",
        "HomeHarbor",
        EfiBootVariables.VendorGuid);

    public static ArchAbProductProfile LoadConfigured()
    {
        var path = Environment.GetEnvironmentVariable("ARCH_AB_PRODUCT_PROFILE");
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new InvalidOperationException(
                "an explicit Arch A/B product profile is required; pass a profile or set ARCH_AB_PRODUCT_PROFILE");
        }

        return Load(path);
    }

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        WriteIndented = true
    };

    [GeneratedRegex("^[a-z0-9][a-z0-9._-]{0,63}$")]
    private static partial Regex SafeIdPattern();

    [GeneratedRegex("^[A-Za-z0-9@._+-]+$")]
    private static partial Regex SafeRuntimePrefixPattern();

    [GeneratedRegex("^[A-Za-z][A-Za-z0-9]{0,63}$")]
    private static partial Regex SafeVariablePrefixPattern();

    [GeneratedRegex("^[A-Z][A-Z0-9_]{0,63}$")]
    private static partial Regex SafeEnvironmentPrefixPattern();

    [GeneratedRegex("^[a-z][a-z0-9._-]{0,63}$")]
    private static partial Regex SafeKernelPrefixPattern();

    [GeneratedRegex("^[A-Z][A-Z0-9_]{0,95}$")]
    private static partial Regex SafeEnvironmentSuffixPattern();

    [GeneratedRegex("^[a-z][a-z0-9_]{0,95}$")]
    private static partial Regex SafeKernelSuffixPattern();

    public static ArchAbProductProfile Load(string path)
    {
        if (!File.Exists(path))
        {
            throw new FileNotFoundException("Arch A/B product profile not found", path);
        }

        using var stream = File.OpenRead(path);
        var profile = JsonSerializer.Deserialize<ArchAbProductProfile>(stream, JsonOptions)
            ?? throw new InvalidOperationException("Arch A/B product profile is empty: " + path);
        return profile.Validate();
    }

    public void Write(string path)
        => FileWrites.AtomicWriteText(
            path,
            JsonSerializer.Serialize(Validate(), JsonOptions) + "\n",
            0644);

    public ArchAbProductProfile Validate()
    {
        if (!SafeIdPattern().IsMatch(Id ?? string.Empty))
        {
            throw new InvalidOperationException("product id must be a safe lowercase token");
        }
        if (PackagePrefix is not null &&
            (PackagePrefix is "." or ".." || !SafeRuntimePrefixPattern().IsMatch(PackagePrefix)))
        {
            throw new InvalidOperationException("packagePrefix must be a safe package and runtime path token");
        }
        if (string.IsNullOrWhiteSpace(DisplayName) || DisplayName.Any(character => char.IsControl(character)))
        {
            throw new InvalidOperationException("product displayName must be printable text");
        }
        _ = NormalizeRelativePath(EfiDirectory, "efiDirectory");
        var bootStatePath = NormalizeRelativePath(BootStatePath, "bootStatePath");
        var efiDirectory = NormalizeRelativePath(EfiDirectory, "efiDirectory");
        if (!bootStatePath.StartsWith(efiDirectory + "/", StringComparison.Ordinal))
        {
            throw new InvalidOperationException("bootStatePath must be inside efiDirectory");
        }
        if (!SafeKernelPrefixPattern().IsMatch(KernelParameterPrefix ?? string.Empty))
        {
            throw new InvalidOperationException("kernelParameterPrefix must be a safe lowercase token");
        }
        if (!SafeEnvironmentPrefixPattern().IsMatch(EnvironmentPrefix ?? string.Empty))
        {
            throw new InvalidOperationException("environmentPrefix must be uppercase letters, numbers, or underscore");
        }
        if (!SafeVariablePrefixPattern().IsMatch(EfiVariablePrefix ?? string.Empty))
        {
            throw new InvalidOperationException("efiVariablePrefix must be an alphanumeric identifier");
        }
        if (!Guid.TryParse(EfiVendorGuid, out _))
        {
            throw new InvalidOperationException("efiVendorGuid must be a GUID");
        }

        return this;
    }

    public string BootStatePathForEsp(string espPath)
        => Path.Combine(
            Path.GetFullPath(espPath),
            NormalizeRelativePath(BootStatePath, "bootStatePath")
                .Replace('/', Path.DirectorySeparatorChar));

    public string EfiVariableName(string suffix)
    {
        if (string.IsNullOrWhiteSpace(suffix) || suffix.Any(character => !char.IsAsciiLetterOrDigit(character)))
        {
            throw new ArgumentException("EFI variable suffix must be alphanumeric", nameof(suffix));
        }

        return EfiVariablePrefix + suffix;
    }

    public string FullEfiVariableName(string suffix)
        => EfiVendorGuid.ToLowerInvariant() + "-" + EfiVariableName(suffix);

    public string EnvironmentKey(string suffix)
    {
        if (string.IsNullOrWhiteSpace(suffix) || !SafeEnvironmentSuffixPattern().IsMatch(suffix))
        {
            throw new ArgumentException("environment key suffix must be uppercase letters, numbers, or underscore", nameof(suffix));
        }

        return EnvironmentPrefix + "_" + suffix;
    }

    public string KernelArgument(string suffix)
    {
        if (string.IsNullOrWhiteSpace(suffix) || !SafeKernelSuffixPattern().IsMatch(suffix))
        {
            throw new ArgumentException("kernel argument suffix must be lowercase letters, numbers, or underscore", nameof(suffix));
        }

        return KernelParameterPrefix + "." + suffix;
    }

    public string CanonicalSelectorFileName => EfiVariablePrefix + "Boot.efi";

    public string CanonicalSelectorPathForEsp(string espPath)
        => Path.Combine(
            Path.GetFullPath(espPath),
            NormalizeRelativePath(EfiDirectory, "efiDirectory")
                .Replace('/', Path.DirectorySeparatorChar),
            CanonicalSelectorFileName);

    public string DataCrypttabName => RuntimePrefix + "-data";

    private static string NormalizeRelativePath(string? value, string name)
    {
        var path = value?.Trim().Replace('\\', '/');
        if (string.IsNullOrWhiteSpace(path) ||
            path[0] == '/' ||
            path[^1] == '/' ||
            path.Contains("//", StringComparison.Ordinal) ||
            path.Split('/').Any(segment => segment is "." or ".." || segment.Length == 0 || segment.Any(char.IsControl)))
        {
            throw new InvalidOperationException(name + " must be a safe relative path");
        }

        return path;
    }
}
