namespace DokuFilesManager.API;

/// <summary>
/// Loads the .env file for local development, so the same file works for "dotnet run" and for
/// Docker. Looks in the current folder and its parents. Variables that are already set win.
/// </summary>
public static class DotEnv
{
    // Paths inside the container; docker-compose.yml sets them there.
    private static readonly string[] ContainerOnly = ["ASPNETCORE_ENVIRONMENT", "ASPNETCORE_HTTP_PORTS"];

    public static void Load()
    {
        var path = Find();
        if (path is null) return;

        foreach (var raw in File.ReadLines(path))
        {
            var line = raw.Trim();
            var split = line.IndexOf('=');
            if (split <= 0 || line.StartsWith('#')) continue;

            var key = line[..split].Trim();
            var value = line[(split + 1)..].Trim();

            if (value.Length >= 2 && (value[0] is '"' or '\'') && value[^1] == value[0])
                value = value[1..^1];

            if (value.Length == 0 || ContainerOnly.Contains(key)) continue;

            if (Environment.GetEnvironmentVariable(key) is null)
                Environment.SetEnvironmentVariable(key, value);
        }
    }

    private static string? Find()
    {
        for (var dir = new DirectoryInfo(Directory.GetCurrentDirectory()); dir is not null; dir = dir.Parent)
        {
            var candidate = Path.Combine(dir.FullName, ".env");
            if (File.Exists(candidate)) return candidate;

            // Stop at the project root, so that an unrelated .env further up is never read.
            if (File.Exists(Path.Combine(dir.FullName, "docker-compose.yml"))) return null;
        }

        return null;
    }
}
