using VexaDesk;
using VexaDesk.Index;
using VexaDesk.Island;
using VexaDesk.Input;
using Xunit;

namespace VexaDesk.Tests;

public sealed class DeskLogicTests
{
    [Theory]
    [InlineData("chr", "Google Chrome")]
    [InlineData("cod", "Visual Studio Code")]
    [InlineData("vs c", "Visual Studio Code")]
    [InlineData("calc", "Calculadora")]
    public void FuzzyMatcherFindsApps(string query, string name)
    {
        Assert.True(FuzzyMatcher.Score(query, name) > int.MinValue);
    }

    [Fact]
    public void FuzzyMatcherRejectsNonSubsequences()
    {
        Assert.Equal(int.MinValue, FuzzyMatcher.Score("xyz", "Google Chrome"));
    }

    [Fact]
    public void FuzzyMatcherRanksWordStartAboveMidWord()
    {
        var start = FuzzyMatcher.Score("ch", "Chrome");
        var middle = FuzzyMatcher.Score("ch", "Search");
        Assert.True(start > middle);
    }

    [Fact]
    public void QueueServesHigherPriorityFirstAndKeepsCriticalUntilAcknowledged()
    {
        var queue = new IslandBannerQueue();
        queue.Enqueue(new IslandBanner(Guid.NewGuid(), BannerKind.Music, "music"));
        queue.Enqueue(new IslandBanner(Guid.NewGuid(), BannerKind.AgentError, "error"));
        queue.Enqueue(new IslandBanner(Guid.NewGuid(), BannerKind.CriticalAlert, "critical", Persistent: true));

        var first = queue.Next();
        Assert.NotNull(first);
        Assert.Equal(BannerKind.CriticalAlert, first!.Kind);
        queue.CompleteCurrent();
        Assert.Equal(BannerKind.CriticalAlert, queue.Current?.Kind);
        queue.CompleteCurrent(force: true);
        Assert.Equal(BannerKind.AgentError, queue.Current?.Kind);
        queue.CompleteCurrent();
        Assert.Equal(BannerKind.Music, queue.Current?.Kind);
    }

    [Fact]
    public void IdleDetectorEmitsOnceAfterActivityThenIdle()
    {
        var detector = new AgentIdleDetector();
        var t0 = DateTimeOffset.UtcNow;
        Assert.False(detector.Evaluate("claude-code", true, 25, t0, 20));
        Assert.False(detector.Evaluate("claude-code", true, 0, t0.AddSeconds(5), 20));
        Assert.False(detector.Evaluate("claude-code", true, 0, t0.AddSeconds(24), 20));
        Assert.True(detector.Evaluate("claude-code", true, 0, t0.AddSeconds(26), 20));
        Assert.False(detector.Evaluate("claude-code", true, 0, t0.AddSeconds(40), 20));
        Assert.False(detector.Evaluate("claude-code", true, 5, t0.AddSeconds(41), 20));
        Assert.False(detector.Evaluate("claude-code", true, 0, t0.AddSeconds(42), 20));
        Assert.True(detector.Evaluate("claude-code", true, 0, t0.AddSeconds(63), 20));
    }

    [Fact]
    public void PomodoroCompletesFocusAndBreak()
    {
        var timer = new PomodoroTimer(new DeskPomodoro { FocusMin = 1, BreakMin = 1, LongBreakMin = 2, Cycles = 4 });
        timer.Start();
        string? ended = null;
        for (var i = 0; i < 60; i++) ended = timer.Tick();
        Assert.Equal("Concentración", ended);
        Assert.True(timer.IsBreak);
        Assert.Equal(1, timer.CompletedFocus);
        for (var i = 0; i < 60; i++) ended = timer.Tick();
        Assert.Equal("Descanso", ended);
        Assert.False(timer.IsBreak);
        Assert.Equal(60, timer.RemainingSeconds);
    }

    [Fact]
    public void HotkeyParserAcceptsDefaultAndRejectsIncomplete()
    {
        Assert.True(HotkeyParser.TryParse("Ctrl+Alt+Space", out var mods, out var vk));
        Assert.Equal(0x20u, vk);
        Assert.True((mods & HotkeyParser.ModControl) != 0);
        Assert.False(HotkeyParser.TryParse("Space", out _, out _));
        Assert.True(HotkeyParser.TryParse("Ctrl+Alt+Shift+T", out _, out var t));
        Assert.Equal((uint)'T', t);
    }

    [Fact]
    public void DeskStateParsesConfigAndAgentEvents()
    {
        var state = new DeskState();
        using var configDoc = System.Text.Json.JsonDocument.Parse("""{"config":{"desk":{"enabled":true,"launcher":{"hotkey":"Ctrl+Alt+Space","favorites":[{"path":"a.lnk","aumid":"","name":"Chrome"}]}}}}""");
        state.HandleMessage("config.updated", configDoc.RootElement.GetProperty("config").ValueKind == System.Text.Json.JsonValueKind.Object
            ? System.Text.Json.JsonDocument.Parse("""{"config":{"desk":{"enabled":true,"launcher":{"hotkey":"Ctrl+Alt+Shift+K","favorites":[{"path":"a.lnk","aumid":"","name":"Chrome"}]}}}}""").RootElement
            : default);
        Assert.True(state.Desk.Enabled);
        Assert.Equal("Ctrl+Alt+Shift+K", state.Desk.Launcher.Hotkey);
        Assert.Single(state.Desk.Launcher.Favorites!);

        using var agentDoc = System.Text.Json.JsonDocument.Parse("""{"tool":"claude-code","status":"done","title":"Listo","message":"ok","estimated":true}""");
        state.HandleMessage("agent.event", agentDoc.RootElement);
        Assert.Single(state.AgentEvents);
        Assert.True(state.AgentEvents[0].Estimated);
    }
}
