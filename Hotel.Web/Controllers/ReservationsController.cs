using Hotel.Core;
using Hotel.Core.DTOs;
using Hotel.Core.Interfaces;
using Hotel.Data;
using Hotel.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hotel.Web.Controllers;

public class ReservationsController : Controller
{
    private readonly IReservationService _reservationService;
    private readonly IChambreService _chambreService;
    private readonly IPdfService _pdfService;
    private readonly IEmailService _emailService;
    private readonly IAuditService _auditService;
    private readonly HotelDbContext _context;
    private readonly UserManager<AppUser> _userManager;
    private readonly ILogger<ReservationsController> _logger;

    public ReservationsController(
        IReservationService reservationService,
        IChambreService chambreService,
        IPdfService pdfService,
        IEmailService emailService,
        IAuditService auditService,
        HotelDbContext context,
        UserManager<AppUser> userManager,
        ILogger<ReservationsController> logger)
    {
        _reservationService = reservationService;
        _chambreService = chambreService;
        _pdfService = pdfService;
        _emailService = emailService;
        _auditService = auditService;
        _context = context;
        _userManager = userManager;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Rechercher(
        DateTime? arrivee,
        DateTime? depart,
        int? nbPersonnes,
        int? typeChambreId,
        DateTime? DateArrivee = null,
        DateTime? DateDepart = null,
        string? tri = null,
        int page = 1)
    {
        var dateArrivee = (arrivee ?? DateArrivee ?? DateTime.Today).Date;
        if (dateArrivee < DateTime.Today)
        {
            dateArrivee = DateTime.Today;
        }

        var dateDepart = (depart ?? DateDepart ?? dateArrivee.AddDays(1)).Date;
        if (dateDepart <= dateArrivee)
        {
            dateDepart = dateArrivee.AddDays(1);
        }

        var personnes = nbPersonnes ?? 2;

        var resultats = await _reservationService.RechercherDisponibilitesAsync(
            dateArrivee,
            dateDepart,
            typeChambreId,
            personnes);

        var triActif = string.IsNullOrWhiteSpace(tri) ? "prix_asc" : tri;
        var tries = (triActif switch
        {
            "prix_desc" => resultats.OrderByDescending(r => r.PrixTotal),
            "capacite_desc" => resultats.OrderByDescending(r => r.Capacite).ThenBy(r => r.PrixTotal),
            "numero_asc" => resultats.OrderBy(r => r.Numero),
            _ => resultats.OrderBy(r => r.PrixTotal)
        }).ToList();

        const int pageSize = 6;
        var totalResultats = tries.Count;
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalResultats / (double)pageSize));
        var currentPage = Math.Clamp(page, 1, totalPages);
        var pageItems = tries.Skip((currentPage - 1) * pageSize).Take(pageSize).ToList();

        var types = await _chambreService.ObtenirTousTypesAsync();

        var viewModel = new RechercheDisponibiliteViewModel
        {
            DateArrivee = dateArrivee,
            DateDepart = dateDepart,
            NbPersonnes = personnes,
            TypeChambreId = typeChambreId,
            Tri = triActif,
            Page = currentPage,
            TotalPages = totalPages,
            TotalResultats = totalResultats,
            Resultats = pageItems,
            TypesChambres = types
        };

