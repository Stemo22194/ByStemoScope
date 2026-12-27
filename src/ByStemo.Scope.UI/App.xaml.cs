using System.IO;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Extensions.DependencyInjection;
using ByStemo.Scope.Core.Models;
using ByStemo.Scope.Data;
using ByStemo.Scope.Data.Repositories;
using ByStemo.Scope.Services;
using ByStemo.Scope.Core.Interfaces;
using Serilog;

namespace ByStemo.Scope.UI;

public partial class App : Application
{
    public static IServiceProvider Services { get; private set; } = null!;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        DispatcherUnhandledException += (s, args) =>
        {
            MessageBox.Show($"Errore non gestito:{Environment.NewLine}{args.Exception}", "ByStemo Scope - Errore", MessageBoxButton.OK, MessageBoxImage.Error);
            args.Handled = true;
        };

        AppDomain.CurrentDomain.UnhandledException += (s, args) =>
        {
            var ex = args.ExceptionObject as Exception ?? new Exception("Errore sconosciuto");
            MessageBox.Show($"Errore critico:{Environment.NewLine}{ex}", "ByStemo Scope - Errore critico", MessageBoxButton.OK, MessageBoxImage.Error);
        };

        try
        {
            ThemeManager.Initialize();

            Log.Logger = new LoggerConfiguration()
                .WriteTo.File(Path.Combine(AppPaths.DataFolder, "logs", "app-.log"),
                    rollingInterval: RollingInterval.Day, retainedFileCountLimit: 7)
                .CreateLogger();

            var services = new ServiceCollection();

            var appData = AppPaths.DataFolder;
            Directory.CreateDirectory(appData);
            var dbPath = Path.Combine(appData, "data.db");

            var dbInit = new DatabaseInitializer(dbPath);
            dbInit.Initialize();
            services.AddSingleton(dbInit);

            // Seed features
            var seeder = new FeatureSeeder(dbInit);
            seeder.SeedAsync().GetAwaiter().GetResult();

            services.AddSingleton<ClientRepository>();
            services.AddSingleton<FeatureRepository>();
            services.AddSingleton<ProjectRepository>();
            services.AddSingleton<IEstimationService, EstimationService>();
            services.AddSingleton<ISentimentService, SentimentService>();
            services.AddSingleton<PdfService>();
            services.AddSingleton<MailService>();
            services.AddSingleton(_ => new ModelLibrary(AppPaths.ModelsFolder, (message, ex) => Log.Warning(ex, "{Message}", message)));

            services.AddSingleton(_ => SettingsStore.Load(dbInit, dbPath));

            Services = services.BuildServiceProvider();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Errore all'avvio:{Environment.NewLine}{ex}", "ByStemo Scope - Errore avvio", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown();
            return;
        }

        MainWindow = new MainWindow();
        MainWindow.Show();

        var database = Services.GetRequiredService<DatabaseInitializer>();
        var settings = Services.GetRequiredService<AppSettings>();
        _ = Task.Run(() => BackupService.RunIfDue(database, settings));
    }

    protected override void OnExit(ExitEventArgs e)
    {
        Log.CloseAndFlush();
        base.OnExit(e);
    }
}
