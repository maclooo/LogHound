using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using LogHound.Core;

namespace LogHound.Cli;

public class Program
{
    private static void WriteJsonOutput(IReadOnlyList<Finding> findings)
    {
        var payload = findings.Select(f => new
        {
            ip = f.Ip,
            count = f.Count,
            first = f.First.ToString("yyyy-MM-ddTHH:mm:sszzz"),
            last = f.Last.ToString("yyyy-MM-ddTHH:mm:sszzz")
        }).ToList();

        var options = new JsonSerializerOptions
        {
            WriteIndented = false
        };

        Console.WriteLine(JsonSerializer.Serialize(payload, options));
    }

    public static int Main(string[] args)
    {
        string? filePath = null;
        HashSet<int> codes = new HashSet<int> { 401 };
        int threshold = 5;
        int windowSeconds = 60;
        string? reportPath = null;
        string mode = "failed";
        string format = "text";

        for (int i = 0; i < args.Length; i++)
        {
            if (args[i] == "--mode")
            {
                if (i + 1 >= args.Length)
                {
                    Console.Error.WriteLine("Ошибка: не указан режим после --mode.");
                    return 1;
                }

                mode = args[++i].ToLowerInvariant();
                if (mode != "failed" && mode != "scan")
                {
                    Console.Error.WriteLine("Ошибка: значение --mode должно быть 'failed' или 'scan'.");
                    return 1;
                }
            }
            else if (args[i] == "--codes")
            {
                if (i + 1 >= args.Length)
                {
                    Console.Error.WriteLine("Ошибка: не указаны коды после --codes.");
                    return 1;
                }

                codes.Clear();
                foreach (string part in args[++i].Split(',', StringSplitOptions.RemoveEmptyEntries))
                {
                    if (!int.TryParse(part.Trim(), out int code))
                    {
                        Console.Error.WriteLine($"Ошибка: '{part}' не является числом.");
                        return 1;
                    }
                    codes.Add(code);
                }
            }
            else if (args[i] == "--threshold")
            {
                if (i + 1 >= args.Length || !int.TryParse(args[++i], out threshold) || threshold < 1)
                {
                    Console.Error.WriteLine("Ошибка: значение --threshold должно быть числом не меньше 1.");
                    return 1;
                }
            }
            else if (args[i] == "--window")
            {
                if (i + 1 >= args.Length || !int.TryParse(args[++i], out windowSeconds) || windowSeconds < 1)
                {
                    Console.Error.WriteLine("Ошибка: значение --window должно быть корректным числом не меньше 1.");
                    return 1;
                }
            }
            else if (args[i] == "--format")
            {
                if (i + 1 >= args.Length)
                {
                    Console.Error.WriteLine("Ошибка: не указано значение после --format.");
                    return 1;
                }

                string value = args[++i].ToLowerInvariant();
                if (value != "text" && value != "json")
                {
                    Console.Error.WriteLine($"Ошибка: неизвестный формат '{value}', допустимые значения: text, json");
                    return 1;
                }
                format = value;
            }
            else if (args[i] == "--report")
            {
                if (i + 1 >= args.Length || string.IsNullOrWhiteSpace(args[i + 1]))
                {
                    Console.Error.WriteLine("Ошибка: не указан путь к файлу отчёта после --report.");
                    return 1;
                }
                reportPath = args[++i];
            }
            else if (filePath == null)
            {
                filePath = args[i];
            }
        }

        if (filePath == null)
        {
            Console.Error.WriteLine("Ошибка: Не указан путь к файлу");
            return 1;
        }

        if (!File.Exists(filePath))
        {
            Console.Error.WriteLine($"Ошибка: Файл не найден по пути: {filePath}");
            return 1;
        }

        int totalLines = 0;
        int parsedLines = 0;
        int unparsedLines = 0;
        List<LogEntry> entries = new List<LogEntry>();

        try
        {
            foreach (string line in File.ReadLines(filePath))
            {
                totalLines++;
                if (LogParser.TryParse(line, out LogEntry entry))
                {
                    parsedLines++;
                    entries.Add(entry);
                }
                else
                {
                    unparsedLines++;
                }
            }
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Ошибка при чтении файла: {ex.Message}");
            return 1;
        }

        TimeSpan window = TimeSpan.FromSeconds(windowSeconds);
        IReadOnlyList<Finding> findings = mode == "scan"
            ? new ScanDetector().Detect(entries, threshold, window)
            : new FailedRequestDetector().Detect(entries, codes, threshold, window);

        if (format == "json")
        {
            WriteJsonOutput(findings);
        }
        else
        {
            Console.WriteLine($"Всего строк: {totalLines}");
            Console.WriteLine($"Разобрано: {parsedLines}");
            Console.WriteLine($"Не разобрано: {unparsedLines}");

            if (findings.Count == 0)
            {
                Console.WriteLine("Подозрительной активности не найдено");
            }
            else
            {
                Console.WriteLine($"Подозрительных IP: {findings.Count}");
                foreach (Finding found in findings)
                {
                    Console.WriteLine($"{found.Ip} — {found.Count} запросов (с {found.First:o} по {found.Last:o})");
                }
            }
        }


        if (reportPath != null)
        {
            try
            {
                List<string> lines = new List<string> { "ip,count,first,last" };
                foreach (Finding found in findings)
                {
                    lines.Add($"{found.Ip},{found.Count},{found.First:o},{found.Last:o}");
                }
                File.WriteAllLines(reportPath, lines);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Ошибка при записи отчёта: {ex.Message}");
                return 1;
            }
        }

        return 0;
    }
}
