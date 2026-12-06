namespace LogHound.Tests;
using Xunit;
using LogHound.Core;    
public class TestLogParser
{
    [Fact]
    public void TryParse_validline_returnTtue()
    {
        string line = "192.168.1.1 - - [01/Dec/2026:10:15:32 +0300] \"GET /index.html HTTP/1.1\" 200 1234";
        bool result = LogParser.TryParse(line, out LogEntry entry);
        Assert.True(result);
        Assert.NotNull(entry);
        Assert.Equal("192.168.1.1", entry.Ip);
        Assert.Equal("GET", entry.Method);
        Assert.Equal("/index.html", entry.Path);
        Assert.Equal(200, entry.Status);
    }
    [Fact]
    public void TryParse_emptyLine_returnFalse()
    {
        string line = "";
        bool result = LogParser.TryParse(line, out LogEntry entry);
        Assert.False(result);
    }
    [Fact]
    public void TryParse_incorrectLine_returnFalse()
    {
        string line2 = "test123";
        bool result2 = LogParser.TryParse(line2, out LogEntry entry2);
        Assert.False(result2);
    }
    [Fact]
    public void TryParse_invalidLine_returnFalse()
    {
        string line = "192.168.1.1 - - [01/Dec/2026:10:15:32 +03";
        bool result = LogParser.TryParse(line, out LogEntry entry);
        Assert.False(result);

    }
}
