using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace SkyCoopInstaller;

// Downloads a file in parallel byte ranges over separate HTTP/1.1 connections.
// Falls back to a single stream when the server ignores Range.
internal static class FastDownloader
{
    private const int MaxParts = 128;
    private const long MinPartSize = 256 * 1024;
    private const int MaxAttempts = 6;

    private static readonly Regex GitHubAsset = new(
        @"^https://github\.com/([^/]+)/([^/]+)/releases/download/([^/?#]+)/([^/?#]+)",
        RegexOptions.Compiled);

    private static readonly Regex NuGetPackage = new(
        @"^https://api\.nuget\.org/v3-flatcontainer/([^/]+)/([^/]+)/[^/]+\.nupkg$",
        RegexOptions.Compiled);

    private static readonly XNamespace ODataMeta = "http://schemas.microsoft.com/ado/2007/08/dataservices/metadata";
    private static readonly XNamespace OData = "http://schemas.microsoft.com/ado/2007/08/dataservices";

    private static readonly HttpClient Client = new(new SocketsHttpHandler
    {
        AllowAutoRedirect = false,
        AutomaticDecompression = DecompressionMethods.None,
        ConnectTimeout = TimeSpan.FromSeconds(20),
        PooledConnectionLifetime = TimeSpan.FromMinutes(10),
    })
    { Timeout = Timeout.InfiniteTimeSpan };

    private static readonly HttpClient ApiClient = new() { Timeout = TimeSpan.FromSeconds(20) };

    public static async Task DownloadFileAsync(string url, string destination, Action<int>? onProgress = null, Action<string>? onLog = null)
    {
        destination = Path.GetFullPath(destination);
        Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
        string partPath = destination + ".part";

        (Uri target, long? rangeSize) = await ResolveAsync(url, onLog);
        if (rangeSize is long size)
            await DownloadRangesAsync(target, partPath, size, onProgress);
        else
            await DownloadStreamAsync(target, partPath, onProgress);

        await VerifyChecksumAsync(url, partPath, onLog);
        File.Move(partPath, destination, true);
    }

    // Follows redirects once so every range goes straight to the final host.
    private static async Task<(Uri Target, long? RangeSize)> ResolveAsync(string url, Action<string>? onLog)
    {
        Exception? last = null;
        for (int attempt = 1; attempt <= MaxAttempts; attempt++)
        {
            try
            {
                var current = new Uri(url);
                for (int hop = 0; hop < 10; hop++)
                {
                    using var request = CreateRequest(current);
                    request.Headers.Range = new RangeHeaderValue(0, 0);
                    using var response = await Client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
                    if ((int)response.StatusCode is >= 300 and < 400 && response.Headers.Location != null)
                    {
                        current = response.Headers.Location.IsAbsoluteUri
                            ? response.Headers.Location
                            : new Uri(current, response.Headers.Location);
                        continue;
                    }
                    if (response.StatusCode == HttpStatusCode.PartialContent && response.Content.Headers.ContentRange?.Length is long size)
                        return (current, size);
                    response.EnsureSuccessStatusCode();
                    return (current, null);
                }
                throw new HttpRequestException($"Too many redirects while resolving {url}");
            }
            catch (Exception ex)
            {
                last = ex;
                if (attempt < MaxAttempts)
                {
                    onLog?.Invoke($"Retrying ({attempt}/{MaxAttempts - 1}) {url}: {ex.Message}");
                    await Task.Delay(TimeSpan.FromSeconds(2 * attempt));
                }
            }
        }
        throw new HttpRequestException($"Failed to reach {url}", last);
    }

