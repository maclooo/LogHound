using System;
using System.Collections.Generic;
using System.Text;

public class FailedRequestDetector
{
    IReadOnlyList<Finding> Detect(IEnumerable<LogEntry> entries, ISet<int> codes, int threshold, TimeSpan window)
    {
        ArgumentNullException.ThrowIfNull(entries);
        ArgumentNullException.ThrowIfNull(codes);

        if (threshold < 1)
            throw new ArgumentOutOfRangeException(nameof(threshold), "Threshold Должен быть не меньше 1.");

        if (window < TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(window), "Window не может быть отрицательным.");

        if (codes.Count == 0)
            return Array.Empty<Finding>();

        var groupedByIp = entries
            .Where(e => codes.Contains(e.Status))
            .GroupBy(e => e.Ip);

        var findings = new List<Finding>();

        foreach (var group in groupedByIp)
        {
            var ordered = group.OrderBy(e => e.Time).ToList();

            if (ordered.Count < threshold)
                continue;

            int left = 0;
            for (int right = 0; right < ordered.Count; right++)
            {
                while (ordered[right].Time - ordered[left].Time > window) left++;

                int currentCount = right - left + 1;

                if (currentCount >= threshold)
                {
                    findings.Add(new Finding(group.Key,currentCount,ordered[left].Time,ordered[right].Time));
                    break;
                }
            }
        }

        return findings;
    }
    }