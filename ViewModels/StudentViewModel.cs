using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Microsoft.Extensions.Logging;
using Microsoft.Maui.Controls;
using Lab1_Vardzar_2_4.Models;
using Lab1_Vardzar_2_4.Services;

namespace Lab1_Vardzar_2_4.ViewModels
{
    public class StudentViewModel : INotifyPropertyChanged, IQueryAttributable
    {
        private readonly IStudentRepository _repository;
        private readonly ISyncService _sync;
        private readonly ILogger<StudentViewModel> _logger;
        private Student _student = new();
        private int _pendingCount;

        public string FullName
        {
            get => _student.FullName;
            set
            {
                if (_student.FullName != value)
                {
                    _student.FullName = value;
                    OnPropertyChanged(nameof(FullName));
                    ((Command)AddStudentCommand).ChangeCanExecute();
                }
            }
        }

        public string Group
        {
            get => _student.Group;
            set
            {
                if (_student.Group != value)
                {
                    _student.Group = value;
                    OnPropertyChanged(nameof(Group));
                }
            }
        }

        public double AverageScore
        {
            get => _student.AverageScore;
            set
            {
                if (_student.AverageScore != value)
                {
                    _student.AverageScore = value;
                    OnPropertyChanged(nameof(AverageScore));
                }
            }
        }

        public string StudentCardNumber
        {
            get => _student.StudentCardNumber;
            set
            {
                if (_student.StudentCardNumber != value)
                {
                    _student.StudentCardNumber = value;
                    OnPropertyChanged(nameof(StudentCardNumber));
                }
            }
        }

        public ObservableCollection<Student> Students { get; } = new();

        public int PendingCount
        {
            get => _pendingCount;
            private set
            {
                _pendingCount = value;
                OnPropertyChanged(nameof(PendingCount));
                OnPropertyChanged(nameof(SyncStatus));
            }
        }

        public string SyncStatus =>
            $"{(_sync.IsOnline ? "Онлайн" : "Офлайн")}, у черзі синхронізації: {PendingCount}";

        public ICommand AddStudentCommand { get; }
        public ICommand OpenDetailsCommand { get; }
        public ICommand LoadCommand { get; }
        public ICommand DeleteStudentCommand { get; }
        public ICommand OpenSettingsCommand { get; }
        public ICommand SyncCommand { get; }
        public ICommand SimulateTaskErrorCommand { get; }
        public ICommand SimulateCrashCommand { get; }

        public StudentViewModel(IStudentRepository repository, ISyncService sync,
            ILogger<StudentViewModel> logger)
        {
            _repository = repository;
            _sync = sync;
            _logger = logger;

            AddStudentCommand = new Command(async () => await AddStudentAsync(), CanAddStudent);
            OpenDetailsCommand = new Command<Student>(async (student) =>
                await OpenDetailsAsync(student));
            LoadCommand = new Command(async () => await LoadAsync());
            DeleteStudentCommand = new Command<Student>(async (student) =>
                await DeleteStudentAsync(student));
            OpenSettingsCommand = new Command(async () =>
                await Shell.Current.GoToAsync("settings"));
            SyncCommand = new Command(async () => await _sync.SyncAsync());
            SimulateTaskErrorCommand = new Command(async () => await SimulateTaskErrorAsync());
            SimulateCrashCommand = new Command(SimulateCrash);

            _sync.StateChanged += (s, e) =>
                MainThread.BeginInvokeOnMainThread(async () => await RefreshSyncStatusAsync());
        }

        private async Task RefreshSyncStatusAsync()
        {
            PendingCount = await _sync.GetPendingCountAsync();
        }

