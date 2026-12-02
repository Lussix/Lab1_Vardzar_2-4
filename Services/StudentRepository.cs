using Lab1_Vardzar_2_4.Models;
using Microsoft.Extensions.Logging;
using SQLite;

namespace Lab1_Vardzar_2_4.Services;

public class StudentRepository : IStudentRepository
{
    private readonly SQLiteAsyncConnection _db;
    private readonly ICryptoService _crypto;
    private readonly ILogger<StudentRepository> _logger;
    private bool _initialized;

    public StudentRepository(string dbPath, ICryptoService crypto,
        ILogger<StudentRepository> logger)
    {
        _db = new SQLiteAsyncConnection(dbPath);
        _crypto = crypto;
        _logger = logger;
    }

    private async Task InitAsync()
    {
        if (_initialized) return;
        await _db.CreateTableAsync<Student>();
        _initialized = true;
        _logger.LogDebug("Таблицю студентів у базі готово");
    }

    public async Task<List<Student>> GetAllAsync()
    {
        try
        {
            await InitAsync();
            var students = await _db.Table<Student>().ToListAsync();

            foreach (var s in students)
                s.StudentCardNumber = await _crypto.DecryptAsync(s.StudentCardEncrypted);

            _logger.LogDebug("Репозиторій: прочитано {Count} записів", students.Count);
            return students;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Репозиторій: помилка читання списку студентів");
            throw;
        }
    }

    public async Task<Student?> GetByIdAsync(Guid id)
    {
        try
        {
            await InitAsync();
            var student = await _db.FindAsync<Student>(id);

            if (student is null)
            {
                _logger.LogWarning("Репозиторій: студента {StudentId} не знайдено", id);
                return null;
            }

            student.StudentCardNumber = await _crypto.DecryptAsync(student.StudentCardEncrypted);
            return student;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Репозиторій: помилка читання студента {StudentId}", id);
            throw;
        }
    }

    public async Task<int> SaveAsync(Student student)
    {
        try
        {
            await InitAsync();

            student.StudentCardEncrypted = await _crypto.EncryptAsync(student.StudentCardNumber);
            if (!string.IsNullOrEmpty(student.StudentCardNumber))
                _logger.LogDebug("Номер квитка студента {StudentId} зашифровано перед записом", student.Id);

            var result = await _db.InsertOrReplaceAsync(student);
            _logger.LogInformation("Репозиторій: студента {StudentId} записано в базу", student.Id);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Репозиторій: помилка запису студента {StudentId}", student.Id);
            throw;
        }
    }

    public async Task<int> DeleteAsync(Student student)
    {
        try
        {
            await InitAsync();
            var result = await _db.DeleteAsync(student);

            if (result == 0)
                _logger.LogWarning("Репозиторій: при видаленні студента {StudentId} нічого не знайдено", student.Id);
            else
                _logger.LogInformation("Репозиторій: студента {StudentId} видалено з бази", student.Id);

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Репозиторій: помилка видалення студента {StudentId}", student.Id);
            throw;
        }
    }
}