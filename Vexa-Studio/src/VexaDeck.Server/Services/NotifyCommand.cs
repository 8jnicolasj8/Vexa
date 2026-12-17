using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace VexaDeck.Server.Services;

/// <summary>
/// <c>VexaStudio.exe notify --tool &lt;id&gt; --status &lt;done|error|waiting|info&gt; --title "…" --message "…"</c>
/// Reads the desktop token from disk and posts the event to the local Core.
/// If the Core is not running it fails silently with a non-zero exit code.
/// </summary>
internal static class NotifyCommand
{
    public static int Run(string[] args)
    {
        try
        {
            var options = Parse(args);
            if (!options.TryGetValue("tool", out var tool) || string.IsNullOrWhiteSpace(tool))
                tool = "generic";
            var status = options.TryGetValue("status", out var rawStatus) ? rawStatus.ToLowerInvariant() : "info";
            if (status is not ("done" or "error" or "waiting" or "info")) status = "info";
            var title = options.GetValueOrDefault("title", "");
            var message = options.GetValueOrDefault("message", "");

            var dataDir = ResolveDataDir(args);
            var tokens = new DeskTokenService(dataDir);
            var token = tokens.TryReadToken();
            if (string.IsNullOrWhiteSpace(token)) return 2;

            using var client = new HttpClient { Timeout = TimeSpan.FromMilliseconds(1500) };
            var baseUrl = Environment.GetEnvironmentVariable("VEXA_CORE_URL") ?? "http://127.0.0.1:47802";
            using var request = new HttpRequestMessage(HttpMethod.Post, baseUrl.TrimEnd('/') + "/api/desk/notify");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            request.Content = new StringContent(JsonSerializer.Serialize(new { tool, status, title, message }), Encoding.UTF8, "application/json");
            using var response = client.Send(request);
            return response.IsSuccessStatusCode ? 0 : 3;
        }
        catch
        {
            return 1;
        }
    }

    private static string ResolveDataDir(string[] args)
    {
        for (var i = 0; i < args.Length - 1; i++)
            if (args[i].Equals("--data-dir", StringComparison.OrdinalIgnoreCase))
                return Path.GetFullPath(args[i + 1]);
        return DataDirectory.Resolve(args);
    }

    private static Dictionary<string, string> Parse(string[] args)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < args.Length; i++)
        {
            if (!args[i].StartsWith("--", StringComparison.Ordinal)) continue;
            var key = args[i][2..];
            if (i + 1 < args.Length && !args[i + 1].StartsWith("--", StringComparison.Ordinal))
            {
                result[key] = args[i + 1];
                i++;
            }
            else result[key] = "true";
        }
        return result;
    }
}
