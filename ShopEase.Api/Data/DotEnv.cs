namespace ShopEase.Api.Data;

internal static class DotEnv
{
    public static void Load()
    {
        foreach (string start in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
        {
            if (TryLoadFrom(start))
            {
                return;
            }
        }
    }

    private static bool TryLoadFrom(string startDirectory)
    {
        string? directory = startDirectory;
        while (!string.IsNullOrWhiteSpace(directory))
        {
            string candidate = Path.Combine(directory, ".env");
            if (File.Exists(candidate))
            {
                Apply(candidate);
                return true;
            }

            directory = Directory.GetParent(directory)?.FullName;
        }

        return false;
    }

    private static void Apply(string path)
    {
        foreach (string rawLine in File.ReadAllLines(path))
        {
            string line = rawLine.Trim();
            if (line.Length == 0 || line.StartsWith('#') || !line.Contains('='))
            {
                continue;
            }

            int separator = line.IndexOf('=');
            string key = line[..separator].Trim();
            string value = line[(separator + 1)..].Trim().Trim('"');
            if (key.Length == 0 || !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(key)))
            {
                continue;
            }

            Environment.SetEnvironmentVariable(key, value);
        }
    }
}
