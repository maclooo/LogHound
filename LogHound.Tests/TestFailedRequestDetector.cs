using Xunit;

namespace LogHound.Tests;

public class TestFailedRequestDetector
{
    private static readonly DateTimeOffset T0 =
        new(2026, 12, 1, 10, 0, 0, TimeSpan.FromHours(3));

    private static LogEntry MakeLog(string ip, int sec, int status = 401) =>
        new()
        {
            Ip = ip,
            Time = T0.AddSeconds(sec),
            Status = status
        };

    [Fact]
    public void ExactThresholdInWindow_FindsIp()
    {
        var detector = new FailedRequestDetector();
        var entries = new List<LogEntry>();
        for (int i = 0; i < 5; i++)
            entries.Add(MakeLog("10.0.0.5", i));

        var findings = detector.Detect(entries, new HashSet<int> { 401 }, 5, TimeSpan.FromSeconds(10));

        var item = Assert.Single(findings);
        Assert.Equal("10.0.0.5", item.Ip);
        Assert.Equal(5, item.Count);
    }

    [Fact]
    public void OneLessThanThreshold_NoFinding()
    {
        var detector = new FailedRequestDetector();
        var entries = Enumerable.Range(0, 4).Select(i => MakeLog("10.0.0.5", i)).ToList();

        var findings = detector.Detect(entries, new HashSet<int> { 401 }, 5, TimeSpan.FromSeconds(10));

        Assert.Empty(findings);
    }

    [Fact]
    public void ConsecutiveEntriesWiderThanWindow_NoFinding()
    {
        var detector = new FailedRequestDetector();
        var entries = new[]
        {
            MakeLog("10.0.0.5", 0),
            MakeLog("10.0.0.5", 3),
            MakeLog("10.0.0.5", 6),
            MakeLog("10.0.0.5", 9),
            MakeLog("10.0.0.5", 12)
        };

        var findings = detector.Detect(entries, new HashSet<int> { 401 }, 5, TimeSpan.FromSeconds(10));

        Assert.Empty(findings);
    }

    [Fact]
    public void TwoIps_OnlyOneAttacks()
    {
        var detector = new FailedRequestDetector();
        var entries = new List<LogEntry>();
        for (int i = 0; i < 5; i++) entries.Add(MakeLog("192.168.0.10", i));
        for (int i = 0; i < 4; i++) entries.Add(MakeLog("192.168.0.20", i));

        var findings = detector.Detect(entries, new HashSet<int> { 401 }, 5, TimeSpan.FromSeconds(10));

        var item = Assert.Single(findings);
        Assert.Equal("192.168.0.10", item.Ip);
    }

    [Fact]
    public void UnsortedInputEntries_StillDetected()
    {
        var detector = new FailedRequestDetector();
        var entries = new[]
        {
            MakeLog("10.0.0.5", 8),
            MakeLog("10.0.0.5", 1),
            MakeLog("10.0.0.5", 5),
            MakeLog("10.0.0.5", 3),
            MakeLog("10.0.0.5", 6)
        };

        var findings = detector.Detect(entries, new HashSet<int> { 401 }, 5, TimeSpan.FromSeconds(10));

        var item = Assert.Single(findings);
        Assert.Equal(5, item.Count);
        Assert.Equal(T0.AddSeconds(1), item.First);
        Assert.Equal(T0.AddSeconds(8), item.Last);
    }

    [Fact]
    public void StatusSet_401And403Together_Vs_Only401()
    {
        var detector = new FailedRequestDetector();
        var entries = new[]
        {
            MakeLog("10.0.0.5", 0, 401),
            MakeLog("10.0.0.5", 1, 403),
            MakeLog("10.0.0.5", 2, 401),
            MakeLog("10.0.0.5", 3, 403),
            MakeLog("10.0.0.5", 4, 401)
        };

        
        var combined = detector.Detect(entries, new HashSet<int> { 401, 403 }, 5, TimeSpan.FromSeconds(10));
        var finding = Assert.Single(combined);
        Assert.Equal(5, finding.Count);

        
        var only401 = detector.Detect(entries, new HashSet<int> { 401 }, 5, TimeSpan.FromSeconds(10));
        Assert.Empty(only401);
    }
}