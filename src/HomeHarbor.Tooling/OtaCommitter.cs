using System.Text.Json;

namespace HomeHarbor.Tooling;

public sealed record OtaCommitOptions(
    string StateDir,
    string Esp,
    string BootEnv,
    string RunDir);

public static class OtaCommitter
{
    public static async Task<int> CommitAsync(
        OtaCommitOptions options,
        ICommandRunner runner,
        CancellationToken cancellationToken = default)
        => await CommitAsync(
            options,
            runner,
            ArchAbProductProfile.LoadConfigured(),
            cancellationToken);

    public static async Task<int> CommitAsync(
        OtaCommitOptions options,
        ICommandRunner runner,
        ArchAbProductProfile profile,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(runner);
        ArgumentNullException.ThrowIfNull(profile);
        profile = profile.Validate();
        _ = Directory.CreateDirectory(options.RunDir);
        var pending = Path.Combine(options.StateDir, "pending.json");
        if (!File.Exists(pending))
        {
            return 0;
        }

        using var doc = JsonDocument.Parse(await File.ReadAllTextAsync(pending, cancellationToken));
        var pendingProduct = JsonString(doc.RootElement, "productId");
        if (!string.IsNullOrWhiteSpace(pendingProduct) &&
            !string.Equals(pendingProduct, profile.Id, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"pending OTA product {pendingProduct} does not match runtime product {profile.Id}");
        }

        var active = BootEnvironment.Read(options.BootEnv);
        var activeBootSlot = GetBoot(active, profile.EnvironmentKey("BOOT_SLOT"));
        var activeRootSlot = GetBoot(active, profile.EnvironmentKey("SLOT"));
        var bootMatches = activeBootSlot == JsonString(doc.RootElement, "targetBootSlot");
        var rootMatches = activeRootSlot == JsonString(doc.RootElement, "targetRootSlot") &&
            GetBoot(active, profile.EnvironmentKey("ROOT_LOGICAL")) == JsonString(doc.RootElement, "rootLogical") &&
            GetBoot(active, profile.EnvironmentKey("ROOT_DESCRIPTOR_DIGEST")) == JsonString(doc.RootElement, "rootDescriptorDigest");
        var modulesMatches = GetBoot(active, profile.EnvironmentKey("MODULES_LOGICAL")) == JsonString(doc.RootElement, "modulesLogical") &&
            GetBoot(active, profile.EnvironmentKey("MODULES_DESCRIPTOR_DIGEST")) == JsonString(doc.RootElement, "modulesDescriptorDigest");
        var firmwareMatches = GetBoot(active, profile.EnvironmentKey("FIRMWARE_LOGICAL")) == JsonString(doc.RootElement, "firmwareLogical") &&
            GetBoot(active, profile.EnvironmentKey("FIRMWARE_DESCRIPTOR_DIGEST")) == JsonString(doc.RootElement, "firmwareDescriptorDigest");
        var vbmetaMatches = GetBoot(active, profile.EnvironmentKey("VBMETA_PARTITION")) == JsonString(doc.RootElement, "vbmetaPartition") &&
            GetBoot(active, profile.EnvironmentKey("VBMETA_DIGEST")) == JsonString(doc.RootElement, "vbmetaDigest");
        if (bootMatches && rootMatches && modulesMatches && firmwareMatches && vbmetaMatches &&
            !string.IsNullOrWhiteSpace(activeBootSlot))
        {
            BootState.SetDefault(options.Esp, profile, activeBootSlot, activeRootSlot);
            var targetRecoverySlot = JsonString(doc.RootElement, "targetRecoverySlot");
            if (!string.IsNullOrWhiteSpace(targetRecoverySlot))
            {
                BootState.SetRecovery(options.Esp, profile, targetRecoverySlot);
            }

            var committed = Path.Combine(options.StateDir, "last-committed.json");
            File.Move(pending, committed, overwrite: true);
            File.Copy(committed, Path.Combine(options.RunDir, "last-committed-ota"), overwrite: true);
        }

        return 0;
    }

    private static string? JsonString(JsonElement element, string name)
        => element.TryGetProperty(name, out var property) && property.ValueKind != JsonValueKind.Null
            ? property.ValueKind == JsonValueKind.String ? property.GetString() : property.ToString()
            : null;

    private static string GetBoot(IReadOnlyDictionary<string, string> values, string key)
        => values.TryGetValue(key, out var value) ? value : string.Empty;
}
