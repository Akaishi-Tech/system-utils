namespace HomeHarbor.Tooling;

public static class ContainerRuntimePaths
{
    public static string DefaultHome => "/var/lib/" + ArchAbProductProfile.LoadConfigured().RuntimePrefix + "-containers";
    public static string RootManagedQuadletDirectory => DefaultHome + "/.config/containers/systemd";
    public static string PodmanConfigHome => DefaultHome + "/.config/containers/runtime";
    public const string QuadletPodmanConfigEnvironment = "XDG_CONFIG_HOME=%h/.config/containers/runtime";
}
