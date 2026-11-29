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
    private readonly HotelDbContext _context;
    private readonly UserManager<AppUser> _userManager;
    private readonly ILogger<ReservationsController> _logger;

    public ReservationsController(
        IReservationService reservationService,
        IChambreService chambreService,
        IPdfService pdfService,
        IEmailService emailService,
        HotelDbContext context,
        UserManager<AppUser> userManager,
        ILogger<ReservationsController> logger)
    {
        _reservationService = reservationService;
        _chambreService = chambreService;
        _pdfService = pdfService;
        _emailService = emailService;
        _context = context;
        _userManager = userManager;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Rechercher(DateTime? arrivee, DateTime? depart, int? nbPersonnes, int? typeChambreId)
    {
        var dateArrivee = arrivee ?? DateTime.Today;
        if (dateArrivee < DateTime.Today)
        {
            dateArrivee = DateTime.Today;
        }

        var dateDepart = depart ?? dateArrivee.AddDays(1);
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

        var types = await _chambreService.ObtenirTousTypesAsync();

        var viewModel = new RechercheDisponibiliteViewModel
        {
            DateArrivee = dateArrivee,
            DateDepart = dateDepart,
            NbPersonnes = personnes,
            TypeChambreId = typeChambreId,
            Resultats = resultats,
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
            MontantTotal = montantTotal,
            ClientNom = client.Nom,
            ClientPrenom = client.Prenom,
            ClientEmail = client.Email,
            ClientTelephone = client.Telephone
        };

        return View(model);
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
            CreeParUserId = user.Id
        };

        var result = await _reservationService.CreerReservationAsync(request);

        if (!result.Succes || result.Reservation == null)
        {
            ModelState.AddModelError(string.Empty, result.MessageErreur ?? "Échec de l'enregistrement de la réservation.");
            return View(model);
        }

        // FO-04 / Sequence 10.1 : Génération du bon PDF et envoi asynchrone du courriel de confirmation
        try
        {
            var reservationComplete = await _reservationService.ObtenirParReferenceAsync(result.Reservation.Reference);
            if (reservationComplete != null)
            {
                var pdfBytes = _pdfService.GenererBonReservationPdf(reservationComplete);
                _ = Task.Run(async () =>
                {
                    try
                    {
                        await _emailService.EnvoyerConfirmationReservationAsync(reservationComplete, pdfBytes);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Erreur lors de l'envoi asynchrone de l'e-mail pour la référence {Ref}", reservationComplete.Reference);
                    }
                });
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Impossible de préparer l'envoi d'e-mail pour la réservation {Ref}", result.Reservation.Reference);
        }

        TempData["Success"] = "Félicitations ! Votre réservation a été confirmée avec succès. Un e-mail contenant votre bon avec QR Code vous a été envoyé.";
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
    public async Task<IActionResult> MesReservations()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
        {
            return Challenge();
        }

        var client = await ObtenirOuCreerClientAsync(user);
        var reservations = await _reservationService.ObtenirReservationsClientAsync(client.Id);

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

        var reste = reservation.ResteAPayer();
        if (model.Montant <= 0)
        {
            ModelState.AddModelError(nameof(model.Montant), "Le montant du paiement doit être supérieur à zéro.");
            return View(model);
        }

        // Règle RG5 : Le montant cumulé des paiements ne peut pas dépasser le montant total
        if (model.Montant > reste)
        {
            ModelState.AddModelError(nameof(model.Montant), $"Le montant ({model.Montant:N2} €) dépasse le reste à payer ({reste:N2} €) (Règle RG5).");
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

        _logger.LogInformation("Paiement en ligne de {Montant} € effectué avec succès pour la réservation {Reference}", model.Montant, reservation.Reference);
        TempData["Success"] = $"Paiement de {model.Montant:N2} € par carte bancaire validé avec succès ! Votre réservation est confirmée.";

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
