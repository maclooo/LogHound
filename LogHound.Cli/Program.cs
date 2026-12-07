namespace LogHound.Cli;

public class Program
{
    public static int Main(string[] args)
    {
        if (args.Length == 0){
            Console.Error.WriteLine("Ошибка: Не указан путь к файлу");
            return 1;
        }

        string filePath = args[0];
        if (!File.Exists(filePath)){
            Console.Error.WriteLine($"Ошибка: Файл не найден по пути: {filePath}");
            return 1;
        }

        int totalLines = 0;
        int parsedLines = 0;
        int unparsedLines = 0;

        try{
           foreach (string line in File.ReadLines(filePath)){
            totalLines++;
            LogEntry entry;
                if (LogParser.TryParse(line, out entry)) parsedLines++;
                else unparsedLines++;
                }
            }
        catch (Exception ex){
            Console.Error.WriteLine($"Ошибка при чтении файла: {ex.Message}");
            return 1;
        }

        Console.WriteLine($"Всего строк: {totalLines}");
        Console.WriteLine($"Разобрано: {parsedLines}");
        Console.WriteLine($"Не разобрано: {unparsedLines}");
        return 1;
    }
}