    private static HttpRequestMessage CreateRequest(Uri uri)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, uri)
        {
            Version = HttpVersion.Version11,
            VersionPolicy = HttpVersionPolicy.RequestVersionExact,
        };
        request.Headers.CacheControl = new CacheControlHeaderValue { NoCache = true };
        request.Headers.UserAgent.ParseAdd($"{BuildInfo.Name}/{BuildInfo.Version}");
        return request;
    }

    private static async Task DownloadRangesAsync(Uri target, string path, long size, Action<int>? onProgress)
    {
        int parts = (int)Math.Clamp((size + MinPartSize - 1) / MinPartSize, 1, MaxParts);
        long partSize = (size + parts - 1) / parts;
        long received = 0;
        int lastPercent = -1;

        using var file = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None, 64 * 1024);
        file.SetLength(size);

        var tasks = new List<Task>();
        for (long start = 0; start < size; start += partSize)
        {
            long from = start;
            long to = Math.Min(start + partSize, size) - 1;
            tasks.Add(Task.Run(() => DownloadRangeAsync(target, file, from, to, read =>
            {
                long done = Interlocked.Add(ref received, read);
                int percent = (int)(done * 100 / size);
                int previous = Interlocked.Exchange(ref lastPercent, percent);
                if (percent != previous)
                    onProgress?.Invoke(percent);
            })));
        }
        await Task.WhenAll(tasks);

        if (Interlocked.Read(ref received) != size)
            throw new IOException($"Downloaded {Interlocked.Read(ref received)} of {size} bytes from {target}");
    }

    private static async Task DownloadRangeAsync(Uri target, FileStream file, long from, long to, Action<int> onRead)
    {
        Exception? last = null;
        for (int attempt = 1; attempt <= MaxAttempts; attempt++)
        {
            try
            {
                using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(3));
                using var request = CreateRequest(target);
                request.Headers.Range = new RangeHeaderValue(from, to);
                using var response = await Client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
                if (response.StatusCode != HttpStatusCode.PartialContent)
                    throw new HttpRequestException($"Expected 206 for range {from}-{to}, got {(int)response.StatusCode}");
                var range = response.Content.Headers.ContentRange;
                if (range == null || range.From != from || range.To != to)
                    throw new IOException($"Server returned range {range?.From}-{range?.To} instead of {from}-{to}");

                await using var stream = await response.Content.ReadAsStreamAsync(timeout.Token);
                var buffer = new byte[80 * 1024];
                long position = from;
                while (true)
                {
                    int read = await stream.ReadAsync(buffer, timeout.Token);
                    if (read == 0)
                        break;
                    lock (file)
                    {
                        file.Position = position;
                        file.Write(buffer, 0, read);
                    }
                    position += read;
                    onRead(read);
                }
                if (position != to + 1)
                    throw new IOException($"Range {from}-{to} ended at {position}");
                return;
            }
            catch (Exception ex)
            {
                last = ex;
                if (attempt < MaxAttempts)
                    await Task.Delay(TimeSpan.FromSeconds(1 << Math.Min(attempt, 4)));
            }
        }
        throw new HttpRequestException($"Failed to download range {from}-{to} of {target}", last);
    }

    private static async Task DownloadStreamAsync(Uri target, string path, Action<int>? onProgress)
    {
        Exception? last = null;
        for (int attempt = 1; attempt <= MaxAttempts; attempt++)
        {
            try
            {
                using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(10));
                using var request = CreateRequest(target);
                using var response = await Client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
                response.EnsureSuccessStatusCode();
                long? size = response.Content.Headers.ContentLength;
                await using var stream = await response.Content.ReadAsStreamAsync(timeout.Token);
                using var file = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None, 64 * 1024, useAsync: true);
                var buffer = new byte[80 * 1024];
                long received = 0;
                int read;
                while ((read = await stream.ReadAsync(buffer, timeout.Token)) > 0)
                {
                    await file.WriteAsync(buffer.AsMemory(0, read), timeout.Token);
                    received += read;
                    if (size.HasValue && size.Value > 0)
                        onProgress?.Invoke((int)(received * 100 / size.Value));
                }
                return;
            }
            catch (Exception ex)
            {
                last = ex;
                if (attempt < MaxAttempts)
                    await Task.Delay(TimeSpan.FromSeconds(1 << Math.Min(attempt, 4)));
            }
        }
        throw new HttpRequestException($"Failed to download {target}", last);
    }

    private static async Task VerifyChecksumAsync(string url, string path, Action<string>? onLog)
    {
        var gitHub = GitHubAsset.Match(url);
        if (gitHub.Success)
        {
            await VerifyGitHubDigestAsync(gitHub, path, onLog);
            return;
        }
        var nuGet = NuGetPackage.Match(url);
        if (nuGet.Success)
            await VerifyNuGetDigestAsync(nuGet, path, onLog);
    }

    private static async Task VerifyGitHubDigestAsync(Match match, string path, Action<string>? onLog)
    {
        string assetName = Uri.UnescapeDataString(match.Groups[4].Value);
        string api = $"https://api.github.com/repos/{match.Groups[1].Value}/{match.Groups[2].Value}/releases/tags/{match.Groups[3].Value}";
        string? expected;
        try
        {
            using var response = await ApiClient.GetAsync(api);
            if (!response.IsSuccessStatusCode)
            {
                onLog?.Invoke($"Checksum skipped: GitHub API answered {(int)response.StatusCode}");
                return;
            }
            using var document = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
            expected = null;
            foreach (var asset in document.RootElement.GetProperty("assets").EnumerateArray())
            {
                if (asset.GetProperty("name").GetString() != assetName)
                    continue;
                if (asset.TryGetProperty("digest", out var digest))
                    expected = digest.GetString();
                break;
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            onLog?.Invoke($"Checksum skipped: GitHub API unreachable ({ex.Message})");
            return;
        }

        if (expected == null || !expected.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase))
        {
            onLog?.Invoke($"Checksum skipped: {assetName} has no published digest");
            return;
        }
        Compare(path, expected["sha256:".Length..], "SHA-256", assetName);
        onLog?.Invoke($"{assetName}: SHA-256 matches the release");
    }

    private static async Task VerifyNuGetDigestAsync(Match match, string path, Action<string>? onLog)
    {
        string packageId = match.Groups[1].Value;
        string version = match.Groups[2].Value;
        string v2 = $"https://www.nuget.org/api/v2/Packages(Id='{packageId}',Version='{version}')";
        string? expected;
        try
        {
            using var response = await ApiClient.GetAsync(v2);
            if (!response.IsSuccessStatusCode)
            {
                onLog?.Invoke($"Checksum skipped: nuget.org answered {(int)response.StatusCode} for {packageId} {version}");
                return;
            }
            XDocument document = XDocument.Load(await response.Content.ReadAsStreamAsync());
            expected = document.Root?.Element(ODataMeta + "properties")?.Element(OData + "PackageHash")?.Value;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Xml.XmlException)
        {
            onLog?.Invoke($"Checksum skipped: nuget.org unreachable for {packageId} {version} ({ex.Message})");
            return;
        }

        if (string.IsNullOrEmpty(expected))
        {
            onLog?.Invoke($"Checksum skipped: {packageId} {version} has no published hash");
            return;
        }
        Compare(path, Convert.ToHexString(Convert.FromBase64String(expected)), "SHA-512", $"{packageId}.{version}.nupkg");
        onLog?.Invoke($"{packageId}.{version}.nupkg: SHA-512 matches nuget.org");
    }

    private static void Compare(string path, string expectedHex, string algorithm, string fileName)
    {
        using HashAlgorithm hash = algorithm == "SHA-256" ? SHA256.Create() : SHA512.Create();
        using var stream = File.OpenRead(path);
        string actual = Convert.ToHexString(hash.ComputeHash(stream));
        if (!actual.Equals(expectedHex, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException($"{algorithm} mismatch for {fileName}: expected {expectedHex}, got {actual}");
    }
}
