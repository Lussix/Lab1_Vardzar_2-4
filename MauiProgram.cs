using Microsoft.Extensions.Logging;
using Lab1_Vardzar_2_4.Services;
using Lab1_Vardzar_2_4.ViewModels;
using Lab1_Vardzar_2_4.Views;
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
                    shared: true)      // дозволяє читати файл, поки у нього пишуть
                .CreateLogger();

            builder.Logging.AddSerilog(Log.Logger, dispose: true);

            Log.Information("Застосунок запущено. Логи тут: {LogFolder}", logFolder);

            // ===== Глобальна обробка необроблених винятків =====

            // Помилка, яку ніхто не перехопив (наприклад, у звичайному потоці).
            // Після неї застосунок зазвичай завершується.
            AppDomain.CurrentDomain.UnhandledException += (s, e) =>
            {
                var ex = e.ExceptionObject as Exception;
                Log.Fatal(ex, "Необроблений виняток у AppDomain (завершення: {IsTerminating})",
                    e.IsTerminating);
                Log.CloseAndFlush();   // дописати все у файл, поки застосунок не закрився
            };

            // Помилка у фоновій Task, якої ніхто не чекав (await) і не перевіряв
            TaskScheduler.UnobservedTaskException += (s, e) =>
            {
                Log.Error(e.Exception, "Необроблений виняток у Task");
                e.SetObserved();       // позначаємо як «оброблену», щоб не було проблем далі
            };

#if ANDROID
            // Додатково для Android
            Android.Runtime.AndroidEnvironment.UnhandledExceptionRaiser += (s, e) =>
            {
                Log.Fatal(e.Exception, "Необроблений виняток Android");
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

            builder.Services.AddTransient<SettingsViewModel>();
            builder.Services.AddTransient<SettingsPage>();

            builder.Services.AddSingleton<ILogReaderService, LogReaderService>();
            builder.Services.AddTransient<LogsViewModel>();
            builder.Services.AddTransient<LogsPage>();

            return builder.Build();
        }
    }
}