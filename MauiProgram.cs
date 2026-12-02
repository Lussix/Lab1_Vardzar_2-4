using Microsoft.Extensions.Logging;
using Lab1_Vardzar_2_4.Services;
using Lab1_Vardzar_2_4.ViewModels;
using Lab1_Vardzar_2_4.Views;
using Sentry;
using Serilog;

namespace Lab1_Vardzar_2_4
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();

            // Папка, де лежатимуть логи, на самому пристрої/в емуляторі
            var logFolder = Path.Combine(FileSystem.AppDataDirectory, "logs");
            var logPath = Path.Combine(logFolder, "app-.log");

            Log.Logger = new LoggerConfiguration()
                .MinimumLevel.Debug()
                .WriteTo.Console()
                .WriteTo.Debug()
                .WriteTo.File(
                    logPath,
                    rollingInterval: RollingInterval.Day,
                    retainedFileCountLimit: 7,
                    shared: true)
                .CreateLogger();

            builder.Logging.AddSerilog(Log.Logger, dispose: true);

            Log.Information("Застосунок запущено. Логи тут: {LogFolder}", logFolder);

            // ===== Автоматичний збір крашів (Sentry) =====
            try
            {
                SentrySdk.Init(options =>
                {
                    options.Dsn = "https://ad572b546a7ccc55984409767659d236@o4512534580035584.ingest.de.sentry.io/4512534588751952";
                    options.Debug = true;
                    options.SendDefaultPii = false;   // не надсилаємо персональні дані
                });
                Log.Information("Sentry ініціалізовано");

            }
            catch (Exception ex)
            {
                // Якщо Sentry не запустився, застосунок усе одно працює
                Log.Error(ex, "Не вдалося ініціалізувати Sentry");
            }
            // =============================================

            // ===== Глобальна обробка необроблених винятків =====
            AppDomain.CurrentDomain.UnhandledException += (s, e) =>
            {
                var ex = e.ExceptionObject as Exception;
                Log.Fatal(ex, "Необроблений виняток у AppDomain (завершення: {IsTerminating})",
                    e.IsTerminating);

                if (ex is not null)
                {
                    SentrySdk.CaptureException(ex);           // відправляємо краш у Sentry
                    SentrySdk.Flush(TimeSpan.FromSeconds(3)); // чекаємо, поки звіт піде
                }

                Log.CloseAndFlush();
            };

            TaskScheduler.UnobservedTaskException += (s, e) =>
            {
                Log.Error(e.Exception, "Необроблений виняток у Task");
                SentrySdk.CaptureException(e.Exception);
                e.SetObserved();
            };

#if ANDROID
            Android.Runtime.AndroidEnvironment.UnhandledExceptionRaiser += (s, e) =>
            {
                Log.Fatal(e.Exception, "Необроблений виняток Android");
                SentrySdk.CaptureException(e.Exception);
                SentrySdk.Flush(TimeSpan.FromSeconds(3));
                e.Handled = false;
            };
#endif
            // ====================================================

            builder
                .UseMauiApp<App>()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                });

#if DEBUG
            builder.Logging.AddDebug();
#endif

            builder.Services.AddSingleton<IAppStateService, AppStateService>();

            var dbPath = Path.Combine(FileSystem.AppDataDirectory, "students.db3");
            builder.Services.AddSingleton<ICryptoService, CryptoService>();
            builder.Services.AddSingleton<IStudentRepository>(sp =>
                new StudentRepository(
                    dbPath,
                    sp.GetRequiredService<ICryptoService>(),
                    sp.GetRequiredService<ILogger<StudentRepository>>()));
            builder.Services.AddSingleton<ISyncService>(_ => new SyncService(dbPath));

            builder.Services.AddSingleton<StudentViewModel>();
            builder.Services.AddSingleton<MainPage>();

            builder.Services.AddTransient<StudentDetailViewModel>();
            builder.Services.AddTransient<StudentDetailPage>();

            builder.Services.AddTransient<SettingsViewModel>();
            builder.Services.AddTransient<SettingsPage>();

            // Екран перегляду логів
            builder.Services.AddSingleton<ILogReaderService, LogReaderService>();
            builder.Services.AddTransient<LogsViewModel>();
            builder.Services.AddTransient<LogsPage>();

            return builder.Build();
        }
    }
}