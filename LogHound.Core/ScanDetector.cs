using System;
using System.Collections.Generic;
using System.Linq;

namespace LogHound.Core;

public class ScanDetector
{
    public IReadOnlyList<Finding> Detect(IEnumerable<LogEntry> entries, int threshold, TimeSpan window)
    {
        ArgumentNullException.ThrowIfNull(entries);

        if (threshold < 1)
            throw new ArgumentOutOfRangeException(nameof(threshold), "Порог срабатывания должен быть не меньше 1.");

        if (window <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(window), "Временное окно должно быть больше нуля.");

        List<Finding> findings = new List<Finding>();

        IEnumerable<IGrouping<string, LogEntry>> entriesByIp = entries
            .Where(e => e.Status == 404 && !string.IsNullOrWhiteSpace(e.Ip))
            .GroupBy(e => e.Ip);

        foreach (IGrouping<string, LogEntry> group in entriesByIp)
        {
            List<LogEntry> orderedEntries = group.OrderBy(e => e.Timestamp).ToList();

            Queue<LogEntry> windowQueue = new Queue<LogEntry>();
            Dictionary<string, int> uniquePathsCount = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

            foreach (LogEntry current in orderedEntries)
            {
                while (windowQueue.Count > 0 && (current.Timestamp - windowQueue.Peek().Timestamp) > window)
                {
                    LogEntry oldest = windowQueue.Dequeue();
                    string oldPath = oldest.Path ?? string.Empty;

                    if (uniquePathsCount.TryGetValue(oldPath, out int count))
                    {
                        if (count <= 1)
                            uniquePathsCount.Remove(oldPath);
                        else
                            uniquePathsCount[oldPath] = count - 1;
                    }
                }

                windowQueue.Enqueue(current);
                string currentPath = current.Path ?? string.Empty;
                uniquePathsCount[currentPath] = uniquePathsCount.GetValueOrDefault(currentPath) + 1;

                if (uniquePathsCount.Count >= threshold)
                {
                    LogEntry firstInWindow = windowQueue.Peek();

                    findings.Add(new Finding
                    {
                        Ip = group.Key,
                        Count = uniquePathsCount.Count,
                        First = firstInWindow.Timestamp,
                        Last = current.Timestamp
                    });

                    break;
                }
            }
        }

        return findings;
    }
}
