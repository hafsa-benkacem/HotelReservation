using System.IO;
using System.Windows;
using Hotel.Admin.Services;
using Hotel.Admin.ViewModels;
using Hotel.Admin.Views;
using Hotel.Core.Interfaces;
using Hotel.Data;
using Hotel.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Serilog;

namespace Hotel.Admin;

public partial class App : Application
{
    public IServiceProvider ServiceProvider { get; }

    public App()
    {
        // Configuration Serilog pour le Back-office WPF (fichiers rotatifs journaliers)
        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Information()
            .WriteTo.Console()
            .WriteTo.File(
                path: Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "logs", "hotel-admin-.log"),
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 30,
                outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {Message:lj}{NewLine}{Exception}")
            .CreateLogger();

        Log.Information("Démarrage du Back-office Maison Zellige · Hôtel & Spa WPF.");

        DispatcherUnhandledException += (s, e) =>
        {
            Log.Error(e.Exception, "Exception non gérée sur le thread UI.");
            e.Handled = true;
        };

        var services = new ServiceCollection();
        ConfigureServices(services);
        ServiceProvider = services.BuildServiceProvider();
    }

    private void ConfigureServices(IServiceCollection services)
    {
        // Configuration (lit appsettings.json s'il est présent dans le dossier ou dans Hotel.Web)
        var configDict = new Dictionary<string, string?>();
        var candidatePaths = new[]
        {
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "appsettings.json"),
            Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", "..", "..", "Hotel.Web", "appsettings.json"))
        };

        foreach (var path in candidatePaths)
        {
            if (!File.Exists(path)) continue;
            try
            {
                using var doc = System.Text.Json.JsonDocument.Parse(File.ReadAllText(path));
                if (doc.RootElement.TryGetProperty("ConnectionStrings", out var cs) &&
                    cs.TryGetProperty("DefaultConnection", out var defConn) &&
                    defConn.ValueKind == System.Text.Json.JsonValueKind.String)
                {
                    configDict["ConnectionStrings:DefaultConnection"] = defConn.GetString();
                }

                if (doc.RootElement.TryGetProperty("Smtp", out var smtp))
                {
                    foreach (var prop in smtp.EnumerateObject())
                    {
                        configDict[$"Smtp:{prop.Name}"] = prop.Value.ToString();
                    }
                }
            }
            catch { }
        }

        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(configDict)
            .Build();
        services.AddSingleton(configuration);

        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? "Server=.\\SQLEXPRESS;Database=HotelDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True";

        // 1. Accès à la base de données SQL Server partagée
        services.AddDbContext<HotelDbContext>(options =>
            options.UseSqlServer(connectionString));

        // 2. Services Métier et Authentification Staff
        services.AddScoped<IStaffAuthService, StaffAuthService>();
        services.AddScoped<IReservationService, ReservationService>();
        services.AddScoped<IChambreService, ChambreService>();
        services.AddScoped<IPdfService, PdfService>();
        services.AddScoped<IEmailService, EmailService>();
        services.AddScoped<IExcelExportService, ExcelExportService>();
        services.AddScoped<IAlerteService, AlerteService>();
        services.AddScoped<IAuditService, AuditService>();
        services.AddLogging(loggingBuilder => loggingBuilder.AddSerilog(dispose: true));

        // 3. ViewModels
        services.AddTransient<LoginViewModel>();
        services.AddTransient<MainViewModel>();

        // 4. Fenêtres (Vues)
        services.AddTransient<LoginWindow>();
        services.AddTransient<MainWindow>();
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var loginWindow = ServiceProvider.GetRequiredService<LoginWindow>();
        MainWindow = loginWindow;
        loginWindow.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        Log.Information("Fermeture du Back-office.");
        Log.CloseAndFlush();
        base.OnExit(e);
    }
}