        return View(viewModel);
    }

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Confirmer(int chambreId, DateTime arrivee, DateTime depart, int nbPersonnes)
    {
        if (depart <= arrivee || arrivee < DateTime.Today)
        {
            TempData["Error"] = "Les dates de séjour sélectionnées ne sont pas valides.";
            return RedirectToAction(nameof(Rechercher));
        }

        var dispo = await _reservationService.VerifierDisponibiliteChambreAsync(chambreId, arrivee, depart);
        if (!dispo)
        {
            TempData["Error"] = "Désolé, cette chambre n'est plus disponible sur la période sélectionnée.";
            return RedirectToAction(nameof(Rechercher), new { arrivee, depart, nbPersonnes });
        }

        var chambre = await _chambreService.ObtenirParIdAsync(chambreId);
        if (chambre == null)
        {
            return NotFound();
        }

        var user = await _userManager.GetUserAsync(User);
        if (user == null)
        {
            return Challenge();
        }

        var client = await ObtenirOuCreerClientAsync(user);

        var nbNuits = (int)(depart.Date - arrivee.Date).TotalDays;
        var montantTotal = await _reservationService.CalculerMontantTotalAsync(chambre.TypeChambreId, arrivee, depart);
        var prestations = await _context.Prestations
            .AsNoTracking()
            .Where(p => p.EstActif)
            .OrderBy(p => p.Categorie).ThenBy(p => p.Libelle)
            .ToListAsync();

        var model = new ReservationConfirmViewModel
        {
            ChambreId = chambre.Id,
            NumeroChambre = chambre.Numero,
            TypeChambreLibelle = chambre.TypeChambre?.Libelle ?? string.Empty,
            TypeChambreDescription = chambre.TypeChambre?.Description,
            DateArrivee = arrivee.Date,
            DateDepart = depart.Date,
            NbPersonnes = nbPersonnes,
            NbNuits = nbNuits,
            MontantHebergement = montantTotal,
            MontantTotal = montantTotal,
            PrestationsDisponibles = prestations,
            ClientNom = client.Nom,
            ClientPrenom = client.Prenom,
            ClientEmail = client.Email,
            ClientTelephone = client.Telephone
        };

        return View(model);
    }

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> ValiderPromo(string code, decimal montantBase)
    {
        var res = await _reservationService.ValiderCodePromoAsync(code, montantBase);
        return Json(res);
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Confirmer(ReservationConfirmViewModel model)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
        {
            return Challenge();
        }

        var client = await ObtenirOuCreerClientAsync(user);

        var request = new ReservationRequestDto
        {
            ClientId = client.Id,
            ChambreId = model.ChambreId,
            DateArrivee = model.DateArrivee,
            DateDepart = model.DateDepart,
            NbPersonnes = model.NbPersonnes,
            CreeParUserId = user.Id,
            CodePromo = model.CodePromo,
            Prestations = (model.SelectedPrestationIds ?? new List<int>())
                .Distinct()
                .Select(id => new PrestationSelectionDto { PrestationId = id, Quantite = 1 })
                .ToList()
        };

        var result = await _reservationService.CreerReservationAsync(request);

        if (!result.Succes || result.Reservation == null)
        {
            model.PrestationsDisponibles = await _context.Prestations.AsNoTracking().Where(p => p.EstActif).ToListAsync();
            ModelState.AddModelError(string.Empty, result.MessageErreur ?? "Échec de l'enregistrement de la réservation.");
            return View(model);
        }

        await _auditService.EnregistrerAsync(
            user.Email ?? client.Email,
            "Client",
            "Création Réservation",
            "Reservation",
            result.Reservation.Reference.ToString()[..8].ToUpperInvariant(),
            $"Chambre #{result.Reservation.ChambreId} · Total {result.Reservation.MontantTotal:N2} DH" +
            (result.Reservation.MontantRemise > 0 ? $" (Promo -{result.Reservation.MontantRemise:N2} DH)" : ""));

        // FO-04 / Sequence 10.1 : Génération du bon PDF et envoi du courriel de confirmation
        string msgEmail = "Votre réservation a été confirmée avec succès.";
        try
        {
            var reservationComplete = await _reservationService.ObtenirParReferenceAsync(result.Reservation.Reference);
            if (reservationComplete != null)
            {
                var pdfBytes = _pdfService.GenererBonReservationPdf(reservationComplete);
                var emailRes = await _emailService.EnvoyerConfirmationReservationAsync(reservationComplete, pdfBytes);
                msgEmail = emailRes.Succes
                    ? (emailRes.EstModeSimulation
                        ? "Réservation confirmée ! Le bon PDF avec QR Code a été généré (e-mail archivé localement .eml — SMTP non configuré)."
                        : "Félicitations ! Votre réservation est confirmée et votre bon PDF avec QR Code a été envoyé par e-mail.")
                    : $"Réservation confirmée ! Note e-mail : {emailRes.Message}";
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Impossible d'envoyer l'e-mail pour la réservation {Ref}", result.Reservation.Reference);
        }

        TempData["Success"] = msgEmail;
        return RedirectToAction(nameof(Details), new { reference = result.Reservation.Reference });
    }

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Details(Guid reference)
    {
        var reservation = await _reservationService.ObtenirParReferenceAsync(reference);
        if (reservation == null)
        {
            return NotFound();
        }

        var user = await _userManager.GetUserAsync(User);
        if (user == null)
        {
            return Challenge();
        }

        // Vérification des droits : Seul le client propriétaire ou le staff (Admin/Employé) peut voir le détail (RG10)
        var estStaff = User.IsInRole("Admin") || User.IsInRole("Employe");
        if (!estStaff && reservation.Client?.UserId != user.Id)
        {
            return Forbid();
        }

        return View(reservation);
    }

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> TelechargerBonPdf(Guid reference)
    {
        var reservation = await _reservationService.ObtenirParReferenceAsync(reference);
        if (reservation == null)
        {
            return NotFound();
        }

        var user = await _userManager.GetUserAsync(User);
        if (user == null)
        {
            return Challenge();
        }

        var estStaff = User.IsInRole("Admin") || User.IsInRole("Employe");
        if (!estStaff && reservation.Client?.UserId != user.Id)
        {
            return Forbid();
        }

        var pdfBytes = _pdfService.GenererBonReservationPdf(reservation);
        var nomFichier = $"Bon_Reservation_{reservation.Reference.ToString()[..8]}.pdf";

        return File(pdfBytes, "application/pdf", nomFichier);
    }

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> TelechargerFacturePdf(Guid reference)
    {
        var reservation = await _reservationService.ObtenirParReferenceAsync(reference);
        if (reservation == null)
        {
            return NotFound();
        }

        var user = await _userManager.GetUserAsync(User);
        if (user == null)
        {
            return Challenge();
        }

        var estStaff = User.IsInRole("Admin") || User.IsInRole("Employe");
        if (!estStaff && reservation.Client?.UserId != user.Id)
        {
            return Forbid();
        }

        var pdfBytes = _pdfService.GenererFacturePdf(reservation);
        var nomFichier = $"Facture_MaisonZellige_{reservation.Reference.ToString()[..8].ToUpperInvariant()}.pdf";

        return File(pdfBytes, "application/pdf", nomFichier);
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> LaisserAvis(Guid reference, int note, string commentaire)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();

        var reservation = await _context.Reservations
            .Include(r => r.Client)
            .Include(r => r.Avis)
            .FirstOrDefaultAsync(r => r.Reference == reference);

        if (reservation == null) return NotFound();
        if (reservation.Client?.UserId != user.Id) return Forbid();

        if (reservation.Statut != StatutReservation.Terminee)
        {
            TempData["Error"] = "Vous pourrez déposer un avis vérifié une fois votre séjour terminé.";
            return RedirectToAction(nameof(Details), new { reference });
        }

        if (reservation.Avis != null)
        {
            TempData["Error"] = "Vous avez déjà publié un avis pour ce séjour.";
            return RedirectToAction(nameof(Details), new { reference });
        }

        var clampedNote = Math.Clamp(note, 1, 5);
        var texte = string.IsNullOrWhiteSpace(commentaire) ? "Excellent séjour à Maison Zellige." : commentaire.Trim();

        _context.AvisClients.Add(new AvisClient
        {
            ReservationId = reservation.Id,
            ClientId = reservation.ClientId,
            Note = clampedNote,
            Commentaire = texte,
            EstApprouve = true,
            DateCreation = DateTime.UtcNow
        });
        await _context.SaveChangesAsync();

        await _auditService.EnregistrerAsync(
            user.Email ?? "",
            "Client",
            "Avis Client",
            "AvisClient",
            reservation.Reference.ToString()[..8].ToUpperInvariant(),
            $"Note {clampedNote}/5 déposée");

        TempData["Success"] = "Merci ! Votre avis vérifié a bien été publié.";
        return RedirectToAction(nameof(Details), new { reference });
    }

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> MesReservations()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
        {
            return Challenge();
        }

        var client = await ObtenirOuCreerClientAsync(user);
        var reservations = (await _reservationService.ObtenirReservationsClientAsync(client.Id)).ToList();

        ViewBag.ClientPrenom = string.IsNullOrWhiteSpace(client.Prenom) ? user.Prenom : client.Prenom;
        ViewBag.ClientNom = string.IsNullOrWhiteSpace(client.Nom) ? user.Nom : client.Nom;
        ViewBag.ClientEmail = client.Email;

        return View(reservations);
    }

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Payer(Guid reference)
    {
        var reservation = await _context.Reservations
            .Include(r => r.Client)
            .Include(r => r.Chambre).ThenInclude(c => c!.TypeChambre)
            .Include(r => r.Paiements)
            .FirstOrDefaultAsync(r => r.Reference == reference);

        if (reservation == null)
        {
            return NotFound();
        }

        var user = await _userManager.GetUserAsync(User);
        if (user == null)
        {
            return Challenge();
        }

        var estStaff = User.IsInRole("Admin") || User.IsInRole("Employe");
        if (!estStaff && reservation.Client?.UserId != user.Id)
        {
            return Forbid();
        }

        var reste = reservation.ResteAPayer();
        if (reste <= 0)
        {
            TempData["Success"] = "Cette réservation a déjà été intégralement réglée.";
            return RedirectToAction(nameof(Details), new { reference = reservation.Reference });
        }

        var model = new PaiementEnLigneViewModel
        {
            Reference = reservation.Reference,
            ReservationId = reservation.Id,
            ChambreLibelle = reservation.Chambre?.TypeChambre?.Libelle ?? "Chambre Prestige",
            NumeroChambre = reservation.Chambre?.Numero ?? "",
            DatesSejour = $"Du {reservation.DateArrivee:dd/MM/yyyy} au {reservation.DateDepart:dd/MM/yyyy}",
            MontantTotal = reservation.MontantTotal,
            DejaPaye = reservation.TotalPaye(),
            ResteAPayer = reste,
            Montant = reste,
            NomTitulaire = $"{reservation.Client?.Prenom} {reservation.Client?.Nom}".Trim()
        };

        return View(model);
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Payer(PaiementEnLigneViewModel model)
    {
        var reservation = await _context.Reservations
            .Include(r => r.Client)
            .Include(r => r.Chambre).ThenInclude(c => c!.TypeChambre)
            .Include(r => r.Paiements)
            .FirstOrDefaultAsync(r => r.Reference == model.Reference);

        if (reservation == null)
        {
            return NotFound();
        }

        var user = await _userManager.GetUserAsync(User);
        if (user == null)
        {
            return Challenge();
        }

        var estStaff = User.IsInRole("Admin") || User.IsInRole("Employe");
        if (!estStaff && reservation.Client?.UserId != user.Id)
        {
            return Forbid();
        }

        // Normalisation décimale (accepte '.' et ',' quelle que soit la culture Windows/navigateur)
        if (Request.Form.TryGetValue(nameof(model.Montant), out var rawMontant) &&
            decimal.TryParse(rawMontant.ToString().Trim().Replace(',', '.'),
                System.Globalization.NumberStyles.Number,
                System.Globalization.CultureInfo.InvariantCulture,
                out var parsedMontant))
        {
            model.Montant = parsedMontant;
            ModelState.Remove(nameof(model.Montant));
        }

        var reste = reservation.ResteAPayer();
        model.MontantTotal = reservation.MontantTotal;
        model.DejaPaye = reservation.TotalPaye();
        model.ResteAPayer = reste;
        model.ChambreLibelle = reservation.Chambre?.TypeChambre?.Libelle ?? "Chambre Prestige";
        model.NumeroChambre = reservation.Chambre?.Numero ?? string.Empty;
        model.DatesSejour = $"Du {reservation.DateArrivee:dd/MM/yyyy} au {reservation.DateDepart:dd/MM/yyyy}";

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        if (model.Montant <= 0)
        {
            ModelState.AddModelError(nameof(model.Montant), "Le montant du paiement doit être supérieur à zéro.");
            return View(model);
        }

        // Règle RG5 : Le montant cumulé des paiements ne peut pas dépasser le montant total
        if (model.Montant > reste)
        {
            ModelState.AddModelError(nameof(model.Montant), $"Le montant ({model.Montant:N2} DH) dépasse le reste à payer ({reste:N2} DH) (Règle RG5).");
            return View(model);
        }

        // Création du paiement par carte
        var paiement = new Paiement
        {
            ReservationId = reservation.Id,
            Montant = model.Montant,
            Mode = ModePaiement.Carte,
            DatePaiement = DateTime.UtcNow
        };
        _context.Paiements.Add(paiement);

        // Mise à jour du statut de la réservation
        if (reservation.Statut == StatutReservation.EnAttente)
        {
            reservation.Statut = StatutReservation.Confirmee;
        }

        await _context.SaveChangesAsync();

        await _auditService.EnregistrerAsync(
            user.Email ?? reservation.Client?.Email ?? "",
            User.IsInRole("Admin") ? "Admin" : User.IsInRole("Employe") ? "Employe" : "Client",
            "Paiement en ligne",
            "Reservation",
            reservation.Reference.ToString()[..8].ToUpperInvariant(),
            $"Encaissement carte {model.Montant:N2} DH");

        // Envoi du reçu de paiement par e-mail avec le bon PDF mis à jour
        string emailInfo = string.Empty;
        try
        {
            var pdfBytes = _pdfService.GenererBonReservationPdf(reservation);
            var emailRes = await _emailService.EnvoyerConfirmationPaiementAsync(reservation, paiement, pdfBytes);
            emailInfo = emailRes.Succes
                ? (emailRes.EstModeSimulation ? " (Reçu archivé localement .eml — SMTP non configuré)" : " Un reçu a été envoyé par e-mail.")
                : $" (Note e-mail : {emailRes.Message})";
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Erreur lors de l'envoi du reçu de paiement par e-mail pour {Ref}", reservation.Reference);
        }

        _logger.LogInformation("Paiement en ligne de {Montant} DH effectué avec succès pour la réservation {Reference}", model.Montant, reservation.Reference);
        TempData["Success"] = $"Paiement de {model.Montant:N2} DH par carte bancaire validé avec succès !{emailInfo}";

        return RedirectToAction(nameof(Details), new { reference = reservation.Reference });
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Annuler(int id)
    {
        var reservation = await _reservationService.ObtenirParIdAsync(id);
        if (reservation == null)
        {
            return NotFound();
        }

        var user = await _userManager.GetUserAsync(User);
        if (user == null)
        {
            return Challenge();
        }

        var estStaff = User.IsInRole("Admin") || User.IsInRole("Employe");
        if (!estStaff && reservation.Client?.UserId != user.Id)
        {
            return Forbid();
        }

        var succes = await _reservationService.AnnulerReservationAsync(id, "Annulation par le client depuis l'espace web");
        if (succes)
        {
            try
            {
                await _emailService.EnvoyerAnnulationReservationAsync(reservation, "Annulation demandée depuis votre Espace Client");
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Impossible d'envoyer l'e-mail d'annulation pour {Ref}", reservation.Reference);
            }

            await _auditService.EnregistrerAsync(
                user.Email ?? "",
                estStaff ? "Staff" : "Client",
                "Annulation Réservation",
                "Reservation",
                reservation.Reference.ToString()[..8].ToUpperInvariant(),
                "Annulée depuis l'espace Web");
            TempData["Success"] = "Votre réservation a été annulée avec succès.";
        }
        else
        {
            TempData["Error"] = "Impossible d'annuler cette réservation.";
        }

        return RedirectToAction(nameof(MesReservations));
    }

    private async Task<Client> ObtenirOuCreerClientAsync(AppUser user)
    {
        var client = await _context.Clients.FirstOrDefaultAsync(c => c.UserId == user.Id || c.Email == user.Email);
        if (client == null)
        {
            client = new Client
            {
                Nom = user.Nom,
                Prenom = user.Prenom,
                Email = user.Email ?? string.Empty,
                Telephone = user.PhoneNumber,
                UserId = user.Id,
                DateCreation = DateTime.UtcNow
            };
            _context.Clients.Add(client);
            await _context.SaveChangesAsync();
        }
        else if (string.IsNullOrEmpty(client.UserId))
        {
            client.UserId = user.Id;
            await _context.SaveChangesAsync();
        }
        return client;
    }
}
