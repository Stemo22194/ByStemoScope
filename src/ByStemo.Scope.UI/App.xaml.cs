using System.IO;
using System.Windows;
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

        ThemeManager.Initialize();

        Log.Logger = new LoggerConfiguration()
            .WriteTo.File(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ByStemo", "Scope", "logs", "app-.log"),
                rollingInterval: RollingInterval.Day, retainedFileCountLimit: 7)
            .CreateLogger();

        var services = new ServiceCollection();

        var appData = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ByStemo", "Scope");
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

        services.AddSingleton<AppSettings>(sp =>
        {
            var settings = new AppSettings { DatabasePath = dbPath };
            return settings;
        });

        Services = services.BuildServiceProvider();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        Log.CloseAndFlush();
        base.OnExit(e);
    }
}
