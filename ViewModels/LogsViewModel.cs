using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Input;
using Microsoft.Extensions.Logging;
using Lab1_Vardzar_2_4.Models;
using Lab1_Vardzar_2_4.Services;

namespace Lab1_Vardzar_2_4.ViewModels
{
    public class LogsViewModel : INotifyPropertyChanged
    {
        private readonly ILogReaderService _reader;
        private readonly ILogger<LogsViewModel> _logger;
        private string _selectedLevel = "Усі";
        private int _limit = 100;
        private string _status = string.Empty;

        public ObservableCollection<LogEntry> Entries { get; } = new();

        public List<string> Levels { get; } = new()
        {
            "Усі", "DBG", "INF", "WRN", "ERR", "FTL"
        };

        public string SelectedLevel
        {
            get => _selectedLevel;
            set
            {
                if (_selectedLevel != value)
                {
                    _selectedLevel = value;
                    OnPropertyChanged(nameof(SelectedLevel));
                    _ = LoadAsync();   // фільтр змінився, тож оновлюємо список
                }
            }
        }

        public int Limit
        {
            get => _limit;
            set
            {
                if (_limit != value)
                {
                    _limit = Math.Max(1, value);
                    OnPropertyChanged(nameof(Limit));
                    _ = LoadAsync();
                }
            }
        }

        public string Status
        {
            get => _status;
            private set
            {
                _status = value;
                OnPropertyChanged(nameof(Status));
            }
        }

        public ICommand RefreshCommand { get; }

        public LogsViewModel(ILogReaderService reader, ILogger<LogsViewModel> logger)
        {
            _reader = reader;
            _logger = logger;
            RefreshCommand = new Command(async () => await LoadAsync());
        }

        public async Task LoadAsync()
        {
            try
            {
                var level = SelectedLevel == "Усі" ? null : SelectedLevel;
                var items = await _reader.ReadAsync(level, Limit);

                Entries.Clear();
                foreach (var e in items)
                    Entries.Add(e);

                Status = $"Показано записів: {Entries.Count}";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Не вдалося прочитати лог-файли");
                Status = "Не вдалося прочитати логи";
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged(string propertyName) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}