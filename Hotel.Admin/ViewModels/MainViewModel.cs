using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Hotel.Admin.Services;
using Hotel.Core;
using Hotel.Data;
using Microsoft.EntityFrameworkCore;

namespace Hotel.Admin.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly IStaffAuthService _authService;
    private readonly HotelDbContext _context;

    [ObservableProperty]
    private string _staffNomComplet = "Personnel";

    [ObservableProperty]
    private string _staffRole = "Employé";

    [ObservableProperty]
    private bool _isAdmin;

    [ObservableProperty]
    private string _currentTab = "Dashboard";

    // Statistiques du Tableau de bord (BO-12)
    [ObservableProperty]
    private int _totalChambres;

    [ObservableProperty]
    private int _chambresDisponibles;

    [ObservableProperty]
    private string _tauxOccupation = "0 %";

    [ObservableProperty]
    private int _totalReservations;

    [ObservableProperty]
    private string _chiffreAffairesTotal = "0,00 €";

    [ObservableProperty]
    private int _totalClients;

    public event Action? LogoutRequested;

    public MainViewModel(IStaffAuthService authService, HotelDbContext context)
    {
        _authService = authService;
        _context = context;
        InitStaffInfo();
    }

    public void InitStaffInfo()
    {
        if (_authService.CurrentStaff != null)
        {
            StaffNomComplet = $"{_authService.CurrentStaff.Prenom} {_authService.CurrentStaff.Nom}".Trim();
            if (string.IsNullOrWhiteSpace(StaffNomComplet))
            {
                StaffNomComplet = _authService.CurrentStaff.Email ?? "Personnel";
            }
            StaffRole = _authService.CurrentRole == "Admin" ? "Administrateur" : "Employé";
            IsAdmin = _authService.IsAdmin;
        }
    }

    [RelayCommand]
    public async Task ChargerStatistiquesAsync()
    {
        try
        {
            TotalChambres = await _context.Chambres.CountAsync();
            ChambresDisponibles = await _context.Chambres.CountAsync(c => c.Statut == StatutChambre.Disponible);

            TotalReservations = await _context.Reservations.CountAsync();
            TotalClients = await _context.Clients.CountAsync();

            var ca = await _context.Reservations
                .Where(r => r.Statut != StatutReservation.Annulee)
                .SumAsync(r => (decimal?)r.MontantTotal) ?? 0m;

            ChiffreAffairesTotal = $"{ca:N2} €";

            if (TotalChambres > 0)
            {
                var chambresOccupees = TotalChambres - ChambresDisponibles;
                var taux = (double)chambresOccupees / TotalChambres * 100.0;
                TauxOccupation = $"{taux:F0} %";
            }
        }
        catch
        {
            // Fallback si base non accessible momentanément
        }
    }

    [RelayCommand]
    private void SetTab(string tabName)
    {
        CurrentTab = tabName;
    }

    [RelayCommand]
    private void Logout()
    {
        _authService.Logout();
        LogoutRequested?.Invoke();
    }
}
