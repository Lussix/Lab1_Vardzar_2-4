using System.Text.RegularExpressions;
using Lab1_Vardzar_2_4.Models;

namespace Lab1_Vardzar_2_4.Services
{
    public interface ILogReaderService
    {
        Task<List<LogEntry>> ReadAsync(string? level, int limit);
    }

    public class LogReaderService : ILogReaderService
    {
        private readonly string _folder = Path.Combine(FileSystem.AppDataDirectory, "logs");

        // Рядок запису починається з дати, далі зсув часу, рівень у дужках і текст
        private static readonly Regex LineRegex = new(
            @"^(\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2}\.\d{3}) [+-]\d{2}:\d{2} \[([A-Z]{3})\] (.*)$",
            RegexOptions.Compiled);

        public async Task<List<LogEntry>> ReadAsync(string? level, int limit)
        {
            var result = new List<LogEntry>();
            if (!Directory.Exists(_folder)) return result;

            var files = new DirectoryInfo(_folder)
                .GetFiles("app-*.log")
                .OrderBy(f => f.LastWriteTime);

            foreach (var file in files)
            {
                // FileShare.ReadWrite: читаємо файл, поки Serilog продовжує у нього писати
                using var stream = new FileStream(file.FullName, FileMode.Open,
                    FileAccess.Read, FileShare.ReadWrite);
                using var reader = new StreamReader(stream);

                LogEntry? current = null;
                string? line;
                while ((line = await reader.ReadLineAsync()) != null)
                {
                    var m = LineRegex.Match(line);
                    if (m.Success)
                    {
                        current = new LogEntry
                        {
                            Time = m.Groups[1].Value,
                            Level = m.Groups[2].Value,
                            Message = m.Groups[3].Value
                        };
                        result.Add(current);
                    }
                    else if (current is not null && line.Length > 0)
                    {
                        // Це продовження попереднього запису (наприклад, стек помилки)
                        current.Message += Environment.NewLine + line;
                    }
                }
            }

            if (!string.IsNullOrEmpty(level))
                result = result.Where(e => e.Level == level).ToList();

            // Беремо останні N записів, найновіші угорі
            return result.TakeLast(limit).Reverse().ToList();
        }
    }
}