using System.Net;
using System.Text.Json;
using ByStemo.Scope.Core;

namespace ByStemo.Scope.Tests;

public class UpdateTests
{
    private static string Address(string tag, string file) => $"https://github.com/{Updates.Repository}/releases/download/{tag}/{file}";

    private static object Release(string tag, bool preview = false, bool draft = false, string file = "ByStemo.Scope-Setup.exe", string? address = null)
        => new { tag_name = tag, prerelease = preview, draft, assets = new[] { new { name = file, browser_download_url = address ?? Address(tag, file) } } };

    private static string? Newest(string current, params object[] releases)
        => Updates.Newest(JsonSerializer.Serialize(releases), Version.Parse(current))?.Version.ToString();

    [Fact]
    public void The_highest_version_wins_whatever_the_order()
        => Assert.Equal("1.10.0", Newest("1.2.0.0", Release("v1.9.0"), Release("v1.10"), Release("v1.3.1")));

    [Theory]
    [InlineData("1.2.0.0", "v1.2")]
    [InlineData("1.2.0.0", "v1.2.0")]
    [InlineData("1.3.0.0", "v1.2.9")]
    [InlineData("1.2.0.0", "prova")]
    public void Same_older_or_unreadable_versions_say_nothing(string current, string tag) => Assert.Null(Newest(current, Release(tag)));

    [Fact]
    public void Previews_are_offered_only_before_1_0()
    {
        Assert.Equal("0.4.0", Newest("0.3.0.0", Release("v0.4", preview: true)));
        Assert.Null(Newest("1.2.0.0", Release("v1.3", preview: true)));
    }

    [Fact]
    public void Drafts_and_releases_without_a_usable_installer_are_skipped()
    {
        Assert.Null(Newest("1.0.0.0", Release("v2", draft: true), Release("v2.1", file: "sorgenti.zip"), Release("v2.2", address: "https://example.com/Setup.exe")));
        Assert.Null(Newest("1.0.0.0", new { tag_name = "v3", prerelease = false, draft = false, assets = Array.Empty<object>() }));
        Assert.Equal("1.1.0", Newest("1.0.0.0", Release("v2", file: "altro.exe"), Release("v1.1")));
    }

    [Fact]
    public async Task It_asks_github_and_returns_the_installer()
    {
        var github = new Fake(HttpStatusCode.OK, JsonSerializer.Serialize(new[] { Release("v9.0") }));
        var update = await Updates.FindAsync(new Version(1, 0, 0), github);
        Assert.Equal(Address("v9.0", "ByStemo.Scope-Setup.exe"), update!.Installer.AbsoluteUri);
        Assert.Equal("api.github.com", github.Asked!.RequestUri!.Host);
        Assert.NotEmpty(github.Asked.Headers.UserAgent);
        await Assert.ThrowsAsync<HttpRequestException>(() => Updates.FindAsync(new Version(1, 0, 0), new Fake(HttpStatusCode.Forbidden, "{}")));
    }

    private sealed class Fake(HttpStatusCode status, string body) : HttpMessageHandler
    {
        public HttpRequestMessage? Asked { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken stop)
        {
            Asked = request;
            return Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body) });
        }
    }
}
