using System.IO;
using System.Windows;
using Hotel.Admin.Services;
using Hotel.Admin.ViewModels;
using Hotel.Admin.Views;
using Hotel.Core;
using Hotel.Core.Interfaces;
using Hotel.Data;
using Hotel.Services;
using Microsoft.EntityFrameworkCore;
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
                path: Path.Combine("logs", "hotel-admin-.log"),
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 30,
                outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {Message:lj}{NewLine}{Exception}")
            .CreateLogger();

        Log.Information("Démarrage du Back-office Grand Hôtel Prestige WPF.");

        var services = new ServiceCollection();
        ConfigureServices(services);
        ServiceProvider = services.BuildServiceProvider();
    }

    private void ConfigureServices(IServiceCollection services)
    {
        // 1. Accès à la base de données SQL Server partagée
        services.AddDbContext<HotelDbContext>(options =>
            options.UseSqlServer("Server=.\\SQLEXPRESS;Database=HotelDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"));

        // 2. Services Métier et Authentification Staff
        services.AddScoped<IStaffAuthService, StaffAuthService>();
        services.AddScoped<IReservationService, ReservationService>();
        services.AddScoped<IChambreService, ChambreService>();
        services.AddScoped<IPdfService, PdfService>();
        services.AddScoped<IEmailService, EmailService>();
        services.AddScoped<IExcelExportService, ExcelExportService>();
        services.AddScoped<IAlerteService, AlerteService>();
        services.AddSingleton<Microsoft.Extensions.Configuration.IConfiguration>(new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build());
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
