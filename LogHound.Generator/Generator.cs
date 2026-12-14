using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

if (args.Length < 2)
{
    Console.Error.WriteLine("Использование: LogHound.Generator <путь_к_файлу> <число_строк> [seed]");
    return 1;
}

string filePath = args[0];

if (!int.TryParse(args[1], out int lineCount) || lineCount < 17)
{
    Console.Error.WriteLine("Число строк должно быть целым числом не меньше 17: это позволяет сохранить серию из 8 ответов 401 и гарантировать большинство ответов 200.");
    return 1;
}

int? seed = null;
if (args.Length >= 3)
{
    if (!int.TryParse(args[2], out int parsedSeed))
    {
        Console.Error.WriteLine("Некорректное значение seed. Ожидается целое число.");
        return 1;
    }
    seed = parsedSeed;
}

var random = seed.HasValue ? new Random(seed.Value) : new Random();

var ipPool = new List<string>(25);
for (int i = 1; i <= 25; i++)
{
    ipPool.Add($"192.168.1.{10 + i}");
}

string[] methods = ["GET", "POST", "PUT", "DELETE"];
string[] paths = ["/", "/index.html", "/api/users", "/api/orders", "/api/products", "/assets/app.js"];

const int attackLength = 8;
string attackerIp = ipPool[random.Next(ipPool.Count)];
int attackStartIndex = random.Next(0, lineCount - attackLength + 1);
int attackEndIndex = attackStartIndex + attackLength - 1;

int required200Responses = lineCount / 2 + 1;
int generated200Responses = 0;

var currentTime = new DateTimeOffset(2026, 12, 12, 10, 0, 0, TimeSpan.Zero);

string? directory = Path.GetDirectoryName(Path.GetFullPath(filePath));
if (!string.IsNullOrEmpty(directory))
{
    Directory.CreateDirectory(directory);
}

using var writer = new StreamWriter(filePath, append: false, Encoding.UTF8);

for (int i = 0; i < lineCount; i++)
{
    string ip;
    string method;
    string path;
    int status;

    if (i >= attackStartIndex && i <= attackEndIndex)
    {
        ip = attackerIp;
        method = "POST";
        path = "/api/login";
        status = 401;

        if (i > 0)
        {
            currentTime = currentTime.AddMilliseconds(random.Next(200, 1100));
        }
    }
    else
    {
        ip = ipPool[random.Next(ipPool.Count)];
        method = methods[random.Next(methods.Length)];
        path = paths[random.Next(paths.Length)];
        status = generated200Responses < required200Responses ? 200 : GetRandomStatusCode(random);
        if (status == 200)
        {
            generated200Responses++;
        }

        if (i > 0)
        {
            currentTime = currentTime.AddMilliseconds(random.Next(500, 5000));
        }
    }

    int bytesSent = status == 204 ? 0 : random.Next(128, 16384);
    string timestampStr = $"{currentTime.ToString("dd/MMM/yyyy:HH:mm:ss", CultureInfo.InvariantCulture)} {currentTime.ToString("zzz", CultureInfo.InvariantCulture).Replace(":", "")}";

    string logLine = $"{ip} - - [{timestampStr}] \"{method} {path} HTTP/1.1\" {status} {bytesSent}";
    writer.WriteLine(logLine);
}

Console.WriteLine($"Сгенерировано {lineCount} строк в файл '{filePath}' (атакующий IP: {attackerIp}).");
return 0;

static int GetRandomStatusCode(Random rng)
{
    int roll = rng.Next(100);
    return roll switch
    {
        < 75 => 200,
        < 85 => 201,
        < 92 => 404,
        < 96 => 401,
        _ => 500
    };
}
