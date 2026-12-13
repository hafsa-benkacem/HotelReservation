using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Hotel.Admin.Models;
using Hotel.Admin.Services;
using Hotel.Core;
using Hotel.Core.DTOs;
using Hotel.Core.Interfaces;
using Hotel.Data;
using Microsoft.EntityFrameworkCore;

namespace Hotel.Admin.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly IStaffAuthService _authService;
    private readonly HotelDbContext _context;
    private readonly IReservationService _reservationService;
    private readonly IPdfService _pdfService;
    private readonly IEmailService _emailService;
    private readonly IExcelExportService _excelExportService;
    private readonly IAlerteService _alerteService;
    private readonly IAuditService _auditService;

    // ==========================================
    // PROFIL & NAVIGATION
    // ==========================================
    [ObservableProperty]
    private string _staffNomComplet = "Personnel";

    [ObservableProperty]
    private string _staffRole = "Employé";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmploye))]
    private bool _isAdmin;

    public bool IsEmploye => !IsAdmin;

    [ObservableProperty]
    private string _currentTab = "Dashboard";

    [ObservableProperty]
    private string _currentTabTitle = "Tableau de bord";

    [ObservableProperty]
    private string _currentTabSubtitle = "Vue d'ensemble des opérations et indicateurs clés de l'hôtel";

    [ObservableProperty]
    private bool _isBusy;

    // ==========================================
    // NOTIFICATIONS TOAST & DIALOGUE MODAL PERSONNALISÉS
    // ==========================================
    public ObservableCollection<ToastNotification> Toasts { get; } = new();

    [ObservableProperty]
    private bool _isConfirmDialogOpen;

    [ObservableProperty]
    private string _confirmDialogTitle = "Confirmation";

    [ObservableProperty]
    private string _confirmDialogMessage = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ConfirmDialogIconGeometry))]
    private string _confirmDialogIconKey = "IconInfo";

    public Geometry? ConfirmDialogIconGeometry => Application.Current?.TryFindResource(ConfirmDialogIconKey) as Geometry;

    [ObservableProperty]
    private string _confirmDialogAccentHex = "#D4AF6A";

    [ObservableProperty]
    private string _confirmDialogYesText = "Confirmer";

    [ObservableProperty]
    private string _confirmDialogNoText = "Annuler";

    [ObservableProperty]
    private bool _confirmDialogShowCancel = true;

    private TaskCompletionSource<bool>? _confirmTcs;

    // ==========================================
    // 1. STATISTIQUES DASHBOARD (BO-12)
    // ==========================================
    [ObservableProperty]
    private int _totalChambres;

    [ObservableProperty]
    private int _chambresDisponibles;

    [ObservableProperty]
    private string _tauxOccupation = "0 %";

    [ObservableProperty]
    private int _totalReservations;

    [ObservableProperty]
    private int _reservationsConfirmees;

    [ObservableProperty]
    private string _chiffreAffairesTotal = "0,00 DH";

    [ObservableProperty]
    private string _totalEncaisse = "0,00 DH";

    [ObservableProperty]
    private int _totalClients;

    [ObservableProperty]
    private int _arriveesAujourdhui;

    [ObservableProperty]
    private int _departsAujourdhui;

    [ObservableProperty]
    private string _adrText = "0,00 DH";

    [ObservableProperty]
    private string _revParText = "0,00 DH";

    [ObservableProperty]
    private int _chambresANettoyerCount;

    [ObservableProperty]
    private ObservableCollection<DailyRevenueBar> _revenus14Jours = new();

    [ObservableProperty]
    private ObservableCollection<ReservationListItem> _arriveesDuJourList = new();

    [ObservableProperty]
    private ObservableCollection<ReservationListItem> _departsDuJourList = new();

    [ObservableProperty]
    private int _enSejourAujourdhuiCount;

    // ==========================================
    // 1B. PLANNING VISUEL (TAPE CHART)
    // ==========================================
    [ObservableProperty]
    private DateTime _tapeChartStartDate = DateTime.Today.AddDays(-2);

    [ObservableProperty]
    private string _tapeChartPeriodLabel = string.Empty;

    [ObservableProperty]
    private ObservableCollection<TapeChartDayHeader> _tapeChartDays = new();

    [ObservableProperty]
    private ObservableCollection<TapeChartRow> _tapeChartRows = new();

    // ==========================================
    // 2. GESTION DES CHAMBRES (BO-05)
    // ==========================================
    [ObservableProperty]
    private ObservableCollection<Chambre> _chambres = new();

    [ObservableProperty]
    private ObservableCollection<TypeChambre> _typesChambres = new();

    [ObservableProperty]
    private Chambre? _selectedChambre;

    [ObservableProperty]
    private string _searchChambreQuery = string.Empty;

    [ObservableProperty]
    private string _filterStatutChambre = "Toutes";

    [ObservableProperty]
    private string _filterPropreteChambre = "Toutes";

    [ObservableProperty]
    private string _nouveauNumeroChambre = string.Empty;

    [ObservableProperty]
    private int _nouvelEtage = 1;

    [ObservableProperty]
    private int _nouveauTypeChambreId;

    [ObservableProperty]
    private string _sortChambre = "Numéro (A→Z)";

    [ObservableProperty]
    private int _chambresPage = 1;

    [ObservableProperty]
    private int _chambresTotalPages = 1;

    [ObservableProperty]
    private string _chambresPageLabel = "Page 1 / 1";

    // ==========================================
    // 3. GESTION DES RÉSERVATIONS & PAIEMENTS (BO-06 / BO-07)
    // ==========================================
    [ObservableProperty]
    private ObservableCollection<ReservationListItem> _reservations = new();

    [ObservableProperty]
    private ReservationListItem? _selectedReservation;

    [ObservableProperty]
    private ObservableCollection<Paiement> _selectedReservationPaiements = new();

    [ObservableProperty]
    private ObservableCollection<ReservationPrestation> _selectedReservationPrestations = new();

    [ObservableProperty]
    private ObservableCollection<Prestation> _cataloguePrestations = new();

    [ObservableProperty]
    private int _selectedPrestationIdForAdd;

    [ObservableProperty]
    private int _quantitePrestationAdd = 1;

    [ObservableProperty]
    private bool _hasSelectedReservation;

    [ObservableProperty]
    private string _searchReservationQuery = string.Empty;

    [ObservableProperty]
    private string _filterStatutReservation = "Toutes";

    [ObservableProperty]
    private string _sortReservation = "Création (récente)";

    [ObservableProperty]
    private int _reservationsPage = 1;

    [ObservableProperty]
    private int _reservationsTotalPages = 1;

    [ObservableProperty]
    private string _reservationsPageLabel = "Page 1 / 1";

    [ObservableProperty]
    private decimal _montantPaiement;

    [ObservableProperty]
    private ModePaiement _modePaiementSelectionne = ModePaiement.Carte;

    // Création rapide de réservation depuis la réception
    [ObservableProperty]
    private bool _isNewReservationModalOpen;

    [ObservableProperty]
    private int _newResClientId;

    [ObservableProperty]
    private int _newResChambreId;

    [ObservableProperty]
    private DateTime _newResDateArrivee = DateTime.Today;

    [ObservableProperty]
    private DateTime _newResDateDepart = DateTime.Today.AddDays(1);

    [ObservableProperty]
    private int _newResNbPersonnes = 2;

    [ObservableProperty]
    private string _newResMontantEstimeText = "0,00 DH";

    [ObservableProperty]
    private bool _newResEnvoyerEmail = true;

    [ObservableProperty]
    private ObservableCollection<Chambre> _chambresDisponiblesPourRes = new();

    // ==========================================
    // 4. GESTION DES CLIENTS (BO-03)
    // ==========================================
    [ObservableProperty]
    private ObservableCollection<Client> _clients = new();

    [ObservableProperty]
    private Client? _selectedClient;

    [ObservableProperty]
    private string _searchClientQuery = string.Empty;

    [ObservableProperty]
    private string _nouveauClientNom = string.Empty;

    [ObservableProperty]
    private string _nouveauClientPrenom = string.Empty;

    [ObservableProperty]
    private string _nouveauClientEmail = string.Empty;

    [ObservableProperty]
    private string _nouveauClientTelephone = string.Empty;

    [ObservableProperty]
    private string _nouveauClientPieceIdentite = string.Empty;

    [ObservableProperty]
    private string _sortClient = "Inscription (récente)";

    [ObservableProperty]
    private int _clientsPage = 1;

    [ObservableProperty]
    private int _clientsTotalPages = 1;

    [ObservableProperty]
    private string _clientsPageLabel = "Page 1 / 1";

    // ==========================================
    // 5. GESTION DES EMPLOYÉS (BO-02 - Admin)
    // ==========================================
    [ObservableProperty]
    private ObservableCollection<StaffMemberItem> _employes = new();

    [ObservableProperty]
    private string _nouveauNomEmploye = string.Empty;

    [ObservableProperty]
    private string _nouveauPrenomEmploye = string.Empty;

    [ObservableProperty]
    private string _nouvelEmailEmploye = string.Empty;

    [ObservableProperty]
    private string _nouveauPasswordEmploye = "Hotel2026$";

    [ObservableProperty]
    private string _nouveauRoleEmploye = "Employe";

    // ==========================================
    // 6. GESTION DES ALERTES (BO-08)
    // ==========================================
    [ObservableProperty]
    private ObservableCollection<Alerte> _alertes = new();

    [ObservableProperty]
    private int _nbAlertesActives;

    // ==========================================
    // 7. GESTION DES TARIFS SAISONNIERS (BO-04)
    // ==========================================
    [ObservableProperty]
    private ObservableCollection<Tarif> _tarifs = new();

    [ObservableProperty]
    private Tarif? _selectedTarif;

    [ObservableProperty]
    private int _nouveauTarifTypeChambreId;

    [ObservableProperty]
    private string _nouvelleSaison = "Haute Saison";

    [ObservableProperty]
    private DateTime _nouvelleDateDebut = DateTime.Today;

    [ObservableProperty]
    private DateTime _nouvelleDateFin = DateTime.Today.AddMonths(3);

    [ObservableProperty]
    private decimal _nouveauPrixNuit = 850m;

    // Gestion Types de Chambres & Images
    [ObservableProperty]
    private TypeChambre? _selectedTypeChambre;

    [ObservableProperty]
    private string _editTypeLibelle = string.Empty;

    [ObservableProperty]
    private int _editTypeCapacite = 2;

    [ObservableProperty]
    private string _editTypeDescription = string.Empty;

    [ObservableProperty]
    private ObservableCollection<ImageChambre> _selectedTypeImages = new();

    [ObservableProperty]
    private string _nouvelleImageChemin = string.Empty;

    [ObservableProperty]
    private bool _nouvelleImagePrincipale;

    // ==========================================
    // 8. CONFIGURATION SMTP & ARCHIVE E-MAILS (Admin)
    // ==========================================
    [ObservableProperty]
    private string _smtpHost = string.Empty;

    [ObservableProperty]
    private int _smtpPort = 587;

    [ObservableProperty]
    private string _smtpExpediteur = "contact@maison-zellige.com";

    [ObservableProperty]
    private string _smtpNomExpediteur = "Maison Zellige · Hôtel & Spa";

    [ObservableProperty]
    private string _smtpUsername = string.Empty;

    [ObservableProperty]
    private string _smtpPassword = string.Empty;

    [ObservableProperty]
    private string _testEmailDestinataire = string.Empty;

    [ObservableProperty]
    private string _smtpStatutBadge = "Mode Archive Locale (.eml)";

    [ObservableProperty]
    private ObservableCollection<EmailArchiveItem> _archivesEmails = new();

    // ==========================================
    // 9. CODES PROMO, AVIS & JOURNAL D'AUDIT
    // ==========================================
    [ObservableProperty]
    private ObservableCollection<CodePromo> _codesPromo = new();

    [ObservableProperty]
    private string _nouveauCodePromoCode = string.Empty;

    [ObservableProperty]
    private string _nouveauCodePromoDesc = string.Empty;

    [ObservableProperty]
    private decimal _nouveauCodePromoPourcentage = 10m;

    [ObservableProperty]
    private decimal _nouveauCodePromoMontantFixe = 0m;

    [ObservableProperty]
    private ObservableCollection<AvisClient> _avisClients = new();

    [ObservableProperty]
    private ObservableCollection<AuditLog> _auditLogs = new();

    [ObservableProperty]
    private string _searchAuditQuery = string.Empty;

    [ObservableProperty]
    private string _filterAuditAction = "Toutes";

    [ObservableProperty]
    private string _sortAudit = "Plus récent";

    [ObservableProperty]
    private int _auditPage = 1;

    [ObservableProperty]
    private int _auditTotalPages = 1;

    [ObservableProperty]
    private string _auditPageLabel = "Page 1 / 1";

    public event Action? LogoutRequested;

    public MainViewModel(
        IStaffAuthService authService,
        HotelDbContext context,
        IReservationService reservationService,
        IPdfService pdfService,
        IEmailService emailService,
        IExcelExportService excelExportService,
        IAlerteService alerteService,
        IAuditService auditService)
    {
        _authService = authService;
        _context = context;
        _reservationService = reservationService;
        _pdfService = pdfService;
        _emailService = emailService;
        _excelExportService = excelExportService;
        _alerteService = alerteService;
        _auditService = auditService;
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
            TestEmailDestinataire = _authService.CurrentStaff.Email ?? "client@hotel.com";
            SetTab("Dashboard");
        }
    }

    // ==========================================
    // SYSTÈME DE NOTIFICATIONS TOAST & DIALOGUES
    // ==========================================
    public void ShowToast(string title, string message, ToastKind kind = ToastKind.Success, string? actionLabel = null, Action? actionCallback = null)
    {
        var toast = new ToastNotification
        {
            Title = title,
            Message = message,
            Kind = kind,
            ActionLabel = actionLabel,
            ActionCallback = actionCallback
        };

        Application.Current?.Dispatcher.Invoke(() =>
        {
            Toasts.Insert(0, toast);
            while (Toasts.Count > 4)
            {
                Toasts.RemoveAt(Toasts.Count - 1);
            }
        });

        _ = AutoDismissToastAsync(toast);
    }

    private async Task AutoDismissToastAsync(ToastNotification toast)
    {
        await Task.Delay(5500);
        Application.Current?.Dispatcher.Invoke(() =>
        {
            Toasts.Remove(toast);
        });
    }

    [RelayCommand]
    private void DismissToast(ToastNotification? toast)
    {
        if (toast != null)
        {
            Toasts.Remove(toast);
        }
    }

    [RelayCommand]
    private void ExecuteToastAction(ToastNotification? toast)
    {
        if (toast?.ActionCallback != null)
        {
            toast.ActionCallback.Invoke();
            Toasts.Remove(toast);
        }
    }

    public Task<bool> ShowConfirmDialogAsync(
        string title,
        string message,
        string confirmText = "Confirmer",
        string cancelText = "Annuler",
        string iconKey = "IconInfo",
        string accentHex = "#D4AF6A")
    {
        _confirmTcs?.TrySetResult(false);
        _confirmTcs = new TaskCompletionSource<bool>();

        ConfirmDialogTitle = title;
        ConfirmDialogMessage = message;
        ConfirmDialogYesText = confirmText;
        ConfirmDialogNoText = cancelText;
        ConfirmDialogIconKey = iconKey;
        ConfirmDialogAccentHex = accentHex;
        ConfirmDialogShowCancel = !string.IsNullOrWhiteSpace(cancelText);
        IsConfirmDialogOpen = true;

        return _confirmTcs.Task;
    }

    [RelayCommand]
    private void ConfirmDialogAccept()
    {
        IsConfirmDialogOpen = false;
        _confirmTcs?.TrySetResult(true);
    }

    [RelayCommand]
    private void ConfirmDialogCancel()
    {
        IsConfirmDialogOpen = false;
        _confirmTcs?.TrySetResult(false);
    }

    private Task LogAuditAsync(string action, string entite, string entiteId, string details)
    {
        var email = _authService.CurrentStaff?.Email ?? StaffNomComplet;
        return _auditService.EnregistrerAsync(email, StaffRole, action, entite, entiteId, details);
    }

    // ==========================================
    // CHARGEMENT GLOBAL
    // ==========================================
    [RelayCommand]
    public async Task ChargerDonneesAsync()
    {
        IsBusy = true;
        try
        {
            await EnsureCatalogueEtPromosSeededAsync();
            await ChargerStatistiquesAsync();
            await ChargerAlertesAsync();
            await ChargerChambresAsync();
            await ChargerReservationsAsync();
            await ChargerTapeChartAsync();
            await ChargerClientsAsync();
            await ChargerTarifsAsync();
            ChargerParametresSmtp();
            ChargerArchivesEmails();
            if (IsAdmin)
            {
                await ChargerEmployesAsync();
                await ChargerCodesPromoAsync();
                await ChargerAvisClientsAsync();
                await ChargerAuditLogsAsync();
            }
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    public async Task ChargerStatistiquesAsync()
    {
        try
        {
            TotalChambres = await _context.Chambres.CountAsync();
            ChambresDisponibles = await _context.Chambres.CountAsync(c => c.Statut == StatutChambre.Disponible);
            ChambresANettoyerCount = await _context.Chambres.CountAsync(c => c.Proprete == StatutProprete.ANettoyer);
            TotalReservations = await _context.Reservations.CountAsync();
            ReservationsConfirmees = await _context.Reservations.CountAsync(r => r.Statut == StatutReservation.Confirmee || r.Statut == StatutReservation.EnSejour);
            TotalClients = await _context.Clients.CountAsync();

            var aujourdHui = DateTime.Today;
            ArriveesAujourdhui = await _context.Reservations
                .CountAsync(r => r.Statut != StatutReservation.Annulee && r.Statut != StatutReservation.Terminee && r.DateArrivee.Date == aujourdHui);
            DepartsAujourdhui = await _context.Reservations
                .CountAsync(r => (r.Statut == StatutReservation.Confirmee || r.Statut == StatutReservation.EnSejour) && r.DateDepart.Date == aujourdHui);
            EnSejourAujourdhuiCount = await _context.Reservations
                .CountAsync(r => r.Statut == StatutReservation.EnSejour);

            var arrList = await _context.Reservations
                .AsNoTracking()
                .Include(r => r.Client)
                .Include(r => r.Chambre).ThenInclude(c => c!.TypeChambre)
                .Include(r => r.Paiements)
                .Where(r => r.Statut != StatutReservation.Annulee && r.Statut != StatutReservation.Terminee && r.DateArrivee.Date == aujourdHui)
                .OrderBy(r => r.Chambre!.Numero)
                .ToListAsync();
            ArriveesDuJourList = new ObservableCollection<ReservationListItem>(arrList.Select(r => new ReservationListItem { Reservation = r }));

            var depList = await _context.Reservations
                .AsNoTracking()
                .Include(r => r.Client)
                .Include(r => r.Chambre).ThenInclude(c => c!.TypeChambre)
                .Include(r => r.Paiements)
                .Where(r => (r.Statut == StatutReservation.Confirmee || r.Statut == StatutReservation.EnSejour) && r.DateDepart.Date == aujourdHui)
                .OrderBy(r => r.Chambre!.Numero)
                .ToListAsync();
            DepartsDuJourList = new ObservableCollection<ReservationListItem>(depList.Select(r => new ReservationListItem { Reservation = r }));

            var reservationsActives = await _context.Reservations
                .AsNoTracking()
                .Where(r => r.Statut != StatutReservation.Annulee)
                .ToListAsync();

            var ca = reservationsActives.Sum(r => r.MontantTotal);
            ChiffreAffairesTotal = $"{ca:N2} DH";

            var encaisse = await _context.Paiements
                .Where(p => p.Reservation != null && p.Reservation.Statut != StatutReservation.Annulee)
                .SumAsync(p => (decimal?)p.Montant) ?? 0m;
            TotalEncaisse = $"{encaisse:N2} DH";

            // ADR & RevPAR
            var totalNuitsVendues = reservationsActives.Sum(r => Math.Max(1, (int)(r.DateDepart.Date - r.DateArrivee.Date).TotalDays));
            var adr = totalNuitsVendues > 0 ? ca / totalNuitsVendues : 0m;
            AdrText = $"{adr:N2} DH";

            // RevPAR sur les 30 derniers jours
            var revPar = TotalChambres > 0 ? ca / (TotalChambres * 30m) : 0m;
            RevParText = $"{revPar:N2} DH";

            // Occupation aujourd'hui réelle (chambres occupées aujourd'hui ou en maintenance)
            var occupeesAujourdhui = await _context.Reservations
                .CountAsync(r => r.Statut != StatutReservation.Annulee && r.DateArrivee.Date <= aujourdHui && r.DateDepart.Date > aujourdHui);

            if (TotalChambres > 0)
            {
                var taux = (double)occupeesAujourdhui / TotalChambres * 100.0;
                TauxOccupation = $"{taux:F0} %";
            }
            else
            {
                TauxOccupation = "0 %";
            }

            // Graphique CA des 14 derniers jours
            var startChart = aujourdHui.AddDays(-13);
            var paiementsRecents = await _context.Paiements
                .AsNoTracking()
                .Where(p => p.DatePaiement.Date >= startChart && p.Reservation != null && p.Reservation.Statut != StatutReservation.Annulee)
                .ToListAsync();

            var bars = new List<DailyRevenueBar>();
            for (int i = 0; i < 14; i++)
            {
                var d = startChart.AddDays(i);
                var sum = paiementsRecents.Where(p => p.DatePaiement.Date == d).Sum(p => p.Montant);
                // Si aucun paiement ce jour, afficher le CA réservations créées ce jour pour que le graphique soit informatif
                if (sum == 0)
                {
                    sum = reservationsActives.Where(r => r.DateArrivee.Date <= d && r.DateDepart.Date > d)
                        .Sum(r => Math.Round(r.MontantTotal / Math.Max(1, (r.DateDepart - r.DateArrivee).Days), 0));
                }
                bars.Add(new DailyRevenueBar
                {
                    Label = d.ToString("dd/MM"),
                    Montant = sum,
                    Tooltip = $"{d:dddd dd MMM} : {sum:N2} DH"
                });
            }

            var maxVal = bars.Max(b => b.Montant);
            foreach (var b in bars)
            {
                b.BarHeight = maxVal > 0 ? Math.Max(6, (double)(b.Montant / maxVal) * 100.0) : 8;
            }
            Revenus14Jours = new ObservableCollection<DailyRevenueBar>(bars);
        }
        catch (Exception ex)
        {
            ShowToast("Erreur statistiques", ex.Message, ToastKind.Error);
        }
    }

    private const int PageSize = 12;

    private static List<T> Paginate<T>(IReadOnlyList<T> items, ref int page, int pageSize, out int totalPages, out string label, string unit)
    {
        totalPages = Math.Max(1, (int)Math.Ceiling(items.Count / (double)pageSize));
        if (page < 1) page = 1;
        if (page > totalPages) page = totalPages;
        label = $"Page {page} / {totalPages} · {items.Count} {unit}";
        return items.Skip((page - 1) * pageSize).Take(pageSize).ToList();
    }

    // ==========================================
    // MÉTHODES CHAMBRES & HOUSEKEEPING (BO-05)
    // ==========================================
    partial void OnSearchChambreQueryChanged(string value) { ChambresPage = 1; _ = ChargerChambresAsync(); }
    partial void OnFilterStatutChambreChanged(string value) { ChambresPage = 1; _ = ChargerChambresAsync(); }
    partial void OnFilterPropreteChambreChanged(string value) { ChambresPage = 1; _ = ChargerChambresAsync(); }
    partial void OnSortChambreChanged(string value) { ChambresPage = 1; _ = ChargerChambresAsync(); }

    [RelayCommand]
    public void ChambresPrevPage() { if (ChambresPage > 1) { ChambresPage--; _ = ChargerChambresAsync(); } }

    [RelayCommand]
    public void ChambresNextPage() { if (ChambresPage < ChambresTotalPages) { ChambresPage++; _ = ChargerChambresAsync(); } }

    [RelayCommand]
    public async Task ChargerChambresAsync()
    {
        try
        {
            var prevTypeId = SelectedTypeChambre?.Id;
            var types = await _context.TypesChambres
                .AsNoTracking()
                .Include(t => t.Images)
                .Include(t => t.Chambres)
                .OrderBy(t => t.Capacite)
                .ThenBy(t => t.Libelle)
                .ToListAsync();
            TypesChambres = new ObservableCollection<TypeChambre>(types);
            if (types.Any() && NouveauTypeChambreId == 0)
            {
                NouveauTypeChambreId = types.First().Id;
            }
            if (prevTypeId.HasValue)
            {
                SelectedTypeChambre = types.FirstOrDefault(t => t.Id == prevTypeId.Value);
            }
            else if (SelectedTypeChambre == null && types.Any())
            {
                SelectedTypeChambre = types.First();
            }

            var query = _context.Chambres
                .AsNoTracking()
                .Include(c => c.TypeChambre)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(SearchChambreQuery))
            {
                var q = SearchChambreQuery.Trim().ToLower();
                query = query.Where(c =>
                    c.Numero.ToLower().Contains(q) ||
                    (c.TypeChambre != null && c.TypeChambre.Libelle.ToLower().Contains(q)));
            }

            if (FilterStatutChambre != "Toutes" && Enum.TryParse<StatutChambre>(FilterStatutChambre, out var statut))
            {
                query = query.Where(c => c.Statut == statut);
            }

            if (FilterPropreteChambre != "Toutes" && Enum.TryParse<StatutProprete>(FilterPropreteChambre, out var proprete))
            {
                query = query.Where(c => c.Proprete == proprete);
            }

            query = SortChambre switch
            {
                "Numéro (Z→A)" => query.OrderByDescending(c => c.Numero),
                "Étage (croissant)" => query.OrderBy(c => c.Etage).ThenBy(c => c.Numero),
                "Catégorie" => query.OrderBy(c => c.TypeChambre!.Libelle).ThenBy(c => c.Numero),
                "Statut" => query.OrderBy(c => c.Statut).ThenBy(c => c.Numero),
                _ => query.OrderBy(c => c.Numero)
            };

            var all = await query.ToListAsync();
            var page = ChambresPage;
            var paged = Paginate(all, ref page, PageSize, out var totalPages, out var label, "chambre(s)");
            ChambresPage = page;
            ChambresTotalPages = totalPages;
            ChambresPageLabel = label;
            Chambres = new ObservableCollection<Chambre>(paged);
        }
        catch (Exception ex)
        {
            ShowToast("Erreur chambres", ex.Message, ToastKind.Error);
        }
    }

    [RelayCommand]
    public async Task ChangerStatutChambreAsync(string nouveauStatutStr)
    {
        if (SelectedChambre == null)
        {
            ShowToast("Sélection requise", "Veuillez d'abord sélectionner une chambre dans le tableau.", ToastKind.Warning);
            return;
        }

        if (Enum.TryParse<StatutChambre>(nouveauStatutStr, out var nouveauStatut))
        {
            var chambre = await _context.Chambres.FindAsync(SelectedChambre.Id);
            if (chambre != null)
            {
                chambre.Statut = nouveauStatut;
                await _context.SaveChangesAsync();
                await LogAuditAsync("Statut Chambre", "Chambre", chambre.Numero, $"Statut changé en {nouveauStatut}");
                await ChargerChambresAsync();
                await ChargerStatistiquesAsync();
                await ChargerAlertesAsync();
                ShowToast("Statut mis à jour", $"La chambre N° {chambre.Numero} est maintenant : {nouveauStatut}.", ToastKind.Success);
            }
        }
    }

    [RelayCommand]
    public async Task ChangerPropreteChambreAsync(string nouvellePropreteStr)
    {
        if (SelectedChambre == null)
        {
            ShowToast("Sélection requise", "Veuillez d'abord sélectionner une chambre dans le tableau.", ToastKind.Warning);
            return;
        }

        if (Enum.TryParse<StatutProprete>(nouvellePropreteStr, out var proprete))
        {
            var chambre = await _context.Chambres.FindAsync(SelectedChambre.Id);
            if (chambre != null)
            {
                chambre.Proprete = proprete;
                await _context.SaveChangesAsync();
                await LogAuditAsync("Housekeeping", "Chambre", chambre.Numero, $"Propreté passée à {proprete}");
                await ChargerChambresAsync();
                await ChargerStatistiquesAsync();
                await ChargerTapeChartAsync();
                ShowToast("Housekeeping mis à jour", $"Chambre N° {chambre.Numero} : {proprete}.", ToastKind.Success);
            }
        }
    }

    [RelayCommand]
    public async Task AjouterChambreAsync()
    {
        if (string.IsNullOrWhiteSpace(NouveauNumeroChambre))
        {
            ShowToast("Champ requis", "Veuillez renseigner le numéro de la chambre.", ToastKind.Warning);
            return;
        }

        if (NouvelEtage < 0)
        {
            ShowToast("Étage invalide", "Le numéro d'étage doit être positif ou nul.", ToastKind.Warning);
            return;
        }

        if (NouveauTypeChambreId <= 0)
        {
            ShowToast("Catégorie requise", "Veuillez sélectionner une catégorie de chambre.", ToastKind.Warning);
            return;
        }

        var numeroClean = NouveauNumeroChambre.Trim();
        var existe = await _context.Chambres.AnyAsync(c => c.Numero == numeroClean);
        if (existe)
        {
            ShowToast("Doublon détecté", $"La chambre N° {numeroClean} existe déjà.", ToastKind.Warning);
            return;
        }

        var nouvelleChambre = new Chambre
        {
            Numero = numeroClean,
            Etage = NouvelEtage,
            TypeChambreId = NouveauTypeChambreId,
            Statut = StatutChambre.Disponible
        };

        _context.Chambres.Add(nouvelleChambre);
        await _context.SaveChangesAsync();

        NouveauNumeroChambre = string.Empty;
        await ChargerChambresAsync();
        await ChargerStatistiquesAsync();
        ShowToast("Chambre ajoutée", $"La chambre N° {numeroClean} (Étage {NouvelEtage}) a été ajoutée avec succès.", ToastKind.Success);
    }

    [RelayCommand]
    public async Task SupprimerChambreAsync()
    {
        if (!IsAdmin)
        {
            ShowToast("Accès refusé", "Seul l'administrateur peut supprimer une chambre.", ToastKind.Warning);
            return;
        }

        if (SelectedChambre == null)
        {
            ShowToast("Sélection requise", "Veuillez sélectionner la chambre à supprimer.", ToastKind.Warning);
            return;
        }

        var aReservations = await _context.Reservations.AnyAsync(r => r.ChambreId == SelectedChambre.Id);
        if (aReservations)
        {
            ShowToast("Suppression impossible", $"La chambre N° {SelectedChambre.Numero} est liée à des réservations existantes. Passez-la en 'HorsService'.", ToastKind.Warning);
            return;
        }

        var ok = await ShowConfirmDialogAsync(
            "Supprimer la chambre",
            $"Voulez-vous vraiment supprimer définitivement la chambre N° {SelectedChambre.Numero} ?",
            "Supprimer", "Annuler", "IconTrash2", "#B5372A");

        if (!ok) return;

        var dbChambre = await _context.Chambres.FindAsync(SelectedChambre.Id);
        if (dbChambre != null)
        {
            _context.Chambres.Remove(dbChambre);
            await _context.SaveChangesAsync();
            await ChargerChambresAsync();
            await ChargerStatistiquesAsync();
            ShowToast("Chambre supprimée", $"La chambre N° {dbChambre.Numero} a été supprimée.", ToastKind.Info);
        }
    }

    // ==========================================
    // MÉTHODES RÉSERVATIONS & PAIEMENTS (BO-06 / BO-07)
    // ==========================================
    partial void OnSelectedReservationChanged(ReservationListItem? value)
    {
        HasSelectedReservation = value != null;
        if (value != null)
        {
            var reste = value.ResteAPayer;
            MontantPaiement = reste > 0 ? reste : 0m;
            SelectedReservationPaiements = new ObservableCollection<Paiement>(
                value.Reservation.Paiements.OrderByDescending(p => p.DatePaiement));
            SelectedReservationPrestations = new ObservableCollection<ReservationPrestation>(
                value.Reservation.Prestations.OrderByDescending(p => p.DateAjout));
        }
        else
        {
            MontantPaiement = 0m;
            SelectedReservationPaiements = new ObservableCollection<Paiement>();
            SelectedReservationPrestations = new ObservableCollection<ReservationPrestation>();
        }
    }

    partial void OnSearchReservationQueryChanged(string value) { ReservationsPage = 1; _ = ChargerReservationsAsync(); }
    partial void OnFilterStatutReservationChanged(string value) { ReservationsPage = 1; _ = ChargerReservationsAsync(); }
    partial void OnSortReservationChanged(string value) { ReservationsPage = 1; _ = ChargerReservationsAsync(); }

    [RelayCommand]
    public void ReservationsPrevPage() { if (ReservationsPage > 1) { ReservationsPage--; _ = ChargerReservationsAsync(); } }

    [RelayCommand]
    public void ReservationsNextPage() { if (ReservationsPage < ReservationsTotalPages) { ReservationsPage++; _ = ChargerReservationsAsync(); } }

    [RelayCommand]
    public async Task ChargerReservationsAsync()
    {
        try
        {
            var prestations = await _context.Prestations.AsNoTracking().Where(p => p.EstActif).OrderBy(p => p.Libelle).ToListAsync();
            CataloguePrestations = new ObservableCollection<Prestation>(prestations);
            if (prestations.Any() && SelectedPrestationIdForAdd == 0)
            {
                SelectedPrestationIdForAdd = prestations.First().Id;
            }

            var query = _context.Reservations
                .AsNoTracking()
                .Include(r => r.Client)
                .Include(r => r.Chambre)
                    .ThenInclude(c => c!.TypeChambre)
                .Include(r => r.Paiements)
                .Include(r => r.Prestations)
                .Include(r => r.CodePromo)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(SearchReservationQuery))
            {
                var q = SearchReservationQuery.Trim().ToLower();
                query = query.Where(r =>
                    r.Reference.ToString().ToLower().Contains(q) ||
                    (r.Client != null && (r.Client.Nom.ToLower().Contains(q) || r.Client.Prenom.ToLower().Contains(q) || r.Client.Email.ToLower().Contains(q))) ||
                    (r.Chambre != null && r.Chambre.Numero.ToLower().Contains(q)));
            }

            if (FilterStatutReservation != "Toutes" && Enum.TryParse<StatutReservation>(FilterStatutReservation, out var statut))
            {
                query = query.Where(r => r.Statut == statut);
            }

            query = SortReservation switch
            {
                "Arrivée (récente)" => query.OrderByDescending(r => r.DateArrivee),
                "Arrivée (ancienne)" => query.OrderBy(r => r.DateArrivee),
                "Montant (décroissant)" => query.OrderByDescending(r => r.MontantTotal),
                "Montant (croissant)" => query.OrderBy(r => r.MontantTotal),
                "Client (A→Z)" => query.OrderBy(r => r.Client!.Nom).ThenBy(r => r.Client!.Prenom),
                _ => query.OrderByDescending(r => r.DateCreation)
            };

            var prevSelectedId = SelectedReservation?.Id;
            var allItems = await query.ToListAsync();
            var allRows = allItems.Select(r => new ReservationListItem { Reservation = r }).ToList();
            var page = ReservationsPage;
            var pagedRows = Paginate(allRows, ref page, PageSize, out var totalPages, out var label, "réservation(s)");
            ReservationsPage = page;
            ReservationsTotalPages = totalPages;
            ReservationsPageLabel = label;
            Reservations = new ObservableCollection<ReservationListItem>(pagedRows);

            if (prevSelectedId.HasValue)
            {
                SelectedReservation = pagedRows.FirstOrDefault(r => r.Id == prevSelectedId.Value);
            }
        }
        catch (Exception ex)
        {
            ShowToast("Erreur réservations", ex.Message, ToastKind.Error);
        }
    }

    // Création d'une réservation à la réception
    partial void OnNewResDateArriveeChanged(DateTime value) => _ = RafraichirDisponibilitesModalAsync();
    partial void OnNewResDateDepartChanged(DateTime value) => _ = RafraichirDisponibilitesModalAsync();
    partial void OnNewResChambreIdChanged(int value) => _ = CalculerEstimationModalAsync();

    [RelayCommand]
    public async Task OuvrirNouvelleReservationAsync()
    {
        NewResDateArrivee = DateTime.Today;
        NewResDateDepart = DateTime.Today.AddDays(1);
        NewResNbPersonnes = 2;
        NewResEnvoyerEmail = true;

        if (Clients.Any() && NewResClientId == 0)
        {
            NewResClientId = Clients.First().Id;
        }

        await RafraichirDisponibilitesModalAsync();
        IsNewReservationModalOpen = true;
    }

    [RelayCommand]
    public void FermerNouvelleReservation()
    {
        IsNewReservationModalOpen = false;
    }

    private async Task RafraichirDisponibilitesModalAsync()
    {
        try
        {
            if (NewResDateDepart <= NewResDateArrivee)
            {
                ChambresDisponiblesPourRes = new ObservableCollection<Chambre>();
                NewResMontantEstimeText = "Dates invalides";
                return;
            }

            var dispos = await _reservationService.RechercherDisponibilitesAsync(NewResDateArrivee, NewResDateDepart);
            var ids = dispos.Select(d => d.ChambreId).ToHashSet();
            var chambresDispo = await _context.Chambres
                .AsNoTracking()
                .Include(c => c.TypeChambre)
                .Where(c => ids.Contains(c.Id))
                .OrderBy(c => c.Numero)
                .ToListAsync();

            ChambresDisponiblesPourRes = new ObservableCollection<Chambre>(chambresDispo);
            if (chambresDispo.Any() && !chambresDispo.Any(c => c.Id == NewResChambreId))
            {
                NewResChambreId = chambresDispo.First().Id;
            }

            await CalculerEstimationModalAsync();
        }
        catch { }
    }

    private async Task CalculerEstimationModalAsync()
    {
        if (NewResChambreId <= 0 || NewResDateDepart <= NewResDateArrivee)
        {
            NewResMontantEstimeText = "0,00 DH";
            return;
        }

        var ch = ChambresDisponiblesPourRes.FirstOrDefault(c => c.Id == NewResChambreId);
        if (ch != null)
        {
            var montant = await _reservationService.CalculerMontantTotalAsync(ch.TypeChambreId, NewResDateArrivee, NewResDateDepart);
            NewResMontantEstimeText = $"{montant:N2} DH";
        }
    }

    [RelayCommand]
    public async Task CreerReservationReceptionAsync()
    {
        if (NewResClientId <= 0)
        {
            ShowToast("Client requis", "Veuillez sélectionner un client (ou créez sa fiche dans l'onglet Clients).", ToastKind.Warning);
            return;
        }

        if (NewResChambreId <= 0)
        {
            ShowToast("Chambre requise", "Aucune chambre disponible sélectionnée pour ces dates.", ToastKind.Warning);
            return;
        }

        var result = await _reservationService.CreerReservationAsync(new ReservationRequestDto
        {
            ClientId = NewResClientId,
            ChambreId = NewResChambreId,
            DateArrivee = NewResDateArrivee,
            DateDepart = NewResDateDepart,
            NbPersonnes = NewResNbPersonnes,
            CreeParUserId = _authService.CurrentStaff?.Id
        });

        if (!result.Succes || result.Reservation == null)
        {
            ShowToast("Réservation refusée", result.MessageErreur ?? "Impossible de créer la réservation.", ToastKind.Error);
            return;
        }

        IsNewReservationModalOpen = false;
        await ChargerReservationsAsync();
        await ChargerStatistiquesAsync();
        await ChargerAlertesAsync();

        var createdRow = Reservations.FirstOrDefault(r => r.Id == result.Reservation.Id);
        if (createdRow != null)
        {
            SelectedReservation = createdRow;
        }

        await LogAuditAsync("Création Réservation", "Reservation",
            $"#{result.Reservation.Reference.ToString()[..8].ToUpperInvariant()}",
            $"Réception · Chambre #{NewResChambreId} · {result.Reservation.MontantTotal:N2} DH");
        await ChargerTapeChartAsync();

        if (NewResEnvoyerEmail)
        {
            var complete = await _reservationService.ObtenirParReferenceAsync(result.Reservation.Reference);
            if (complete != null && !string.IsNullOrWhiteSpace(complete.Client?.Email))
            {
                var pdf = _pdfService.GenererBonReservationPdf(complete);
                var emailRes = await _emailService.EnvoyerConfirmationReservationAsync(complete, pdf);
                ChargerArchivesEmails();
                NotifierResultatEmail("Réservation créée", emailRes, $"Réservation #{result.Reservation.Reference.ToString()[..8]} enregistrée.");
                return;
            }
        }

        ShowToast("Réservation créée", $"La réservation #{result.Reservation.Reference.ToString()[..8]} a été enregistrée.", ToastKind.Success);
    }

    [RelayCommand]
    public async Task ConfirmerReservationAsync()
    {
        if (SelectedReservation == null)
        {
            ShowToast("Sélection requise", "Sélectionnez une réservation à confirmer.", ToastKind.Warning);
            return;
        }

        if (SelectedReservation.Statut == StatutReservation.Annulee)
        {
            ShowToast("Action impossible", "Une réservation annulée ne peut pas être confirmée.", ToastKind.Warning);
            return;
        }

        var res = await _context.Reservations.FindAsync(SelectedReservation.Id);
        if (res != null)
        {
            res.Statut = StatutReservation.Confirmee;
            await _context.SaveChangesAsync();
            await LogAuditAsync("Confirmation", "Reservation", SelectedReservation.ReferenceCourte, "Statut passé à Confirmée");
            await ChargerReservationsAsync();
            await ChargerStatistiquesAsync();
            await ChargerAlertesAsync();
            await ChargerTapeChartAsync();
            ShowToast("Réservation confirmée", $"La réservation {SelectedReservation.ReferenceCourte} est maintenant confirmée.", ToastKind.Success);
        }
    }

    [RelayCommand]
    public async Task CheckInReservationAsync()
    {
        if (SelectedReservation == null)
        {
            ShowToast("Sélection requise", "Sélectionnez une réservation pour effectuer le check-in.", ToastKind.Warning);
            return;
        }

        var (succes, msg) = await _reservationService.CheckInAsync(SelectedReservation.Id);
        if (!succes)
        {
            ShowToast("Check-in impossible", msg, ToastKind.Warning);
            return;
        }

        await LogAuditAsync("Check-in", "Reservation", SelectedReservation.ReferenceCourte, msg);
        await ChargerReservationsAsync();
        await ChargerStatistiquesAsync();
        await ChargerTapeChartAsync();
        ShowToast("Check-in validé", msg, ToastKind.Success);
    }

    [RelayCommand]
    public async Task TerminerReservationAsync()
    {
        if (SelectedReservation == null)
        {
            ShowToast("Sélection requise", "Sélectionnez une réservation pour effectuer le check-out.", ToastKind.Warning);
            return;
        }

        if (SelectedReservation.Statut == StatutReservation.Annulee)
        {
            ShowToast("Action impossible", "Impossible de clôturer une réservation annulée.", ToastKind.Warning);
            return;
        }

        if (SelectedReservation.ResteAPayer > 0)
        {
            var continuer = await ShowConfirmDialogAsync(
                "Solde impayé",
                $"Il reste {SelectedReservation.ResteAPayer:N2} DH à régler sur cette réservation.\nSouhaitez-vous tout de même effectuer le check-out ?",
                "Clôturer quand même", "Annuler", "IconAlertTriangle", "#C68814");
            if (!continuer) return;
        }

        var (succes, msg) = await _reservationService.CheckOutAsync(SelectedReservation.Id);
        if (!succes)
        {
            ShowToast("Erreur check-out", msg, ToastKind.Error);
            return;
        }

        await LogAuditAsync("Check-out", "Reservation", SelectedReservation.ReferenceCourte, msg);

        var complete = await _reservationService.ObtenirParReferenceAsync(SelectedReservation.Reference);
        if (complete != null && !string.IsNullOrWhiteSpace(complete.Client?.Email))
        {
            var emailRes = await _emailService.EnvoyerMerciEtAvisAsync(complete);
            ChargerArchivesEmails();
            if (!emailRes.Succes)
            {
                ShowToast("Note E-mail Check-out", emailRes.Message, ToastKind.Warning);
            }
        }

        await ChargerReservationsAsync();
        await ChargerChambresAsync();
        await ChargerStatistiquesAsync();
        await ChargerAlertesAsync();
        await ChargerTapeChartAsync();
        ShowToast("Check-out effectué", msg, ToastKind.Success);
    }

    [RelayCommand]
    public async Task CheckInDepuisDashboardAsync(ReservationListItem? item)
    {
        if (item == null) return;
        SelectedReservation = Reservations.FirstOrDefault(r => r.Id == item.Id) ?? item;
        await CheckInReservationAsync();
    }

    [RelayCommand]
    public async Task CheckOutDepuisDashboardAsync(ReservationListItem? item)
    {
        if (item == null) return;
        SelectedReservation = Reservations.FirstOrDefault(r => r.Id == item.Id) ?? item;
        await TerminerReservationAsync();
    }

    [RelayCommand]
    public void OuvrirReservationDepuisDashboard(ReservationListItem? item)
    {
        if (item == null) return;
        var match = Reservations.FirstOrDefault(r => r.Id == item.Id);
        if (match != null) SelectedReservation = match;
        SetTab("Reservations");
    }

    [RelayCommand]
    public async Task AjouterPrestationReservationAsync()
    {
        if (SelectedReservation == null)
        {
            ShowToast("Sélection requise", "Sélectionnez une réservation avant d'ajouter une prestation.", ToastKind.Warning);
            return;
        }

        if (SelectedPrestationIdForAdd <= 0)
        {
            ShowToast("Prestation requise", "Choisissez une prestation dans la liste.", ToastKind.Warning);
            return;
        }

        var (succes, msg) = await _reservationService.AjouterPrestationAsync(
            SelectedReservation.Id, SelectedPrestationIdForAdd, Math.Max(1, QuantitePrestationAdd));

        if (!succes)
        {
            ShowToast("Ajout impossible", msg, ToastKind.Warning);
            return;
        }

        await LogAuditAsync("Ajout Extra", "Reservation", SelectedReservation.ReferenceCourte, msg);
        QuantitePrestationAdd = 1;
        await ChargerReservationsAsync();
        await ChargerStatistiquesAsync();
        ShowToast("Extra ajouté au folio", msg, ToastKind.Success);
    }

    [RelayCommand]
    public void GenererFacturePdf(ReservationListItem? item)
    {
        var target = item ?? SelectedReservation;
        if (target == null)
        {
            ShowToast("Sélection requise", "Sélectionnez une réservation pour éditer la facture PDF.", ToastKind.Warning);
            return;
        }

        try
        {
            var pdfBytes = _pdfService.GenererFacturePdf(target.Reservation);
            var tempPath = Path.Combine(Path.GetTempPath(), $"Facture_MaisonZellige_{target.Reference.ToString()[..8].ToUpperInvariant()}.pdf");
            File.WriteAllBytes(tempPath, pdfBytes);

            Process.Start(new ProcessStartInfo(tempPath) { UseShellExecute = true });
            ShowToast("Facture PDF générée", $"La facture officielle (TVA & taxe de séjour) de {target.ReferenceCourte} est ouverte.", ToastKind.Success);
        }
        catch (Exception ex)
        {
            ShowToast("Erreur Facture PDF", ex.Message, ToastKind.Error);
        }
    }

    [RelayCommand]
    public async Task AnnulerReservationAsync()
    {
        if (SelectedReservation == null)
        {
            ShowToast("Sélection requise", "Sélectionnez d'abord une réservation.", ToastKind.Warning);
            return;
        }

        if (SelectedReservation.Statut == StatutReservation.Annulee)
        {
            ShowToast("Déjà annulée", "Cette réservation est déjà annulée.", ToastKind.Info);
            return;
        }

        var confirm = await ShowConfirmDialogAsync(
            "Annuler la réservation",
            $"Confirmez-vous l'annulation de la réservation {SelectedReservation.ReferenceCourte} ({SelectedReservation.ClientNomComplet}) ?",
            "Annuler la réservation", "Conserver", "IconXCircle", "#B5372A");

        if (confirm)
        {
            var targetRef = SelectedReservation.Reference;
            var res = await _context.Reservations.FindAsync(SelectedReservation.Id);
            if (res != null)
            {
                res.Annuler();
                await _context.SaveChangesAsync();
                await LogAuditAsync("Annulation", "Reservation", SelectedReservation.ReferenceCourte, $"Annulée par {StaffNomComplet}");

                var complete = await _reservationService.ObtenirParReferenceAsync(targetRef);
                if (complete != null && !string.IsNullOrWhiteSpace(complete.Client?.Email))
                {
                    await _emailService.EnvoyerAnnulationReservationAsync(complete, "Annulation enregistrée par la réception");
                    ChargerArchivesEmails();
                }

                await ChargerReservationsAsync();
                await ChargerStatistiquesAsync();
                await ChargerAlertesAsync();
                await ChargerTapeChartAsync();
                ShowToast("Réservation annulée", $"La réservation {SelectedReservation.ReferenceCourte} a été annulée.", ToastKind.Info);
            }
        }
    }

    [RelayCommand]
    public async Task EnregistrerPaiementAsync()
    {
        if (SelectedReservation == null)
        {
            ShowToast("Sélection requise", "Veuillez d'abord sélectionner une réservation.", ToastKind.Warning);
            return;
        }

        if (SelectedReservation.Statut == StatutReservation.Annulee)
        {
            ShowToast("Paiement bloqué", "Impossible d'encaisser un paiement sur une réservation annulée.", ToastKind.Error);
            return;
        }

        if (MontantPaiement <= 0)
        {
            ShowToast("Montant invalide", "Veuillez saisir un montant strictement supérieur à zéro.", ToastKind.Warning);
            return;
        }

        var reste = SelectedReservation.ResteAPayer;
        if (reste <= 0)
        {
            ShowToast("Déjà réglée", "Cette réservation est déjà intégralement payée.", ToastKind.Info);
            return;
        }

        if (MontantPaiement > reste)
        {
            ShowToast("Dépassement RG5", $"Le montant ({MontantPaiement:N2} DH) dépasse le reste à payer ({reste:N2} DH).", ToastKind.Warning);
            return;
        }

        var paiement = new Paiement
        {
            ReservationId = SelectedReservation.Id,
            Montant = MontantPaiement,
            Mode = ModePaiementSelectionne,
            DatePaiement = DateTime.UtcNow
        };

        _context.Paiements.Add(paiement);

        var dbRes = await _context.Reservations.FindAsync(SelectedReservation.Id);
        if (dbRes != null && dbRes.Statut == StatutReservation.EnAttente)
        {
            dbRes.Statut = StatutReservation.Confirmee;
        }

        await _context.SaveChangesAsync();

        var montantEncaisse = MontantPaiement;
        var targetRef = SelectedReservation.Reference;
        await LogAuditAsync("Encaissement", "Paiement", SelectedReservation.ReferenceCourte, $"{montantEncaisse:N2} DH ({ModePaiementSelectionne})");

        await ChargerReservationsAsync();
        await ChargerStatistiquesAsync();
        await ChargerAlertesAsync();

        // Envoi du reçu de paiement par e-mail si le client a une adresse e-mail
        var complete = await _reservationService.ObtenirParReferenceAsync(targetRef);
        if (complete != null && !string.IsNullOrWhiteSpace(complete.Client?.Email))
        {
            var pdfBytes = _pdfService.GenererBonReservationPdf(complete);
            var emailRes = await _emailService.EnvoyerConfirmationPaiementAsync(complete, paiement, pdfBytes);
            ChargerArchivesEmails();
            NotifierResultatEmail($"Paiement de {montantEncaisse:N2} DH encaissé", emailRes, $"Mode : {ModePaiementSelectionne}.");
            return;
        }

        ShowToast("Paiement enregistré", $"Encaissement de {montantEncaisse:N2} DH ({ModePaiementSelectionne}) validé avec succès.", ToastKind.Success);
    }

    [RelayCommand]
    public void GenererBonPdf(ReservationListItem? item)
    {
        var target = item ?? SelectedReservation;
        if (target == null)
        {
            ShowToast("Sélection requise", "Sélectionnez une réservation pour générer son bon PDF.", ToastKind.Warning);
            return;
        }

        try
        {
            var pdfBytes = _pdfService.GenererBonReservationPdf(target.Reservation);
            var tempPath = Path.Combine(Path.GetTempPath(), $"Bon_Reservation_{target.Reference.ToString()[..8]}.pdf");
            File.WriteAllBytes(tempPath, pdfBytes);

            Process.Start(new ProcessStartInfo(tempPath) { UseShellExecute = true });
            ShowToast("Bon PDF généré", $"Le bon de réservation {target.ReferenceCourte} avec QR Code est ouvert.", ToastKind.Success);
        }
        catch (Exception ex)
        {
            ShowToast("Erreur PDF", ex.Message, ToastKind.Error);
        }
    }

    [RelayCommand]
    public async Task EnvoyerEmailConfirmationAsync(ReservationListItem? item)
    {
        var target = item ?? SelectedReservation;
        if (target == null)
        {
            ShowToast("Sélection requise", "Veuillez d'abord sélectionner une réservation.", ToastKind.Warning);
            return;
        }

        if (string.IsNullOrWhiteSpace(target.ClientEmail))
        {
            ShowToast("E-mail manquant", "Le client sélectionné n'a pas d'adresse e-mail renseignée.", ToastKind.Warning);
            return;
        }

        IsBusy = true;
        try
        {
            var pdfBytes = _pdfService.GenererBonReservationPdf(target.Reservation);
            var emailRes = await _emailService.EnvoyerConfirmationReservationAsync(target.Reservation, pdfBytes);
            ChargerArchivesEmails();
            NotifierResultatEmail("Envoi du Bon par E-mail", emailRes, $"Destinataire : {target.ClientEmail}");
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void NotifierResultatEmail(string titre, EmailSendResult res, string contextMsg)
    {
        if (!res.Succes)
        {
            ShowToast(titre, $"{contextMsg} — {res.Message}", ToastKind.Error);
            return;
        }

        if (res.EstModeSimulation)
        {
            ShowToast(
                titre,
                $"{contextMsg} E-mail archivé localement (.eml). Configurez SMTP pour l'envoi réel.",
                ToastKind.Info,
                !string.IsNullOrEmpty(res.CheminArchiveEml) ? "Aperçu e-mail" : null,
                !string.IsNullOrEmpty(res.CheminArchiveEml) ? () => OuvrirApercuEmail(res.CheminArchiveEml!) : null);
        }
        else
        {
            ShowToast(titre, $"{contextMsg} {res.Message}", ToastKind.Success);
        }
    }

    // ==========================================
    // EXPORTS EXCEL & CSV (BO-09)
    // ==========================================
    [RelayCommand]
    public async Task ExporterChambresExcelAsync()
    {
        try
        {
            var allChambres = await _context.Chambres.AsNoTracking().Include(c => c.TypeChambre).OrderBy(c => c.Numero).ToListAsync();
            if (allChambres.Count == 0)
            {
                ShowToast("Export vide", "Aucune chambre à exporter.", ToastKind.Info);
                return;
            }

            var bytes = _excelExportService.ExporterChambresExcel(allChambres);
            var sfd = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "Fichier Excel (*.xlsx)|*.xlsx",
                FileName = $"Inventaire_Chambres_{DateTime.Now:yyyyMMdd_HHmm}.xlsx"
            };

            if (sfd.ShowDialog() == true)
            {
                File.WriteAllBytes(sfd.FileName, bytes);
                ShowToast("Export Excel réussi", "Inventaire des chambres exporté.", ToastKind.Success, "Ouvrir", () => OuvrirFichier(sfd.FileName));
            }
        }
        catch (Exception ex)
        {
            ShowToast("Erreur Export Excel", ex.Message, ToastKind.Error);
        }
    }

    [RelayCommand]
    public async Task ExporterReservationsExcelAsync()
    {
        try
        {
            var allRes = await _context.Reservations.AsNoTracking()
                .Include(r => r.Client)
                .Include(r => r.Chambre).ThenInclude(c => c!.TypeChambre)
                .Include(r => r.Paiements)
                .OrderByDescending(r => r.DateCreation)
                .ToListAsync();
            if (allRes.Count == 0)
            {
                ShowToast("Export vide", "Aucune réservation à exporter.", ToastKind.Info);
                return;
            }

            var bytes = _excelExportService.ExporterReservationsExcel(allRes);
            var sfd = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "Fichier Excel (*.xlsx)|*.xlsx",
                FileName = $"Reservations_Hotel_{DateTime.Now:yyyyMMdd_HHmm}.xlsx"
            };

            if (sfd.ShowDialog() == true)
            {
                File.WriteAllBytes(sfd.FileName, bytes);
                ShowToast("Export Excel réussi", "Liste des réservations exportée.", ToastKind.Success, "Ouvrir", () => OuvrirFichier(sfd.FileName));
            }
        }
        catch (Exception ex)
        {
            ShowToast("Erreur Export Excel", ex.Message, ToastKind.Error);
        }
    }

    [RelayCommand]
    public async Task ExporterReservationsCsvAsync()
    {
        try
        {
            var allRes = await _context.Reservations.AsNoTracking()
                .Include(r => r.Client)
                .Include(r => r.Chambre).ThenInclude(c => c!.TypeChambre)
                .Include(r => r.Paiements)
                .OrderByDescending(r => r.DateCreation)
                .ToListAsync();
            if (allRes.Count == 0)
            {
                ShowToast("Export vide", "Aucune réservation à exporter.", ToastKind.Info);
                return;
            }

            var bytes = _excelExportService.ExporterReservationsCsv(allRes);
            var sfd = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "Fichier CSV (*.csv)|*.csv",
                FileName = $"Reservations_Hotel_{DateTime.Now:yyyyMMdd_HHmm}.csv"
            };

            if (sfd.ShowDialog() == true)
            {
                File.WriteAllBytes(sfd.FileName, bytes);
                ShowToast("Export CSV réussi", "Fichier CSV généré avec succès.", ToastKind.Success, "Ouvrir", () => OuvrirFichier(sfd.FileName));
            }
        }
        catch (Exception ex)
        {
            ShowToast("Erreur Export CSV", ex.Message, ToastKind.Error);
        }
    }

    [RelayCommand]
    public async Task ImporterChambresAsync()
    {
        try
        {
            var ofd = new Microsoft.Win32.OpenFileDialog
            {
                Filter = "Fichiers Excel ou CSV (*.xlsx;*.csv)|*.xlsx;*.csv",
                Title = "Importer des chambres (Excel / CSV)"
            };
            if (ofd.ShowDialog() != true) return;

            var rows = _excelExportService.ImporterChambres(ofd.FileName);
            if (rows.Count == 0)
            {
                ShowToast("Import vide", "Aucune ligne valide détectée (colonnes attendues : Numéro, Étage, Catégorie, Statut).", ToastKind.Warning);
                return;
            }

            var types = await _context.TypesChambres.ToListAsync();
            var existingNums = (await _context.Chambres.Select(c => c.Numero).ToListAsync())
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            int importees = 0, ignorees = 0;
            foreach (var r in rows)
            {
                if (existingNums.Contains(r.Numero))
                {
                    ignorees++;
                    continue;
                }

                var type = types.FirstOrDefault(t => t.Libelle.Equals(r.Categorie, StringComparison.OrdinalIgnoreCase))
                           ?? types.FirstOrDefault(t => t.Libelle.Contains(r.Categorie, StringComparison.OrdinalIgnoreCase));

                if (type == null)
                {
                    type = new TypeChambre
                    {
                        Libelle = r.Categorie,
                        Capacite = 2,
                        Description = $"Catégorie {r.Categorie} importée."
                    };
                    _context.TypesChambres.Add(type);
                    await _context.SaveChangesAsync();
                    types.Add(type);
                }

                var statut = Enum.TryParse<StatutChambre>(r.Statut, true, out var st) ? st : StatutChambre.Disponible;
                _context.Chambres.Add(new Chambre
                {
                    Numero = r.Numero,
                    Etage = r.Etage,
                    TypeChambreId = type.Id,
                    Statut = statut,
                    Proprete = StatutProprete.Propre
                });
                existingNums.Add(r.Numero);
                importees++;
            }

            await _context.SaveChangesAsync();
            await LogAuditAsync("Import Chambres", "Chambre", "-", $"{importees} importée(s), {ignorees} ignorée(s)");
            await ChargerChambresAsync();
            await ChargerTapeChartAsync();
            await ChargerStatistiquesAsync();
            ShowToast("Importation terminée", $"{importees} chambre(s) importée(s), {ignorees} doublon(s) ignoré(s).", ToastKind.Success);
        }
        catch (Exception ex)
        {
            ShowToast("Erreur Import Chambres", ex.Message, ToastKind.Error);
        }
    }

    [RelayCommand]
    public async Task ExporterClientsExcelAsync()
    {
        try
        {
            var allClients = await _context.Clients.AsNoTracking().Include(c => c.Reservations).OrderBy(c => c.Nom).ToListAsync();
            if (allClients.Count == 0)
            {
                ShowToast("Export vide", "Aucun client à exporter.", ToastKind.Info);
                return;
            }
            var bytes = _excelExportService.ExporterClientsExcel(allClients);
            var sfd = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "Classeur Excel (*.xlsx)|*.xlsx",
                FileName = $"Clients_Hotel_{DateTime.Now:yyyyMMdd_HHmm}.xlsx"
            };
            if (sfd.ShowDialog() == true)
            {
                File.WriteAllBytes(sfd.FileName, bytes);
                ShowToast("Export Excel réussi", "Liste des clients exportée.", ToastKind.Success, "Ouvrir", () => OuvrirFichier(sfd.FileName));
            }
        }
        catch (Exception ex)
        {
            ShowToast("Erreur Export Clients", ex.Message, ToastKind.Error);
        }
    }

    [RelayCommand]
    public async Task ExporterClientsCsvAsync()
    {
        try
        {
            var allClients = await _context.Clients.AsNoTracking().OrderBy(c => c.Nom).ToListAsync();
            if (allClients.Count == 0)
            {
                ShowToast("Export vide", "Aucun client à exporter.", ToastKind.Info);
                return;
            }
            var bytes = _excelExportService.ExporterClientsCsv(allClients);
            var sfd = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "Fichier CSV (*.csv)|*.csv",
                FileName = $"Clients_Hotel_{DateTime.Now:yyyyMMdd_HHmm}.csv"
            };
            if (sfd.ShowDialog() == true)
            {
                File.WriteAllBytes(sfd.FileName, bytes);
                ShowToast("Export CSV réussi", "Fichier CSV clients généré.", ToastKind.Success, "Ouvrir", () => OuvrirFichier(sfd.FileName));
            }
        }
        catch (Exception ex)
        {
            ShowToast("Erreur Export CSV", ex.Message, ToastKind.Error);
        }
    }

    [RelayCommand]
    public async Task ImporterClientsAsync()
    {
        try
        {
            var ofd = new Microsoft.Win32.OpenFileDialog
            {
                Filter = "Fichiers Excel ou CSV (*.xlsx;*.csv)|*.xlsx;*.csv",
                Title = "Importer des clients (Excel / CSV)"
            };
            if (ofd.ShowDialog() != true) return;

            var rows = _excelExportService.ImporterClients(ofd.FileName);
            if (rows.Count == 0)
            {
                ShowToast("Import vide", "Aucune ligne valide détectée (colonnes attendues : Nom, Prénom, E-mail, Téléphone, Pièce d'Identité).", ToastKind.Warning);
                return;
            }

            var existingEmails = (await _context.Clients.Select(c => c.Email).ToListAsync())
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            int importes = 0, ignorees = 0;
            foreach (var r in rows)
            {
                if (existingEmails.Contains(r.Email))
                {
                    ignorees++;
                    continue;
                }

                _context.Clients.Add(new Client
                {
                    Nom = r.Nom,
                    Prenom = r.Prenom,
                    Email = r.Email,
                    Telephone = string.IsNullOrWhiteSpace(r.Telephone) ? null : r.Telephone,
                    PieceIdentite = string.IsNullOrWhiteSpace(r.PieceIdentite) ? null : r.PieceIdentite,
                    DateCreation = DateTime.UtcNow
                });
                existingEmails.Add(r.Email);
                importes++;
            }

            await _context.SaveChangesAsync();
            await LogAuditAsync("Import Clients", "Client", "-", $"{importes} importé(s), {ignorees} ignoré(s)");
            await ChargerClientsAsync();
            await ChargerStatistiquesAsync();
            ShowToast("Importation terminée", $"{importes} client(s) importé(s), {ignorees} doublon(s) ignoré(s).", ToastKind.Success);
        }
        catch (Exception ex)
        {
            ShowToast("Erreur Import Clients", ex.Message, ToastKind.Error);
        }
    }

    // ==========================================
    // MÉTHODES CLIENTS (BO-03)
    // ==========================================
    partial void OnSearchClientQueryChanged(string value) { ClientsPage = 1; _ = ChargerClientsAsync(); }
    partial void OnSortClientChanged(string value) { ClientsPage = 1; _ = ChargerClientsAsync(); }

    [RelayCommand]
    public void ClientsPrevPage() { if (ClientsPage > 1) { ClientsPage--; _ = ChargerClientsAsync(); } }

    [RelayCommand]
    public void ClientsNextPage() { if (ClientsPage < ClientsTotalPages) { ClientsPage++; _ = ChargerClientsAsync(); } }

    [RelayCommand]
    public async Task ChargerClientsAsync()
    {
        try
        {
            var query = _context.Clients
                .AsNoTracking()
                .Include(c => c.Reservations)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(SearchClientQuery))
            {
                var q = SearchClientQuery.Trim().ToLower();
                query = query.Where(c =>
                    c.Nom.ToLower().Contains(q) ||
                    c.Prenom.ToLower().Contains(q) ||
                    c.Email.ToLower().Contains(q) ||
                    (c.Telephone != null && c.Telephone.Contains(q)));
            }

            query = SortClient switch
            {
                "Nom (A→Z)" => query.OrderBy(c => c.Nom).ThenBy(c => c.Prenom),
                "Nom (Z→A)" => query.OrderByDescending(c => c.Nom).ThenByDescending(c => c.Prenom),
                "Séjours (décroissant)" => query.OrderByDescending(c => c.Reservations.Count).ThenBy(c => c.Nom),
                _ => query.OrderByDescending(c => c.DateCreation)
            };

            var all = await query.ToListAsync();
            var page = ClientsPage;
            var paged = Paginate(all, ref page, PageSize, out var totalPages, out var label, "client(s)");
            ClientsPage = page;
            ClientsTotalPages = totalPages;
            ClientsPageLabel = label;
            Clients = new ObservableCollection<Client>(paged);
        }
        catch (Exception ex)
        {
            ShowToast("Erreur clients", ex.Message, ToastKind.Error);
        }
    }

    [RelayCommand]
    public async Task AjouterClientAsync()
    {
        if (string.IsNullOrWhiteSpace(NouveauClientNom) ||
            string.IsNullOrWhiteSpace(NouveauClientPrenom) ||
            string.IsNullOrWhiteSpace(NouveauClientEmail))
        {
            ShowToast("Champs requis", "Veuillez renseigner Nom, Prénom et E-mail du client.", ToastKind.Warning);
            return;
        }

        var emailClean = NouveauClientEmail.Trim();
        var existe = await _context.Clients.AnyAsync(c => c.Email == emailClean);
        if (existe)
        {
            ShowToast("Doublon RG9", "Un client avec cette adresse e-mail existe déjà.", ToastKind.Warning);
            return;
        }

        var client = new Client
        {
            Nom = NouveauClientNom.Trim(),
            Prenom = NouveauClientPrenom.Trim(),
            Email = emailClean,
            Telephone = string.IsNullOrWhiteSpace(NouveauClientTelephone) ? null : NouveauClientTelephone.Trim(),
            PieceIdentite = string.IsNullOrWhiteSpace(NouveauClientPieceIdentite) ? null : NouveauClientPieceIdentite.Trim(),
            DateCreation = DateTime.UtcNow
        };

        _context.Clients.Add(client);
        await _context.SaveChangesAsync();

        NouveauClientNom = string.Empty;
        NouveauClientPrenom = string.Empty;
        NouveauClientEmail = string.Empty;
        NouveauClientTelephone = string.Empty;
        NouveauClientPieceIdentite = string.Empty;

        await ChargerClientsAsync();
        await ChargerStatistiquesAsync();
        NewResClientId = client.Id;
        ShowToast("Client enregistré", $"La fiche de {client.Prenom} {client.Nom} a été créée.", ToastKind.Success);
    }

    // ==========================================
    // MÉTHODES EMPLOYÉS (BO-02 - Admin)
    // ==========================================
    [RelayCommand]
    public async Task ChargerEmployesAsync()
    {
        try
        {
            var staffRoles = await _context.Roles
                .AsNoTracking()
                .Where(r => r.Name == "Admin" || r.Name == "Employe")
                .ToListAsync();

            var staffRoleMap = staffRoles.ToDictionary(r => r.Id, r => r.Name ?? "Employe");
            var staffRoleIds = staffRoleMap.Keys.ToList();

            var userRoles = await _context.UserRoles
                .AsNoTracking()
                .Where(ur => staffRoleIds.Contains(ur.RoleId))
                .ToListAsync();

            var userRoleLookup = userRoles
                .GroupBy(ur => ur.UserId)
                .ToDictionary(g => g.Key, g => staffRoleMap[g.First().RoleId]);

            var staffIds = userRoleLookup.Keys.ToList();
            var users = await _context.Users
                .AsNoTracking()
                .Where(u => staffIds.Contains(u.Id))
                .OrderBy(u => u.Nom)
                .ToListAsync();

            var list = users.Select(u => new StaffMemberItem
            {
                User = u,
                Role = userRoleLookup.TryGetValue(u.Id, out var roleName) ? roleName : "Employe"
            }).ToList();

            Employes = new ObservableCollection<StaffMemberItem>(list);
        }
        catch (Exception ex)
        {
            ShowToast("Erreur employés", ex.Message, ToastKind.Error);
        }
    }

    [RelayCommand]
    public async Task AjouterEmployeAsync()
    {
        if (string.IsNullOrWhiteSpace(NouveauNomEmploye) ||
            string.IsNullOrWhiteSpace(NouveauPrenomEmploye) ||
            string.IsNullOrWhiteSpace(NouvelEmailEmploye) ||
            string.IsNullOrWhiteSpace(NouveauPasswordEmploye))
        {
            ShowToast("Validation requise", "Veuillez renseigner Nom, Prénom, E-mail et Mot de passe.", ToastKind.Warning);
            return;
        }

        if (NouveauPasswordEmploye.Length < 6)
        {
            ShowToast("Mot de passe trop court", "Le mot de passe doit contenir au moins 6 caractères.", ToastKind.Warning);
            return;
        }

        var emailClean = NouvelEmailEmploye.Trim();
        var normalized = emailClean.ToUpperInvariant();
        var existe = await _context.Users.AnyAsync(u => u.NormalizedEmail == normalized || u.NormalizedUserName == normalized);
        if (existe)
        {
            ShowToast("Doublon RG9", "Un compte utilisateur avec cette adresse e-mail existe déjà.", ToastKind.Warning);
            return;
        }

        var roleCible = string.IsNullOrWhiteSpace(NouveauRoleEmploye) ? "Employe" : NouveauRoleEmploye.Trim();

        var nouvelUser = new AppUser
        {
            UserName = emailClean,
            Email = emailClean,
            NormalizedUserName = normalized,
            NormalizedEmail = normalized,
            Nom = NouveauNomEmploye.Trim(),
            Prenom = NouveauPrenomEmploye.Trim(),
            EmailConfirmed = true,
            EstActif = true
        };

        var hasher = new Microsoft.AspNetCore.Identity.PasswordHasher<AppUser>();
        nouvelUser.PasswordHash = hasher.HashPassword(nouvelUser, NouveauPasswordEmploye);

        _context.Users.Add(nouvelUser);
        await _context.SaveChangesAsync();

        var role = await _context.Roles.FirstOrDefaultAsync(r => r.Name == roleCible);
        if (role != null)
        {
            _context.UserRoles.Add(new Microsoft.AspNetCore.Identity.IdentityUserRole<string>
            {
                UserId = nouvelUser.Id,
                RoleId = role.Id
            });
            await _context.SaveChangesAsync();
        }

        NouveauNomEmploye = string.Empty;
        NouveauPrenomEmploye = string.Empty;
        NouvelEmailEmploye = string.Empty;
        NouveauPasswordEmploye = "Hotel2026$";

        await ChargerEmployesAsync();
        ShowToast("Compte personnel créé", $"{nouvelUser.Prenom} {nouvelUser.Nom} ({roleCible}) peut désormais se connecter.", ToastKind.Success);
    }

    [RelayCommand]
    public async Task ReinitialiserMotDePasseEmployeAsync(StaffMemberItem? item)
    {
        if (item == null) return;

        var confirm = await ShowConfirmDialogAsync(
            "Réinitialiser le mot de passe",
            $"Réinitialiser le mot de passe de {item.NomComplet} à 'Hotel2026$' ?",
            "Réinitialiser", "Annuler", "IconKeyRound", "#C68814");

        if (confirm)
        {
            var dbUser = await _context.Users.FindAsync(item.Id);
            if (dbUser != null)
            {
                var hasher = new Microsoft.AspNetCore.Identity.PasswordHasher<AppUser>();
                dbUser.PasswordHash = hasher.HashPassword(dbUser, "Hotel2026$");
                await _context.SaveChangesAsync();
                ShowToast("Mot de passe réinitialisé", $"Le mot de passe de {item.NomComplet} est maintenant 'Hotel2026$'.", ToastKind.Success);
            }
        }
    }

    [RelayCommand]
    public async Task BasculerStatutEmployeAsync(StaffMemberItem? item)
    {
        if (item == null) return;

        if (_authService.CurrentStaff != null && item.Id == _authService.CurrentStaff.Id)
        {
            ShowToast("Action bloquée", "Vous ne pouvez pas désactiver votre propre compte administrateur connecté.", ToastKind.Warning);
            return;
        }

        var dbUser = await _context.Users.FindAsync(item.Id);
        if (dbUser != null)
        {
            dbUser.EstActif = !dbUser.EstActif;
            await _context.SaveChangesAsync();
            await ChargerEmployesAsync();
            ShowToast(
                "Statut mis à jour",
                $"Le compte de {item.NomComplet} est désormais {(dbUser.EstActif ? "Activé" : "Désactivé")}.",
                dbUser.EstActif ? ToastKind.Success : ToastKind.Info);
        }
    }

    // ==========================================
    // MÉTHODES ALERTES & INCIDENTS (BO-08)
    // ==========================================
    [RelayCommand]
    public async Task ChargerAlertesAsync()
    {
        try
        {
            await _alerteService.GenererAlertesAutomatiquesAsync();
            var items = await _alerteService.ObtenirAlertesActivesAsync();
            Alertes = new ObservableCollection<Alerte>(items);
            NbAlertesActives = items.Count;
        }
        catch { }
    }

    [RelayCommand]
    public async Task MarquerAlerteLueAsync(Alerte? alerte)
    {
        if (alerte == null) return;
        await _alerteService.MarquerCommeLueAsync(alerte.Id);
        await ChargerAlertesAsync();
        ShowToast("Alerte traitée", "L'alerte a été marquée comme lue.", ToastKind.Info);
    }

    [RelayCommand]
    public async Task MarquerToutesAlertesLuesAsync()
    {
        if (NbAlertesActives == 0)
        {
            ShowToast("Aucune alerte", "Toutes les alertes sont déjà traitées.", ToastKind.Info);
            return;
        }

        await _alerteService.MarquerToutesCommeLuesAsync();
        await ChargerAlertesAsync();
        ShowToast("Alertes traitées", "Toutes les alertes actives ont été archivées.", ToastKind.Success);
    }

    // ==========================================
    // MÉTHODES TYPES DE CHAMBRES & IMAGES
    // ==========================================
    partial void OnSelectedTypeChambreChanged(TypeChambre? value)
    {
        if (value == null)
        {
            SelectedTypeImages = new ObservableCollection<ImageChambre>();
            return;
        }
        EditTypeLibelle = value.Libelle;
        EditTypeCapacite = value.Capacite;
        EditTypeDescription = value.Description ?? string.Empty;
        SelectedTypeImages = new ObservableCollection<ImageChambre>(
            value.Images.OrderByDescending(i => i.EstPrincipale).ThenBy(i => i.Id));
    }

    [RelayCommand]
    public void NouveauTypeChambre()
    {
        SelectedTypeChambre = null;
        EditTypeLibelle = string.Empty;
        EditTypeCapacite = 2;
        EditTypeDescription = string.Empty;
        SelectedTypeImages = new ObservableCollection<ImageChambre>();
    }

    [RelayCommand]
    public async Task EnregistrerTypeChambreAsync()
    {
        if (string.IsNullOrWhiteSpace(EditTypeLibelle))
        {
            ShowToast("Libellé requis", "Veuillez saisir le nom de la catégorie (ex : Suite Royale).", ToastKind.Warning);
            return;
        }
        if (EditTypeCapacite <= 0)
        {
            ShowToast("Capacité invalide", "La capacité doit être d'au moins 1 personne.", ToastKind.Warning);
            return;
        }

        if (SelectedTypeChambre == null)
        {
            var t = new TypeChambre
            {
                Libelle = EditTypeLibelle.Trim(),
                Capacite = EditTypeCapacite,
                Description = string.IsNullOrWhiteSpace(EditTypeDescription) ? null : EditTypeDescription.Trim()
            };
            _context.TypesChambres.Add(t);
            await _context.SaveChangesAsync();
            await LogAuditAsync("Création Type Chambre", "TypeChambre", t.Id.ToString(), t.Libelle);
            await ChargerChambresAsync();
            SelectedTypeChambre = TypesChambres.FirstOrDefault(x => x.Id == t.Id);
            ShowToast("Catégorie créée", $"Type '{t.Libelle}' ajouté.", ToastKind.Success);
        }
        else
        {
            var db = await _context.TypesChambres.FindAsync(SelectedTypeChambre.Id);
            if (db == null) return;
            db.Libelle = EditTypeLibelle.Trim();
            db.Capacite = EditTypeCapacite;
            db.Description = string.IsNullOrWhiteSpace(EditTypeDescription) ? null : EditTypeDescription.Trim();
            await _context.SaveChangesAsync();
            await LogAuditAsync("Modification Type Chambre", "TypeChambre", db.Id.ToString(), db.Libelle);
            await ChargerChambresAsync();
            await ChargerTarifsAsync();
            ShowToast("Catégorie mise à jour", $"Type '{db.Libelle}' enregistré.", ToastKind.Success);
        }
    }

    [RelayCommand]
    public async Task SupprimerTypeChambreAsync(TypeChambre? item)
    {
        var target = item ?? SelectedTypeChambre;
        if (target == null) return;

        var hasRooms = await _context.Chambres.AnyAsync(c => c.TypeChambreId == target.Id);
        if (hasRooms)
        {
            ShowToast("Suppression impossible", "Des chambres utilisent encore cette catégorie.", ToastKind.Warning);
            return;
        }

        var confirm = await ShowConfirmDialogAsync(
            "Supprimer la catégorie",
            $"Confirmez-vous la suppression de '{target.Libelle}' et de ses tarifs/images associés ?",
            "Supprimer", "Annuler", "IconTrash2", "#B5372A");
        if (!confirm) return;

        var db = await _context.TypesChambres.Include(t => t.Images).Include(t => t.Tarifs).FirstOrDefaultAsync(t => t.Id == target.Id);
        if (db != null)
        {
            _context.ImagesChambres.RemoveRange(db.Images);
            _context.Tarifs.RemoveRange(db.Tarifs);
            _context.TypesChambres.Remove(db);
            await _context.SaveChangesAsync();
            await LogAuditAsync("Suppression Type Chambre", "TypeChambre", target.Id.ToString(), target.Libelle);
            SelectedTypeChambre = null;
            await ChargerChambresAsync();
            await ChargerTarifsAsync();
            ShowToast("Catégorie supprimée", $"Type '{target.Libelle}' supprimé.", ToastKind.Info);
        }
    }

    [RelayCommand]
    public void ParcourirImageChambre()
    {
        var ofd = new Microsoft.Win32.OpenFileDialog
        {
            Filter = "Images (*.jpg;*.jpeg;*.png;*.webp)|*.jpg;*.jpeg;*.png;*.webp",
            Title = "Choisir une photo pour cette catégorie"
        };
        if (ofd.ShowDialog() != true) return;

        try
        {
            // Copier dans Hotel.Web/wwwroot/images/chambres si disponible pour un affichage immédiat côté Web
            var dir = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
            string? webImagesDir = null;
            while (dir != null)
            {
                var candidate = Path.Combine(dir.FullName, "Hotel.Web", "wwwroot");
                if (Directory.Exists(candidate))
                {
                    webImagesDir = Path.Combine(candidate, "images", "chambres");
                    break;
                }
                dir = dir.Parent;
            }

            if (webImagesDir != null)
            {
                Directory.CreateDirectory(webImagesDir);
                var fileName = $"ch_{DateTime.UtcNow:yyyyMMddHHmmssfff}{Path.GetExtension(ofd.FileName)}";
                File.Copy(ofd.FileName, Path.Combine(webImagesDir, fileName), overwrite: true);
                NouvelleImageChemin = $"/images/chambres/{fileName}";
            }
            else
            {
                NouvelleImageChemin = ofd.FileName;
            }
        }
        catch
        {
            NouvelleImageChemin = ofd.FileName;
        }
    }

    [RelayCommand]
    public async Task AjouterImageChambreAsync()
    {
        if (SelectedTypeChambre == null)
        {
            ShowToast("Catégorie requise", "Sélectionnez d'abord un type de chambre.", ToastKind.Warning);
            return;
        }
        if (string.IsNullOrWhiteSpace(NouvelleImageChemin))
        {
            ShowToast("Image requise", "Saisissez une URL d'image ou cliquez sur Parcourir.", ToastKind.Warning);
            return;
        }

        var typeId = SelectedTypeChambre.Id;
        var existingImages = await _context.ImagesChambres.Where(i => i.TypeChambreId == typeId).ToListAsync();
        bool estPrincipale = NouvelleImagePrincipale || existingImages.Count == 0;
        if (estPrincipale)
        {
            foreach (var img in existingImages) img.EstPrincipale = false;
        }

        _context.ImagesChambres.Add(new ImageChambre
        {
            TypeChambreId = typeId,
            Chemin = NouvelleImageChemin.Trim(),
            EstPrincipale = estPrincipale
        });
        await _context.SaveChangesAsync();

        NouvelleImageChemin = string.Empty;
        NouvelleImagePrincipale = false;
        await ChargerChambresAsync();
        ShowToast("Image ajoutée", "La photo a été associée à la catégorie.", ToastKind.Success);
    }

    [RelayCommand]
    public async Task DefinirImagePrincipaleAsync(ImageChambre? image)
    {
        if (image == null) return;
        var siblings = await _context.ImagesChambres.Where(i => i.TypeChambreId == image.TypeChambreId).ToListAsync();
        foreach (var img in siblings)
        {
            img.EstPrincipale = img.Id == image.Id;
        }
        await _context.SaveChangesAsync();
        await ChargerChambresAsync();
        ShowToast("Image principale mise à jour", "Photo principale définie pour cette catégorie.", ToastKind.Success);
    }

    [RelayCommand]
    public async Task SupprimerImageChambreAsync(ImageChambre? image)
    {
        if (image == null) return;
        var db = await _context.ImagesChambres.FindAsync(image.Id);
        if (db != null)
        {
            _context.ImagesChambres.Remove(db);
            await _context.SaveChangesAsync();
            await ChargerChambresAsync();
            ShowToast("Image supprimée", "Photo retirée de la galerie.", ToastKind.Info);
        }
    }

    // ==========================================
    // MÉTHODES TARIFS SAISONNIERS (BO-04)
    // ==========================================
    [RelayCommand]
    public async Task ChargerTarifsAsync()
    {
        try
        {
            var items = await _context.Tarifs
                .AsNoTracking()
                .Include(t => t.TypeChambre)
                .OrderBy(t => t.TypeChambreId)
                .ThenBy(t => t.DateDebut)
                .ToListAsync();

            Tarifs = new ObservableCollection<Tarif>(items);

            if (NouveauTarifTypeChambreId == 0 && TypesChambres.Any())
            {
                NouveauTarifTypeChambreId = TypesChambres.First().Id;
            }
        }
        catch (Exception ex)
        {
            ShowToast("Erreur tarifs", ex.Message, ToastKind.Error);
        }
    }

    [RelayCommand]
    public async Task AjouterTarifAsync()
    {
        if (NouveauTarifTypeChambreId <= 0)
        {
            ShowToast("Catégorie requise", "Veuillez sélectionner une catégorie de chambre.", ToastKind.Warning);
            return;
        }

        if (string.IsNullOrWhiteSpace(NouvelleSaison))
        {
            ShowToast("Saison requise", "Veuillez indiquer le nom de la saison (ex: Été, Haute Saison).", ToastKind.Warning);
            return;
        }

        if (NouvelleDateFin <= NouvelleDateDebut)
        {
            ShowToast("Dates invalides (RG2)", "La date de fin doit être postérieure à la date de début.", ToastKind.Warning);
            return;
        }

        if (NouveauPrixNuit <= 0)
        {
            ShowToast("Prix invalide", "Le tarif par nuit doit être strictement positif.", ToastKind.Warning);
            return;
        }

        var tarif = new Tarif
        {
            TypeChambreId = NouveauTarifTypeChambreId,
            Saison = NouvelleSaison.Trim(),
            DateDebut = NouvelleDateDebut.Date,
            DateFin = NouvelleDateFin.Date,
            PrixNuit = NouveauPrixNuit
        };

        _context.Tarifs.Add(tarif);
        await _context.SaveChangesAsync();

        await ChargerTarifsAsync();
        ShowToast("Tarif enregistré", $"{tarif.Saison} : {tarif.PrixNuit:N2} DH / nuit ajouté (RG4).", ToastKind.Success);
    }

    [RelayCommand]
    public async Task SupprimerTarifAsync(Tarif? tarif)
    {
        var target = tarif ?? SelectedTarif;
        if (target == null) return;

        var confirm = await ShowConfirmDialogAsync(
            "Supprimer le tarif",
            $"Confirmez-vous la suppression du tarif '{target.Saison}' ({target.PrixNuit:N2} DH / nuit) ?",
            "Supprimer", "Annuler", "IconTrash2", "#B5372A");

        if (confirm)
        {
            var dbTarif = await _context.Tarifs.FindAsync(target.Id);
            if (dbTarif != null)
            {
                _context.Tarifs.Remove(dbTarif);
                await _context.SaveChangesAsync();
                await ChargerTarifsAsync();
                ShowToast("Tarif supprimé", $"Le tarif '{target.Saison}' a été supprimé.", ToastKind.Info);
            }
        }
    }

    // ==========================================
    // CONFIGURATION SMTP & ARCHIVES E-MAILS
    // ==========================================
    [RelayCommand]
    public void ChargerParametresSmtp()
    {
        var s = _emailService.ObtenirParametresSmtp();
        SmtpHost = s.Host;
        SmtpPort = s.Port;
        SmtpExpediteur = s.Expediteur;
        SmtpNomExpediteur = s.NomExpediteur;
        SmtpUsername = s.Username;
        SmtpPassword = s.Password;
        SmtpStatutBadge = string.IsNullOrWhiteSpace(s.Host)
            ? "Mode Archive Locale (.eml)"
            : $"SMTP Actif ({s.Host}:{s.Port})";
    }

    [RelayCommand]
    public void AppliquerPresetSmtp(string preset)
    {
        switch (preset)
        {
            case "Gmail":
                SmtpHost = "smtp.gmail.com";
                SmtpPort = 587;
                break;
            case "Outlook":
                SmtpHost = "smtp.office365.com";
                SmtpPort = 587;
                break;
            case "Mailtrap":
                SmtpHost = "sandbox.smtp.mailtrap.io";
                SmtpPort = 2525;
                break;
        }
        ShowToast("Modèle appliqué", $"Paramètres {preset} pré-remplis. Renseignez vos identifiants puis cliquez sur Enregistrer.", ToastKind.Info);
    }

    [RelayCommand]
    public void SauvegarderSmtp()
    {
        var host = SmtpHost?.Trim() ?? string.Empty;
        if (host.Contains('@'))
        {
            ShowToast(
                "Hôte SMTP invalide",
                "Saisissez le serveur SMTP (ex : smtp.gmail.com) dans 'Hôte SMTP', pas votre adresse e-mail. Cliquez sur le bouton 'Gmail' en haut à droite pour le remplir automatiquement.",
                ToastKind.Warning);
            return;
        }

        if (SmtpPort <= 0) SmtpPort = 587;
        _emailService.SauvegarderParametresSmtp(new SmtpSettingsDto
        {
            Host = host,
            Port = SmtpPort,
            Expediteur = string.IsNullOrWhiteSpace(SmtpExpediteur) ? "contact@maison-zellige.com" : SmtpExpediteur.Trim(),
            NomExpediteur = string.IsNullOrWhiteSpace(SmtpNomExpediteur) ? "Maison Zellige · Hôtel & Spa" : SmtpNomExpediteur.Trim(),
            Username = SmtpUsername.Trim(),
            Password = SmtpPassword
        });

        ChargerParametresSmtp();
        if (!string.IsNullOrWhiteSpace(host) && !string.IsNullOrWhiteSpace(SmtpUsername) && string.IsNullOrWhiteSpace(SmtpPassword))
        {
            ShowToast(
                "Mot de passe requis",
                "Configuration enregistrée, mais le mot de passe est vide : pour Gmail, saisissez un Mot de passe d'application (16 caractères).",
                ToastKind.Warning);
            return;
        }

        ShowToast("Configuration SMTP enregistrée", "Les paramètres sont maintenant actifs pour le Back-office et le site Client.", ToastKind.Success);
    }

    [RelayCommand]
    public async Task TesterSmtpAsync()
    {
        if (string.IsNullOrWhiteSpace(TestEmailDestinataire))
        {
            ShowToast("Destinataire requis", "Veuillez saisir une adresse e-mail pour le test.", ToastKind.Warning);
            return;
        }

        SauvegarderSmtp();
        IsBusy = true;
        try
        {
            var html = @"<div style='font-family:Segoe UI,sans-serif;padding:20px;background:#F6F4EF;border:1px solid #D4AF6A;border-radius:8px;'>
                <h2 style='color:#0F2922;margin-top:0;'>Test SMTP · Maison Zellige · Hôtel &amp; Spa</h2>
                <p>Félicitations ! Votre configuration e-mail fonctionne correctement.</p>
            </div>";
            var res = await _emailService.EnvoyerEmailAsync(TestEmailDestinataire, "Test E-mail - Maison Zellige · Hôtel & Spa", html);
            ChargerArchivesEmails();
            NotifierResultatEmail("Test E-mail SMTP", res, $"Test vers {TestEmailDestinataire} :");
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    public void ChargerArchivesEmails()
    {
        try
        {
            var dir = _emailService.ObtenirDossierArchivesEmails();
            var files = Directory.GetFiles(dir, "*.eml")
                .Select(f => new FileInfo(f))
                .OrderByDescending(fi => fi.CreationTime)
                .Take(40)
                .Select(fi => new EmailArchiveItem
                {
                    FileName = fi.Name,
                    FullPath = fi.FullName,
                    DateCreation = fi.CreationTime,
                    TailleKo = $"{Math.Max(1, fi.Length / 1024)} Ko"
                })
                .ToList();

            ArchivesEmails = new ObservableCollection<EmailArchiveItem>(files);
        }
        catch { }
    }

    [RelayCommand]
    public void OuvrirEmailArchive(EmailArchiveItem? item)
    {
        if (item != null && File.Exists(item.FullPath))
        {
            OuvrirApercuEmail(item.FullPath);
        }
    }

    private void OuvrirApercuEmail(string cheminEml)
    {
        try
        {
            var htmlPreview = _emailService.GenererApercuHtmlDepuisEml(cheminEml);
            OuvrirFichier(!string.IsNullOrEmpty(htmlPreview) ? htmlPreview : cheminEml);
        }
        catch
        {
            OuvrirFichier(cheminEml);
        }
    }

    [RelayCommand]
    public void OuvrirDossierEmails()
    {
        var dir = _emailService.ObtenirDossierArchivesEmails();
        OuvrirFichier(dir);
    }

    private void OuvrirFichier(string path)
    {
        try
        {
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            ShowToast("Ouverture impossible", ex.Message, ToastKind.Error);
        }
    }

    // ==========================================
    // PLANNING VISUEL (TAPE CHART 14 JOURS)
    // ==========================================
    [RelayCommand]
    public async Task ChargerTapeChartAsync()
    {
        try
        {
            var start = TapeChartStartDate.Date;
            var end = start.AddDays(14);
            TapeChartPeriodLabel = $"Du {start:dd MMM yyyy} au {end.AddDays(-1):dd MMM yyyy}";

            var days = new List<TapeChartDayHeader>();
            for (int i = 0; i < 14; i++)
            {
                var d = start.AddDays(i);
                days.Add(new TapeChartDayHeader
                {
                    Date = d,
                    DayName = d.ToString("ddd").ToUpperInvariant().TrimEnd('.'),
                    DayNumber = d.ToString("dd/MM"),
                    EstAujourdhui = d == DateTime.Today
                });
            }
            TapeChartDays = new ObservableCollection<TapeChartDayHeader>(days);

            var chambres = await _context.Chambres
                .AsNoTracking()
                .Include(c => c.TypeChambre)
                .OrderBy(c => c.Numero)
                .ToListAsync();

            var reservations = await _context.Reservations
                .AsNoTracking()
                .Include(r => r.Client)
                .Where(r => r.Statut != StatutReservation.Annulee &&
                            r.DateArrivee < end && r.DateDepart > start)
                .ToListAsync();

            var rows = new List<TapeChartRow>();
            foreach (var ch in chambres)
            {
                var (pLabel, pBg, pFg) = ch.Proprete switch
                {
                    StatutProprete.Propre => ("Propre", "#E7F3ED", "#256D4E"),
                    StatutProprete.ANettoyer => ("À nettoyer", "#FCECEB", "#B5372A"),
                    StatutProprete.EnCours => ("En cours", "#FDF4DE", "#C68814"),
                    StatutProprete.Inspectee => ("Inspectée", "#EAF2EF", "#183D33"),
                    _ => ("Propre", "#E7F3ED", "#256D4E")
                };

                var row = new TapeChartRow
                {
                    ChambreId = ch.Id,
                    Numero = $"Ch. {ch.Numero}",
                    TypeLibelle = ch.TypeChambre?.Libelle ?? "",
                    PropreteLibelle = pLabel,
                    PropreteBg = pBg,
                    PropreteFg = pFg
                };

                var resChambre = reservations.Where(r => r.ChambreId == ch.Id).ToList();
                foreach (var day in days)
                {
                    var match = resChambre.FirstOrDefault(r => r.DateArrivee.Date <= day.Date && day.Date < r.DateDepart.Date);
                    if (match != null)
                    {
                        var (bg, fg) = match.Statut switch
                        {
                            StatutReservation.EnSejour => ("#D4AF6A", "#0A1D17"),
                            StatutReservation.Confirmee => ("#183D33", "#FFFFFF"),
                            StatutReservation.Terminee => ("#CBD5D1", "#1C2422"),
                            _ => ("#C68814", "#FFFFFF")
                        };
                        var clientNom = match.Client != null ? $"{match.Client.Prenom[..1]}. {match.Client.Nom}" : "Client";
                        row.Cells.Add(new TapeChartCell
                        {
                            Date = day.Date,
                            ReservationId = match.Id,
                            Text = match.DateArrivee.Date == day.Date ? clientNom : "•",
                            Tooltip = $"#{match.Reference.ToString()[..8].ToUpperInvariant()} · {match.Client?.Prenom} {match.Client?.Nom} ({match.Statut})\nDu {match.DateArrivee:dd/MM} au {match.DateDepart:dd/MM}",
                            BackgroundHex = bg,
                            ForegroundHex = fg,
                            BorderHex = bg
                        });
                    }
                    else
                    {
                        row.Cells.Add(new TapeChartCell
                        {
                            Date = day.Date,
                            Text = "",
                            Tooltip = $"Ch. {ch.Numero} · Libre le {day.Date:dd/MM/yyyy}",
                            BackgroundHex = ch.Statut == StatutChambre.Disponible ? "#FAF8F3" : "#FCECEB",
                            ForegroundHex = "#64706D",
                            BorderHex = "#E3DFD5"
                        });
                    }
                }
                rows.Add(row);
            }
            TapeChartRows = new ObservableCollection<TapeChartRow>(rows);
        }
        catch (Exception ex)
        {
            ShowToast("Erreur planning", ex.Message, ToastKind.Error);
        }
    }

    [RelayCommand]
    private async Task TapeChartPrevWeekAsync()
    {
        TapeChartStartDate = TapeChartStartDate.AddDays(-7);
        await ChargerTapeChartAsync();
    }

    [RelayCommand]
    private async Task TapeChartTodayAsync()
    {
        TapeChartStartDate = DateTime.Today.AddDays(-2);
        await ChargerTapeChartAsync();
    }

    [RelayCommand]
    private async Task TapeChartNextWeekAsync()
    {
        TapeChartStartDate = TapeChartStartDate.AddDays(7);
        await ChargerTapeChartAsync();
    }

    [RelayCommand]
    private void OuvrirReservationDepuisPlanning(TapeChartCell? cell)
    {
        if (cell?.ReservationId == null) return;
        var match = Reservations.FirstOrDefault(r => r.Id == cell.ReservationId.Value);
        if (match != null)
        {
            SelectedReservation = match;
            SetTab("Reservations");
        }
    }

    // ==========================================
    // CODES PROMO & AVIS CLIENTS (ADMIN)
    // ==========================================
    [RelayCommand]
    public async Task ChargerCodesPromoAsync()
    {
        var items = await _context.CodesPromo.AsNoTracking().OrderByDescending(c => c.Id).ToListAsync();
        CodesPromo = new ObservableCollection<CodePromo>(items);
    }

    [RelayCommand]
    public async Task AjouterCodePromoAsync()
    {
        if (string.IsNullOrWhiteSpace(NouveauCodePromoCode))
        {
            ShowToast("Code requis", "Veuillez saisir un code promo (ex: ETE20).", ToastKind.Warning);
            return;
        }

        var code = NouveauCodePromoCode.Trim().ToUpperInvariant();
        if (await _context.CodesPromo.AnyAsync(c => c.Code == code))
        {
            ShowToast("Doublon", $"Le code '{code}' existe déjà.", ToastKind.Warning);
            return;
        }

        var promo = new CodePromo
        {
            Code = code,
            Description = string.IsNullOrWhiteSpace(NouveauCodePromoDesc) ? $"Remise {code}" : NouveauCodePromoDesc.Trim(),
            PourcentageRemise = NouveauCodePromoMontantFixe > 0 ? 0m : Math.Clamp(NouveauCodePromoPourcentage, 1m, 90m),
            MontantRemiseFixe = Math.Max(0m, NouveauCodePromoMontantFixe),
            DateDebut = DateTime.Today,
            DateFin = DateTime.Today.AddMonths(6),
            NbMaxUtilisations = 500,
            EstActif = true
        };

        _context.CodesPromo.Add(promo);
        await _context.SaveChangesAsync();
        await LogAuditAsync("Création Code Promo", "CodePromo", code, promo.Description ?? "");

        NouveauCodePromoCode = string.Empty;
        NouveauCodePromoDesc = string.Empty;
        await ChargerCodesPromoAsync();
        ShowToast("Code promo créé", $"Le code '{code}' est désormais actif.", ToastKind.Success);
    }

    [RelayCommand]
    public async Task BasculerCodePromoAsync(CodePromo? promo)
    {
        if (promo == null) return;
        var db = await _context.CodesPromo.FindAsync(promo.Id);
        if (db == null) return;

        db.EstActif = !db.EstActif;
        await _context.SaveChangesAsync();
        await LogAuditAsync("Statut Code Promo", "CodePromo", db.Code, db.EstActif ? "Activé" : "Désactivé");
        await ChargerCodesPromoAsync();
    }

    [RelayCommand]
    public async Task SupprimerCodePromoAsync(CodePromo? promo)
    {
        if (promo == null) return;
        var db = await _context.CodesPromo.FindAsync(promo.Id);
        if (db == null) return;

        _context.CodesPromo.Remove(db);
        await _context.SaveChangesAsync();
        await LogAuditAsync("Suppression Code Promo", "CodePromo", db.Code, "Supprimé");
        await ChargerCodesPromoAsync();
        ShowToast("Code promo supprimé", $"Code '{db.Code}' supprimé.", ToastKind.Info);
    }

    [RelayCommand]
    public async Task ChargerAvisClientsAsync()
    {
        var items = await _context.AvisClients
            .AsNoTracking()
            .Include(a => a.Client)
            .Include(a => a.Reservation)
            .OrderByDescending(a => a.DateCreation)
            .ToListAsync();
        AvisClients = new ObservableCollection<AvisClient>(items);
    }

    [RelayCommand]
    public async Task BasculerApprobationAvisAsync(AvisClient? avis)
    {
        if (avis == null) return;
        var db = await _context.AvisClients.FindAsync(avis.Id);
        if (db == null) return;

        db.EstApprouve = !db.EstApprouve;
        await _context.SaveChangesAsync();
        await LogAuditAsync("Modération Avis", "AvisClient", db.Id.ToString(), db.EstApprouve ? "Approuvé" : "Masqué");
        await ChargerAvisClientsAsync();
    }

    [RelayCommand]
    public async Task SupprimerAvisAsync(AvisClient? avis)
    {
        if (avis == null) return;
        var db = await _context.AvisClients.FindAsync(avis.Id);
        if (db == null) return;

        _context.AvisClients.Remove(db);
        await _context.SaveChangesAsync();
        await LogAuditAsync("Suppression Avis", "AvisClient", db.Id.ToString(), "Supprimé");
        await ChargerAvisClientsAsync();
    }

    // ==========================================
    // JOURNAL D'AUDIT (ADMIN)
    // ==========================================
    partial void OnSearchAuditQueryChanged(string value) { AuditPage = 1; _ = ChargerAuditLogsAsync(); }
    partial void OnFilterAuditActionChanged(string value) { AuditPage = 1; _ = ChargerAuditLogsAsync(); }
    partial void OnSortAuditChanged(string value) { AuditPage = 1; _ = ChargerAuditLogsAsync(); }

    [RelayCommand]
    public void AuditPrevPage() { if (AuditPage > 1) { AuditPage--; _ = ChargerAuditLogsAsync(); } }

    [RelayCommand]
    public void AuditNextPage() { if (AuditPage < AuditTotalPages) { AuditPage++; _ = ChargerAuditLogsAsync(); } }

    [RelayCommand]
    public async Task ChargerAuditLogsAsync()
    {
        var logs = await _auditService.ObtenirRecentsAsync(500, FilterAuditAction, SearchAuditQuery);
        IEnumerable<AuditLog> sorted = SortAudit switch
        {
            "Plus ancien" => logs.OrderBy(a => a.DateAction),
            "Action (A→Z)" => logs.OrderBy(a => a.Action).ThenByDescending(a => a.DateAction),
            _ => logs.OrderByDescending(a => a.DateAction)
        };
        var all = sorted.ToList();
        var page = AuditPage;
        var paged = Paginate(all, ref page, 15, out var totalPages, out var label, "entrée(s)");
        AuditPage = page;
        AuditTotalPages = totalPages;
        AuditPageLabel = label;
        AuditLogs = new ObservableCollection<AuditLog>(paged);
    }

    private async Task EnsureCatalogueEtPromosSeededAsync()
    {
        try
        {
            if (!await _context.Prestations.AnyAsync())
            {
                _context.Prestations.AddRange(
                    new Prestation { Libelle = "Petit-déjeuner Beldi & Continental", Description = "Servi en salle ou sur votre terrasse.", Categorie = "Restauration", PrixUnitaire = 150m, ModeTarification = ModeTarificationPrestation.ParPersonneParNuit, EstActif = true },
                    new Prestation { Libelle = "Rituel Hammam & Massage Royal (60 min)", Description = "Soin signature au Spa.", Categorie = "Bien-être", PrixUnitaire = 650m, ModeTarification = ModeTarificationPrestation.ParSejour, EstActif = true },
                    new Prestation { Libelle = "Transfert Aéroport VIP (Aller-Retour)", Description = "Chauffeur privé.", Categorie = "Transport", PrixUnitaire = 450m, ModeTarification = ModeTarificationPrestation.ParSejour, EstActif = true },
                    new Prestation { Libelle = "Dîner Gastronomique 3 Services", Description = "Menu du chef à la Table d'Or.", Categorie = "Restauration", PrixUnitaire = 480m, ModeTarification = ModeTarificationPrestation.ParPersonneParNuit, EstActif = true },
                    new Prestation { Libelle = "Départ Tardif (Late Check-out 16h00)", Description = "Profitez de votre suite jusqu'à 16h00.", Categorie = "Confort", PrixUnitaire = 350m, ModeTarification = ModeTarificationPrestation.ParSejour, EstActif = true }
                );
                await _context.SaveChangesAsync();
            }

            if (!await _context.CodesPromo.AnyAsync())
            {
                var today = DateTime.UtcNow.Date;
                _context.CodesPromo.AddRange(
                    new CodePromo { Code = "ZELLIGE15", Description = "Offre Privilège : -15% sur votre hébergement", PourcentageRemise = 15m, MontantRemiseFixe = 0m, DateDebut = today.AddDays(-7), DateFin = today.AddYears(1), NbMaxUtilisations = 500, EstActif = true },
                    new CodePromo { Code = "BIENVENUE200", Description = "Remise immédiate de 200 DH", PourcentageRemise = 0m, MontantRemiseFixe = 200m, DateDebut = today.AddDays(-7), DateFin = today.AddYears(1), NbMaxUtilisations = 500, EstActif = true }
                );
                await _context.SaveChangesAsync();
            }
        }
        catch { }
    }

    [RelayCommand]
    private void SetTab(string tabName)
    {
        CurrentTab = tabName;
        var dashTitle = IsAdmin ? "Tableau de bord Direction" : "Poste Réception · Opérations du Jour";
        var dashSub = IsAdmin
            ? "Indicateurs financiers (CA, ADR, RevPAR), graphique 14j et opérations"
            : "Arrivées, départs du jour, chambres disponibles et housekeeping";

        (CurrentTabTitle, CurrentTabSubtitle) = tabName switch
        {
            "Dashboard" => (dashTitle, dashSub),
            "Planning" => ("Planning Visuel (Tape Chart)", "Calendrier d'occupation des chambres sur 14 jours"),
            "Chambres" => ("Chambres & Housekeeping", "Statuts opérationnels, propreté et inventaire du parc"),
            "Reservations" => ("Réservations, Extras & Factures", "Check-in / Check-out, folio prestations, paiements et PDF"),
            "Clients" => ("Fiches Clients", "Répertoire des voyageurs et création rapide à la réception"),
            "Employes" => ("Gestion du Personnel", "Comptes Administrateurs & Employés, rôles et sécurité"),
            "Tarifs" => ("Types, Images & Tarifs", "Catégories de chambres, galerie photos et grille tarifaire (RG4)"),
            "PromosAvis" => ("Codes Promo & Avis Clients", "Offres promotionnelles et modération des avis vérifiés"),
            "Audit" => ("Journal d'Audit", "Traçabilité complète des actions staff et clients"),
            "Emails" => ("E-mails & Configuration SMTP", "Paramétrage de l'envoi réel SMTP et historique des e-mails"),
            _ => (tabName, "Espace de gestion Maison Zellige · Hôtel & Spa")
        };

        if (tabName == "Planning") _ = ChargerTapeChartAsync();
        if (tabName == "Audit" && IsAdmin) _ = ChargerAuditLogsAsync();
        if (tabName == "PromosAvis" && IsAdmin) { _ = ChargerCodesPromoAsync(); _ = ChargerAvisClientsAsync(); }
    }

    [RelayCommand]
    private void Logout()
    {
        _authService.Logout();
        LogoutRequested?.Invoke();
    }
}
