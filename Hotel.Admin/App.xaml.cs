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

namespace Hotel.Admin;

public partial class App : Application
{
    public IServiceProvider ServiceProvider { get; }

    public App()
    {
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
        services.AddLogging();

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
        loginWindow.Show();
    }
}
