using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Hotel.Admin.Services;
using Hotel.Core;
using Hotel.Core.Interfaces;
using Hotel.Data;
using Microsoft.EntityFrameworkCore;

namespace Hotel.Admin.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly IStaffAuthService _authService;
    private readonly HotelDbContext _context;
    private readonly IPdfService _pdfService;
    private readonly IEmailService _emailService;
    private readonly IExcelExportService _excelExportService;
    private readonly IAlerteService _alerteService;

    [ObservableProperty]
    private string _staffNomComplet = "Personnel";

    [ObservableProperty]
    private string _staffRole = "Employé";

    [ObservableProperty]
    private bool _isAdmin;

    [ObservableProperty]
    private string _currentTab = "Dashboard";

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
    private string _chiffreAffairesTotal = "0,00 €";

    [ObservableProperty]
    private int _totalClients;

    // ==========================================
    // 2. GESTION DES CHAMBRES (BO-05)
    // ==========================================
    [ObservableProperty]
    private ObservableCollection<Chambre> _chambres = new();

    [ObservableProperty]
    private ObservableCollection<TypeChambre> _typesChambres = new();

    [ObservableProperty]
    private Chambre? _selectedChambre;

    // Champs pour l'ajout rapide de chambre
    [ObservableProperty]
    private string _nouveauNumeroChambre = "";

    [ObservableProperty]
    private int _nouvelEtage = 1;

    [ObservableProperty]
    private int _nouveauTypeChambreId;

    // ==========================================
    // 3. GESTION DES RÉSERVATIONS & PAIEMENTS (BO-06 / BO-07)
    // ==========================================
    [ObservableProperty]
    private ObservableCollection<Reservation> _reservations = new();

    [ObservableProperty]
    private Reservation? _selectedReservation;

    [ObservableProperty]
    private string _searchReservationQuery = "";

    // Champs pour l'encaissement d'un paiement (BO-07)
    [ObservableProperty]
    private decimal _montantPaiement;

    [ObservableProperty]
    private ModePaiement _modePaiementSelectionne = ModePaiement.Carte;

    // ==========================================
    // 4. GESTION DES CLIENTS (BO-03)
    // ==========================================
    [ObservableProperty]
    private ObservableCollection<Client> _clients = new();

    [ObservableProperty]
    private Client? _selectedClient;

    [ObservableProperty]
    private string _searchClientQuery = "";

    // ==========================================
    // 5. GESTION DES EMPLOYÉS (BO-02 - Admin)
    // ==========================================
    [ObservableProperty]
    private ObservableCollection<AppUser> _employes = new();

    [ObservableProperty]
    private string _nouveauNomEmploye = "";

    [ObservableProperty]
    private string _nouveauPrenomEmploye = "";

    [ObservableProperty]
    private string _nouvelEmailEmploye = "";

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
    private decimal _nouveauPrixNuit = 150m;

    public event Action? LogoutRequested;

    public MainViewModel(
        IStaffAuthService authService,
        HotelDbContext context,
        IPdfService pdfService,
        IEmailService emailService,
        IExcelExportService excelExportService,
        IAlerteService alerteService)
    {
        _authService = authService;
        _context = context;
        _pdfService = pdfService;
        _emailService = emailService;
        _excelExportService = excelExportService;
        _alerteService = alerteService;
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
    public async Task ChargerDonneesAsync()
    {
        await ChargerStatistiquesAsync();
        await ChargerAlertesAsync();
        await ChargerChambresAsync();
        await ChargerReservationsAsync();
        await ChargerClientsAsync();
        await ChargerTarifsAsync();
        if (IsAdmin)
        {
            await ChargerEmployesAsync();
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
        catch { }
    }

    // ==========================================
    // MÉTHODES CHAMBRES (BO-05)
    // ==========================================
    [RelayCommand]
    public async Task ChargerChambresAsync()
    {
        try
        {
            var types = await _context.TypesChambres.AsNoTracking().ToListAsync();
            TypesChambres = new ObservableCollection<TypeChambre>(types);
            if (types.Any() && NouveauTypeChambreId == 0)
            {
                NouveauTypeChambreId = types.First().Id;
            }

            var items = await _context.Chambres
                .Include(c => c.TypeChambre)
                .OrderBy(c => c.Numero)
                .ToListAsync();

            Chambres = new ObservableCollection<Chambre>(items);
        }
        catch { }
    }

    [RelayCommand]
    public async Task ChangerStatutChambreAsync(string nouveauStatutStr)
    {
        if (SelectedChambre == null) return;

        if (Enum.TryParse<StatutChambre>(nouveauStatutStr, out var nouveauStatut))
        {
            var chambre = await _context.Chambres.FindAsync(SelectedChambre.Id);
            if (chambre != null)
            {
                chambre.Statut = nouveauStatut;
                await _context.SaveChangesAsync();
                await ChargerChambresAsync();
                await ChargerStatistiquesAsync();
            }
        }
    }

    [RelayCommand]
    public async Task AjouterChambreAsync()
    {
        if (string.IsNullOrWhiteSpace(NouveauNumeroChambre))
        {
            MessageBox.Show("Veuillez renseigner le numéro de chambre.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var existe = await _context.Chambres.AnyAsync(c => c.Numero == NouveauNumeroChambre.Trim());
        if (existe)
        {
            MessageBox.Show("Une chambre avec ce numéro existe déjà.", "Doublon", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var nouvelleChambre = new Chambre
        {
            Numero = NouveauNumeroChambre.Trim(),
            Etage = NouvelEtage,
            TypeChambreId = NouveauTypeChambreId,
            Statut = StatutChambre.Disponible
        };

        _context.Chambres.Add(nouvelleChambre);
        await _context.SaveChangesAsync();

        NouveauNumeroChambre = "";
        await ChargerChambresAsync();
        await ChargerStatistiquesAsync();
        MessageBox.Show("Chambre ajoutée avec succès !", "Succès", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    // ==========================================
    // MÉTHODES RÉSERVATIONS & PAIEMENTS (BO-06 / BO-07)
    // ==========================================
    [RelayCommand]
    public async Task ChargerReservationsAsync()
    {
        try
        {
            var query = _context.Reservations
                .Include(r => r.Client)
                .Include(r => r.Chambre)
                    .ThenInclude(c => c!.TypeChambre)
                .Include(r => r.Paiements)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(SearchReservationQuery))
            {
                var q = SearchReservationQuery.Trim().ToLower();
                query = query.Where(r =>
                    r.Reference.ToString().ToLower().Contains(q) ||
                    (r.Client != null && (r.Client.Nom.ToLower().Contains(q) || r.Client.Prenom.ToLower().Contains(q))) ||
                    (r.Chambre != null && r.Chambre.Numero.ToLower().Contains(q)));
            }

            var items = await query.OrderByDescending(r => r.DateCreation).ToListAsync();
            Reservations = new ObservableCollection<Reservation>(items);

            if (SelectedReservation != null)
            {
                SelectedReservation = items.FirstOrDefault(r => r.Id == SelectedReservation.Id);
            }
        }
        catch { }
    }

    [RelayCommand]
    public async Task AnnulerReservationAsync()
    {
        if (SelectedReservation == null) return;

        var confirm = MessageBox.Show($"Confirmez-vous l'annulation de la réservation #{SelectedReservation.Reference.ToString()[..8]} ?",
            "Confirmation", MessageBoxButton.YesNo, MessageBoxImage.Question);

        if (confirm == MessageBoxResult.Yes)
        {
            var res = await _context.Reservations.FindAsync(SelectedReservation.Id);
            if (res != null)
            {
                res.Annuler();
                await _context.SaveChangesAsync();
                await ChargerReservationsAsync();
                await ChargerStatistiquesAsync();
            }
        }
    }

    [RelayCommand]
    public async Task EnregistrerPaiementAsync()
    {
        if (SelectedReservation == null)
        {
            MessageBox.Show("Veuillez d'abord sélectionner une réservation.", "Sélection", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (MontantPaiement <= 0)
        {
            MessageBox.Show("Veuillez saisir un montant valide supérieur à zéro.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var reste = SelectedReservation.ResteAPayer();
        if (MontantPaiement > reste)
        {
            MessageBox.Show($"Le montant ({MontantPaiement:N2} €) dépasse le reste à payer ({reste:N2} €) (Règle RG5).",
                "Règle de gestion RG5", MessageBoxButton.OK, MessageBoxImage.Warning);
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
        await _context.SaveChangesAsync();

        MontantPaiement = 0;
        await ChargerReservationsAsync();
        MessageBox.Show("Paiement enregistré avec succès !", "Succès", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    [RelayCommand]
    public void GenererBonPdf(Reservation? res)
    {
        var targetRes = res ?? SelectedReservation;
        if (targetRes == null) return;

        try
        {
            var pdfBytes = _pdfService.GenererBonReservationPdf(targetRes);
            var tempPath = Path.Combine(Path.GetTempPath(), $"Bon_Reservation_{targetRes.Reference.ToString()[..8]}.pdf");
            File.WriteAllBytes(tempPath, pdfBytes);

            Process.Start(new ProcessStartInfo(tempPath) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            MessageBox.Show("Erreur lors de la génération du PDF : " + ex.Message, "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    public async Task EnvoyerEmailConfirmationAsync(Reservation? res)
    {
        var targetRes = res ?? SelectedReservation;
        if (targetRes == null)
        {
            MessageBox.Show("Veuillez d'abord sélectionner une réservation.", "Sélection", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (string.IsNullOrWhiteSpace(targetRes.Client?.Email))
        {
            MessageBox.Show("Le client sélectionné n'a pas d'adresse e-mail renseignée.", "Avertissement", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            var pdfBytes = _pdfService.GenererBonReservationPdf(targetRes);
            await _emailService.EnvoyerConfirmationReservationAsync(targetRes, pdfBytes);
            MessageBox.Show($"L'e-mail de confirmation avec le bon PDF a été envoyé avec succès à {targetRes.Client.Email} (BO-11).",
                "E-mail Envoyé", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show("Erreur lors de l'envoi de l'e-mail : " + ex.Message, "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    // ==========================================
    // EXPORTS EXCEL & CSV (BO-09)
    // ==========================================
    [RelayCommand]
    public void ExporterChambresExcel()
    {
        try
        {
            if (Chambres.Count == 0)
            {
                MessageBox.Show("Aucune chambre à exporter.", "Export", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var bytes = _excelExportService.ExporterChambresExcel(Chambres);
            var sfd = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "Fichier Excel (*.xlsx)|*.xlsx",
                FileName = $"Inventaire_Chambres_{DateTime.Now:yyyyMMdd_HHmm}.xlsx"
            };

            if (sfd.ShowDialog() == true)
            {
                File.WriteAllBytes(sfd.FileName, bytes);
                var res = MessageBox.Show("Export Excel de l'inventaire des chambres réalisé avec succès ! Souhaitez-vous ouvrir le fichier maintenant ?",
                    "Succès", MessageBoxButton.YesNo, MessageBoxImage.Information);
                if (res == MessageBoxResult.Yes)
                {
                    Process.Start(new ProcessStartInfo(sfd.FileName) { UseShellExecute = true });
                }
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show("Erreur lors de l'export Excel : " + ex.Message, "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    public void ExporterReservationsExcel()
    {
        try
        {
            if (Reservations.Count == 0)
            {
                MessageBox.Show("Aucune réservation à exporter.", "Export", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var bytes = _excelExportService.ExporterReservationsExcel(Reservations);
            var sfd = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "Fichier Excel (*.xlsx)|*.xlsx",
                FileName = $"Reservations_Hotel_{DateTime.Now:yyyyMMdd_HHmm}.xlsx"
            };

            if (sfd.ShowDialog() == true)
            {
                File.WriteAllBytes(sfd.FileName, bytes);
                var res = MessageBox.Show("Export Excel des réservations réalisé avec succès ! Souhaitez-vous ouvrir le fichier maintenant ?",
                    "Succès", MessageBoxButton.YesNo, MessageBoxImage.Information);
                if (res == MessageBoxResult.Yes)
                {
                    Process.Start(new ProcessStartInfo(sfd.FileName) { UseShellExecute = true });
                }
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show("Erreur lors de l'export Excel : " + ex.Message, "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    public void ExporterReservationsCsv()
    {
        try
        {
            if (Reservations.Count == 0)
            {
                MessageBox.Show("Aucune réservation à exporter.", "Export", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var bytes = _excelExportService.ExporterReservationsCsv(Reservations);
            var sfd = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "Fichier CSV (*.csv)|*.csv",
                FileName = $"Reservations_Hotel_{DateTime.Now:yyyyMMdd_HHmm}.csv"
            };

            if (sfd.ShowDialog() == true)
            {
                File.WriteAllBytes(sfd.FileName, bytes);
                var res = MessageBox.Show("Export CSV des réservations réalisé avec succès ! Souhaitez-vous ouvrir le fichier maintenant ?",
                    "Succès", MessageBoxButton.YesNo, MessageBoxImage.Information);
                if (res == MessageBoxResult.Yes)
                {
                    Process.Start(new ProcessStartInfo(sfd.FileName) { UseShellExecute = true });
                }
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show("Erreur lors de l'export CSV : " + ex.Message, "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    // ==========================================
    // MÉTHODES CLIENTS (BO-03)
    // ==========================================
    [RelayCommand]
    public async Task ChargerClientsAsync()
    {
        try
        {
            var query = _context.Clients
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

            var items = await query.OrderByDescending(c => c.DateCreation).ToListAsync();
            Clients = new ObservableCollection<Client>(items);
        }
        catch { }
    }

    // ==========================================
    // MÉTHODES EMPLOYÉS (BO-02 - Admin)
    // ==========================================
    [RelayCommand]
    public async Task ChargerEmployesAsync()
    {
        try
        {
            var users = await _context.Users.OrderBy(u => u.Nom).ToListAsync();
            Employes = new ObservableCollection<AppUser>(users);
        }
        catch { }
    }

    [RelayCommand]
    public async Task AjouterEmployeAsync()
    {
        if (string.IsNullOrWhiteSpace(NouveauNomEmploye) ||
            string.IsNullOrWhiteSpace(NouveauPrenomEmploye) ||
            string.IsNullOrWhiteSpace(NouvelEmailEmploye) ||
            string.IsNullOrWhiteSpace(NouveauPasswordEmploye))
        {
            MessageBox.Show("Veuillez renseigner tous les champs obligatoires (Nom, Prénom, E-mail, Mot de passe).", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var emailClean = NouvelEmailEmploye.Trim();
        var existe = await _context.Users.AnyAsync(u => u.Email == emailClean || u.UserName == emailClean);
        if (existe)
        {
            MessageBox.Show("Un compte utilisateur avec cette adresse e-mail existe déjà (RG9).", "Doublon", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var nouvelUser = new AppUser
        {
            UserName = emailClean,
            Email = emailClean,
            NormalizedUserName = emailClean.ToUpperInvariant(),
            NormalizedEmail = emailClean.ToUpperInvariant(),
            Nom = NouveauNomEmploye.Trim().ToUpperInvariant(),
            Prenom = NouveauPrenomEmploye.Trim(),
            EmailConfirmed = true,
            EstActif = true
        };

        var hasher = new Microsoft.AspNetCore.Identity.PasswordHasher<AppUser>();
        nouvelUser.PasswordHash = hasher.HashPassword(nouvelUser, NouveauPasswordEmploye);

        _context.Users.Add(nouvelUser);
        await _context.SaveChangesAsync();

        var role = await _context.Roles.FirstOrDefaultAsync(r => r.Name == NouveauRoleEmploye);
        if (role != null)
        {
            _context.UserRoles.Add(new Microsoft.AspNetCore.Identity.IdentityUserRole<string>
            {
                UserId = nouvelUser.Id,
                RoleId = role.Id
            });
            await _context.SaveChangesAsync();
        }

        NouveauNomEmploye = "";
        NouveauPrenomEmploye = "";
        NouvelEmailEmploye = "";
        NouveauPasswordEmploye = "Hotel2026$";

        await ChargerEmployesAsync();
        MessageBox.Show($"L'employé {nouvelUser.Prenom} {nouvelUser.Nom} ({NouveauRoleEmploye}) a été créé avec succès !",
            "Compte Créé", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    [RelayCommand]
    public async Task ReinitialiserMotDePasseEmployeAsync(AppUser? user)
    {
        if (user == null) return;

        var confirm = MessageBox.Show($"Souhaitez-vous réinitialiser le mot de passe de {user.Prenom} {user.Nom} à 'Hotel2026$' ?",
            "Réinitialisation", MessageBoxButton.YesNo, MessageBoxImage.Question);

        if (confirm == MessageBoxResult.Yes)
        {
            var dbUser = await _context.Users.FindAsync(user.Id);
            if (dbUser != null)
            {
                var hasher = new Microsoft.AspNetCore.Identity.PasswordHasher<AppUser>();
                dbUser.PasswordHash = hasher.HashPassword(dbUser, "Hotel2026$");
                await _context.SaveChangesAsync();
                MessageBox.Show($"Le mot de passe de {dbUser.Prenom} {dbUser.Nom} a été réinitialisé à 'Hotel2026$'.",
                    "Succès", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }
    }

    [RelayCommand]
    public async Task BasculerStatutEmployeAsync(AppUser? user)
    {
        if (user == null) return;

        var dbUser = await _context.Users.FindAsync(user.Id);
        if (dbUser != null)
        {
            dbUser.EstActif = !dbUser.EstActif;
            await _context.SaveChangesAsync();
            await ChargerEmployesAsync();
            MessageBox.Show($"Le compte de {dbUser.Prenom} {dbUser.Nom} est désormais {(dbUser.EstActif ? "Activé" : "Désactivé")}.",
                "Statut Employé", MessageBoxButton.OK, MessageBoxImage.Information);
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
    }

    [RelayCommand]
    public async Task MarquerToutesAlertesLuesAsync()
    {
        await _alerteService.MarquerToutesCommeLuesAsync();
        await ChargerAlertesAsync();
        MessageBox.Show("Toutes les alertes actives ont été marquées comme traitées.", "Alertes", MessageBoxButton.OK, MessageBoxImage.Information);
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
        catch { }
    }

    [RelayCommand]
    public async Task AjouterTarifAsync()
    {
        if (NouveauTarifTypeChambreId <= 0)
        {
            MessageBox.Show("Veuillez sélectionner une catégorie de chambre.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (string.IsNullOrWhiteSpace(NouvelleSaison))
        {
            MessageBox.Show("Veuillez indiquer le nom de la saison (ex: Été, Hiver, Fêtes).", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (NouvelleDateFin <= NouvelleDateDebut)
        {
            MessageBox.Show("La date de fin de la saison doit être postérieure à la date de début (RG2).", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (NouveauPrixNuit <= 0)
        {
            MessageBox.Show("Le tarif par nuit doit être strictement positif.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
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
        MessageBox.Show($"Tarif saisonnier de {tarif.PrixNuit:N2} € enregistré avec succès pour {tarif.Saison} (RG4) !",
            "Tarif Enregistré", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    [RelayCommand]
    public async Task SupprimerTarifAsync(Tarif? tarif)
    {
        var target = tarif ?? SelectedTarif;
        if (target == null) return;

        var confirm = MessageBox.Show($"Confirmez-vous la suppression du tarif '{target.Saison}' ({target.PrixNuit:N2} €) ?",
            "Confirmation", MessageBoxButton.YesNo, MessageBoxImage.Question);

        if (confirm == MessageBoxResult.Yes)
        {
            var dbTarif = await _context.Tarifs.FindAsync(target.Id);
            if (dbTarif != null)
            {
                _context.Tarifs.Remove(dbTarif);
                await _context.SaveChangesAsync();
                await ChargerTarifsAsync();
            }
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
