using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace GridLauncher
{
    internal enum UpdateState { Checking, Available, Current, Ahead, NoRelease, Unavailable }

    internal sealed record UpdateResult(UpdateState State, string Release = null, Uri Page = null);

    internal static class UpdateCheck
    {
        const string Endpoint = "https://api.github.com/repos/MarlooSA/GridLauncher/releases/latest";
        const string ReleasePage = "https://github.com/MarlooSA/GridLauncher/releases/tag/";
        static readonly HttpClient Client = CreateClient();
        static readonly Regex VersionTag = new Regex(
            @"^v?(?<core>[0-9]+\.[0-9]+(?:\.[0-9]+)?)(?:-(?<preview>[0-9A-Za-z-]+(?:\.[0-9A-Za-z-]+)*))?(?:\+[0-9A-Za-z.-]+)?$",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        static HttpClient CreateClient()
        {
            var client = new HttpClient { Timeout = TimeSpan.FromSeconds(8) };
            client.DefaultRequestHeaders.UserAgent.ParseAdd("GridLauncher");
            client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
            return client;
        }

        internal static async Task<UpdateResult> CheckAsync(string installed, HttpClient client = null)
        {
            try
            {
                using var response = await (client ?? Client).GetAsync(Endpoint).ConfigureAwait(false);
                if (response.StatusCode == HttpStatusCode.NotFound)
                    return new UpdateResult(UpdateState.NoRelease);
                response.EnsureSuccessStatusCode();
                using var content = await response.Content.ReadAsStreamAsync().ConfigureAwait(false);
                using var json = await JsonDocument.ParseAsync(content).ConfigureAwait(false);
                if (json.RootElement.ValueKind != JsonValueKind.Object ||
                    !json.RootElement.TryGetProperty("tag_name", out var tag) || tag.ValueKind != JsonValueKind.String)
                    return new UpdateResult(UpdateState.Unavailable);

                string release = tag.GetString()?.Trim();
                int? comparison = Compare(release, installed);
                if (comparison == null) return new UpdateResult(UpdateState.Unavailable);
                if (comparison > 0)
                    return new UpdateResult(UpdateState.Available, release, new Uri(ReleasePage + Uri.EscapeDataString(release)));
                return new UpdateResult(comparison == 0 ? UpdateState.Current : UpdateState.Ahead, release);
            }
            catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException)
            {
                return new UpdateResult(UpdateState.Unavailable);
            }
        }

        static int? Compare(string release, string installed)
        {
            var left = VersionTag.Match(release ?? "");
            var right = VersionTag.Match(installed ?? "");
            if (!left.Success || !right.Success ||
                !Version.TryParse(left.Groups["core"].Value, out var releaseVersion) ||
                !Version.TryParse(right.Groups["core"].Value, out var installedVersion))
                return null;

            // Treat short release tags such as v2.0 as equivalent to 2.0.0.
            if (releaseVersion.Build < 0) releaseVersion = new Version(releaseVersion.Major, releaseVersion.Minor, 0);
            if (installedVersion.Build < 0) installedVersion = new Version(installedVersion.Major, installedVersion.Minor, 0);
            int comparison = releaseVersion.CompareTo(installedVersion);
            if (comparison != 0) return comparison;

            var releasePreview = left.Groups["preview"];
            var installedPreview = right.Groups["preview"];
            if (!releasePreview.Success || !installedPreview.Success)
                return installedPreview.Success.CompareTo(releasePreview.Success);

            string[] leftParts = releasePreview.Value.Split('.');
            string[] rightParts = installedPreview.Value.Split('.');
            for (int i = 0; i < Math.Min(leftParts.Length, rightParts.Length); i++)
            {
                comparison = CompareIdentifier(leftParts[i], rightParts[i]);
                if (comparison != 0) return comparison;
            }
            return leftParts.Length.CompareTo(rightParts.Length);
        }

        static int CompareIdentifier(string left, string right)
        {
            bool leftNumeric = left.All(char.IsAsciiDigit);
            bool rightNumeric = right.All(char.IsAsciiDigit);
            if (leftNumeric != rightNumeric) return rightNumeric.CompareTo(leftNumeric);
            if (leftNumeric)
            {
                left = left.TrimStart('0');
                right = right.TrimStart('0');
                int byLength = left.Length.CompareTo(right.Length);
                if (byLength != 0) return byLength;
            }
            return string.CompareOrdinal(left, right);
        }
    }
}
