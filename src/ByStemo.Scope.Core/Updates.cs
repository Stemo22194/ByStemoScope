using System.Text.Json;

namespace ByStemo.Scope.Core;

/// <summary>A version newer than the running one, with the address of its installer.</summary>
public record AppUpdate(Version Version, Uri Installer);

/// <summary>Looks among the releases published on GitHub. It sends nothing about the user or their work.</summary>
public static class Updates
{
    public const string Repository = "Stemo22194/ByStemoScope";

    public static async Task<AppUpdate?> FindAsync(Version current, HttpMessageHandler? handler = null)
    {
        using var client = new HttpClient(handler ?? new HttpClientHandler()) { Timeout = TimeSpan.FromSeconds(15) };
        // GitHub refuses requests without a name.
        client.DefaultRequestHeaders.UserAgent.ParseAdd("ByStemo-Scope");
        client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        return Newest(await client.GetStringAsync($"https://api.github.com/repos/{Repository}/releases?per_page=30"), current);
    }

    /// <summary>Null when the running version is already the newest one that can be installed.</summary>
    public static AppUpdate? Newest(string releases, Version current)
    {
        current = Three(current);
        using var json = JsonDocument.Parse(releases);
        AppUpdate? newest = null;
        foreach (var release in json.RootElement.EnumerateArray())
        {
            if (release.GetProperty("draft").GetBoolean()) continue;
            // Before 1.0 every release is a preview; from then on previews are not for everyone.
            if (release.GetProperty("prerelease").GetBoolean() && current.Major > 0) continue;
            if (Read(release.GetProperty("tag_name").GetString()) is not { } version || version <= (newest?.Version ?? current)) continue;
            // Without its installer there is nothing to offer yet.
            if (Installer(release) is { } installer) newest = new(version, installer);
        }
        return newest;
    }

    private static Uri? Installer(JsonElement release)
    {
        foreach (var asset in release.GetProperty("assets").EnumerateArray())
        {
            var name = asset.GetProperty("name").GetString() ?? "";
            if (!name.Contains("Setup", StringComparison.OrdinalIgnoreCase) || !name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) continue;
            // Only this program's own downloads are ever opened.
            if (Uri.TryCreate(asset.GetProperty("browser_download_url").GetString(), UriKind.Absolute, out var address)
                && address.AbsoluteUri.StartsWith($"https://github.com/{Repository}/releases/download/", StringComparison.OrdinalIgnoreCase)) return address;
        }
        return null;
    }

    /// <summary>Reads "v1.2", "1.2.0" or "v2".</summary>
    private static Version? Read(string? tag)
    {
        var text = (tag ?? "").Trim().TrimStart('v', 'V');
        return Version.TryParse(text.Contains('.') ? text : text + ".0", out var version) ? Three(version) : null;
    }

    // 1.2 and 1.2.0.0 are the same version, but .NET orders them differently.
    private static Version Three(Version v) => new(v.Major, v.Minor, Math.Max(v.Build, 0));
}
