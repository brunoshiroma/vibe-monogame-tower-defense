using System.Reflection;

namespace TowerDefense;

public static class BuildInfo
{
    static readonly Assembly AppAssembly = typeof(TowerDefenseGame).Assembly;

    public static string Version => Metadata("GameVersion");
    public static string BuildDateUtc => Metadata("BuildDateUtc");

    static string Metadata(string key) =>
        AppAssembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .FirstOrDefault(attribute => attribute.Key == key)?.Value ?? "UNKNOWN";
}