        public async Task LoadAsync()
        {
            _logger.LogInformation("Завантаження списку студентів розпочато");
            try
            {
                var items = await _repository.GetAllAsync();

                if (!Preferences.Get("db_seeded", false))
                {
                    var demo = new Student
                    {
                        Id = Guid.Parse("11111111-1111-1111-1111-111111111111"),
                        FullName = "Іваненко Іван",
                        Group = "ІТ-21",
                        AverageScore = 85
                    };
                    await _repository.SaveAsync(demo);
                    Preferences.Set("db_seeded", true);
                    items = await _repository.GetAllAsync();
                    _logger.LogInformation("Базу заповнено демо-студентом");
                }

                Students.Clear();
                foreach (var s in items)
                    Students.Add(s);

                await RefreshSyncStatusAsync();
                _logger.LogInformation("З бази прочитано {Count} студентів", Students.Count);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Не вдалося завантажити список студентів");
            }
        }

        private async Task AddStudentAsync()
        {
            _logger.LogInformation("Додавання студента {FullName}", FullName);
            try
            {
                var student = new Student
                {
                    FullName = FullName,
                    Group = Group,
                    AverageScore = AverageScore,
                    StudentCardNumber = StudentCardNumber
                };

                await _repository.SaveAsync(student);
                Students.Add(student);
                await _sync.EnqueueAsync("Student", "Insert", student);

                FullName = string.Empty;
                Group = string.Empty;
                StudentCardNumber = string.Empty;

                _logger.LogInformation("Студента {StudentId} збережено", student.Id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Помилка збереження студента {FullName}", FullName);
            }
        }

        private async Task DeleteStudentAsync(Student student)
        {
            if (student is null)
            {
                _logger.LogWarning("Видалення скасовано: студента не передано");
                return;
            }

            try
            {
                await _repository.DeleteAsync(student);
                Students.Remove(student);
                await _sync.EnqueueAsync("Student", "Delete", student);
                _logger.LogInformation("Студента {StudentId} видалено", student.Id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Помилка видалення студента {StudentId}", student.Id);
            }
        }

        private bool CanAddStudent() => !string.IsNullOrWhiteSpace(FullName);

        private async Task OpenDetailsAsync(Student student)
        {
            if (student is null) return;

            var parameters = new Dictionary<string, object>
            {
                { "SelectedStudent", student }
            };

            await Shell.Current.GoToAsync("studentdetail", parameters);
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        public void ApplyQueryAttributes(IDictionary<string, object> query)
        {
            if (query.TryGetValue("UpdatedStudent", out var u) && u is Student updated)
            {
                _ = UpdateStudentAsync(updated);
                query.Clear();
            }
        }

        private async Task UpdateStudentAsync(Student updated)
        {
            try
            {
                await _repository.SaveAsync(updated);
                await _sync.EnqueueAsync("Student", "Update", updated);
                _logger.LogInformation("Студента {StudentId} оновлено", updated.Id);

                var existing = Students.FirstOrDefault(s => s.Id == updated.Id);
                if (existing is null)
                {
                    _logger.LogWarning("Оновленого студента {StudentId} немає в списку", updated.Id);
                    return;
                }

                var index = Students.IndexOf(existing);
                Students[index] = updated;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Помилка оновлення студента {StudentId}", updated.Id);
            }
        }

        // ===== Тести для Лаб. 5 =====

        // Тест 1: помилка у фоновій Task, яку ніхто не чекає. Застосунок НЕ впаде.
        private async Task SimulateTaskErrorAsync()
        {
            _logger.LogInformation("Тест: запускаю фонову задачу з помилкою");
            StartFaultyTask();

            await Task.Delay(500);            // даємо задачі впасти
            GC.Collect();                     // збирач сміття «помічає» неспостережену помилку
            GC.WaitForPendingFinalizers();
            GC.Collect();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void StartFaultyTask()
        {
            _ = Task.Run((Action)(() =>
            {
                throw new InvalidOperationException("Тестова помилка у фоновій задачі");
            }));
        }

        // Тест 2: необроблений виняток в окремому потоці. Застосунок ВПАДЕ.
        private void SimulateCrash()
        {
            _logger.LogWarning("Тест: зараз буде штучний краш застосунку");
            var thread = new Thread(() =>
            {
                throw new InvalidOperationException("Тестовий краш у фоновому потоці");
            });
            thread.Start();
        }

        protected void OnPropertyChanged(string propertyName) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}