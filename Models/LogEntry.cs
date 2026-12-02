using Microsoft.Maui.Graphics;

namespace Lab1_Vardzar_2_4.Models
{
    public class LogEntry
    {
        public string Time { get; set; } = string.Empty;     // 2026-12-03 00:19:52.601
        public string Level { get; set; } = string.Empty;    // INF, WRN, ERR ...
        public string Message { get; set; } = string.Empty;

        // Заголовок запису для екрана: час і рівень
        public string Header => $"{Time}  [{Level}]";

        // Колір за рівнем, щоб помилки було видно одразу
        public Color LevelColor => Level switch
        {
            "DBG" => Colors.Gray,
            "INF" => Colors.DodgerBlue,
            "WRN" => Colors.Orange,
            "ERR" => Colors.Red,
            "FTL" => Colors.Magenta,
            _ => Colors.Gray
        };
    }
}