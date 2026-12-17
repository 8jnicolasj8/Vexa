using System.Net;
using System.Net.Http.Headers;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using VexaDeck.Server.Hosting;
using VexaDeck.Server.Services;
using Xunit;

namespace VexaDeck.Tests;

public sealed class DeskTests
{
    [Fact]
    public void TokenIsRandomProtectedAndRotatable()
    {
        var dir = Path.Combine(Path.GetTempPath(), "vexa-desk-test-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var tokens = new DeskTokenService(dir);
            var first = tokens.EnsureToken();
            Assert.True(first.Length >= 32);
            Assert.True(tokens.Verify(first));
            Assert.False(tokens.Verify(first + "x"));
            Assert.False(tokens.Verify(null));
            Assert.True(File.Exists(Path.Combine(dir, "desk.token")));
            // config.json is never created by the token service.
            Assert.False(File.Exists(Path.Combine(dir, "config.json")));

            var rotated = tokens.Rotate();
            Assert.NotEqual(first, rotated);
            Assert.False(tokens.Verify(first));
            Assert.True(tokens.Verify(rotated));
            Assert.Equal(rotated, new DeskTokenService(dir).TryReadToken());
        }
        finally { Directory.Delete(dir, recursive: true); }
    }

    [Fact]
    public void TaskbarRecoveryReadsTheCamelCaseFileWrittenByVexaDesk()
    {
        var dir = Path.Combine(Path.GetTempPath(), "vexa-desk-test-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            File.WriteAllText(TaskbarRecovery.RecoveryPath(dir), "{\"originallyVisible\":true,\"left\":0,\"top\":766,\"width\":1366,\"height\":48}");
            var state = TaskbarRecovery.ReadState(dir);
            Assert.NotNull(state);
            Assert.True(state!.OriginallyVisible);
            Assert.Equal(766, state.Top);
            Assert.Equal(1366, state.Width);
        }
        finally { Directory.Delete(dir, recursive: true); }
    }

    [Fact]
    public void CalendarEventsAreParsedFromGoogleShape()
    {
        const string json = """
        {
          "items": [
            { "id": "1", "summary": "Reunión", "start": { "dateTime": "2026-12-17T15:00:00-03:00" }, "end": { "dateTime": "2026-12-17T16:00:00-03:00" }, "location": "Sala" },
            { "id": "2", "summary": "Feriado", "start": { "date": "2026-12-25" }, "end": { "date": "2026-12-26" } }
          ]
        }
        """;
        var events = CalendarService.ParseEvents(json);
        Assert.Equal(2, events.Count);
        Assert.Equal("Reunión", events[0].Title);
        Assert.Equal(15, events[0].Start.Hour);
        Assert.Equal("Sala", events[0].Location);
        Assert.Equal(25, events[1].Start.Day);
    }

    [Fact]
    public async Task DeskApiRequiresTokenAndNotifyReachesDeskSocket()
    {
        var dir = Path.Combine(Path.GetTempPath(), "vexa-desk-api-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        LocalServer? server = null;
        try
        {
            server = new LocalServer(dir, httpPort: 47891, httpsPort: 47890, studioPort: 47892);
            await server.StartAsync();
            Environment.SetEnvironmentVariable("VEXA_CORE_URL", "http://127.0.0.1:47892");

            using var http = new HttpClient { BaseAddress = new Uri("http://127.0.0.1:47892"), Timeout = TimeSpan.FromSeconds(5) };
            var unauthorized = await http.GetAsync("/api/desk/config");
            Assert.Equal(HttpStatusCode.Unauthorized, unauthorized.StatusCode);

            var token = new DeskTokenService(dir).EnsureToken();
            using var request = new HttpRequestMessage(HttpMethod.Get, "/api/desk/config");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            var authorized = await http.SendAsync(request);
            Assert.Equal(HttpStatusCode.OK, authorized.StatusCode);
            using var configDoc = JsonDocument.Parse(await authorized.Content.ReadAsStringAsync());
            Assert.True(configDoc.RootElement.TryGetProperty("config", out var config));
            Assert.True(config.TryGetProperty("desk", out _));

            using var socket = new ClientWebSocket();
            socket.Options.SetRequestHeader("Authorization", $"Bearer {token}");
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            await socket.ConnectAsync(new Uri("ws://127.0.0.1:47892/desk"), timeout.Token);

            // Emula exactamente lo que hace `VexaStudio.exe notify`.
            var notifyExit = NotifyCommand.Run(["notify", "--data-dir", dir, "--tool", "claude-code", "--status", "done", "--title", "Listo", "--message", "terminado"]);
            Assert.Equal(0, notifyExit);

            var buffer = new byte[16 * 1024];
            var foundAgentEvent = false;
            for (var i = 0; i < 12 && !foundAgentEvent; i++)
            {
                using var message = new MemoryStream();
                WebSocketReceiveResult result;
                do
                {
                    result = await socket.ReceiveAsync(buffer, timeout.Token);
                    message.Write(buffer, 0, result.Count);
                } while (!result.EndOfMessage);
                var text = Encoding.UTF8.GetString(message.ToArray());
                using var doc = JsonDocument.Parse(text);
                if (doc.RootElement.TryGetProperty("t", out var t) && t.GetString() == "agent.event")
                {
                    var data = doc.RootElement.GetProperty("d");
                    Assert.Equal("claude-code", data.GetProperty("tool").GetString());
                    Assert.Equal("done", data.GetProperty("status").GetString());
                    Assert.Equal("Listo", data.GetProperty("title").GetString());
                    foundAgentEvent = true;
                }
            }
            Assert.True(foundAgentEvent, "El aviso de `vexa notify` no llegó al WebSocket /desk.");
        }
        finally
        {
            Environment.SetEnvironmentVariable("VEXA_CORE_URL", null);
            if (server is not null)
            {
                try { await server.StopAsync(); } catch { }
                try { await server.DisposeAsync(); } catch { }
            }
            try { Directory.Delete(dir, recursive: true); } catch { }
        }
    }
}
