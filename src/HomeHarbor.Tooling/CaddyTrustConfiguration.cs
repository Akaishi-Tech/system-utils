namespace HomeHarbor.Tooling;

public static class CaddyTrustConfiguration
{
    public static string ControlPlaneHostname => RequireSetting("ARCH_AB_CONTROL_HOSTNAME");
    public static string CertificateDownloadPath => RequireSetting("ARCH_AB_CA_DOWNLOAD_PATH");
    public static string CertificateDownloadUrl => "http://" + ControlPlaneHostname + CertificateDownloadPath;
    public const string RootCertificateDirectory = "/var/lib/caddy/pki/authorities/local";
    public const string RootCertificatePath = RootCertificateDirectory + "/root.crt";

    public static string HttpSiteBlock()
        => HttpSiteBlock(ControlPlaneHostname, CertificateDownloadPath);

    public static string HttpSiteBlock(string hostname, string certificatePath)
    {
        if (Uri.CheckHostName(hostname) == UriHostNameType.Unknown || hostname.Contains(':') ||
            !certificatePath.StartsWith('/') || certificatePath.Length < 2 ||
            certificatePath.Skip(1).Any(character => !char.IsAsciiLetterOrDigit(character) && character is not ('-' or '_' or '.')))
        {
            throw new InvalidOperationException("Caddy trust configuration requires a hostname and a safe certificate download path");
        }
        return $$"""
            :80 {
                @archAbCa path {{certificatePath}}
                handle @archAbCa {
                    root * {{RootCertificateDirectory}}
                    rewrite * /root.crt
                    header Content-Type application/x-x509-ca-cert
                    header Content-Disposition "attachment; filename={{certificatePath[1..]}}"
                    file_server
                }
                handle {
                    redir https://{{hostname}}{uri} permanent
                }
            }
            """.Replace("            ", string.Empty, StringComparison.Ordinal);
    }

    private static string RequireSetting(string name)
        => Environment.GetEnvironmentVariable(name) is { Length: > 0 } value
            ? value
            : throw new InvalidOperationException(name + " is required by the consumer Caddy configuration");
}
