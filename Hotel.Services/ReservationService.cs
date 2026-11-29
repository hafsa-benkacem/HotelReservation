using Hotel.Core;
using Hotel.Core.DTOs;
using Hotel.Core.Interfaces;
using Hotel.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Hotel.Services;

public class ReservationService : IReservationService
{
    private readonly HotelDbContext _context;
    private readonly ILogger<ReservationService> _logger;

    public ReservationService(HotelDbContext context, ILogger<ReservationService> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// Recherche les chambres disponibles selon les critères RG1 et RG3.
    /// </summary>
    public async Task<IEnumerable<ChambreDisponibleDto>> RechercherDisponibilitesAsync(
        DateTime arrivee,
        DateTime depart,
        int? typeChambreId = null,
        int? nbPersonnes = null)
    {
        if (depart <= arrivee)
        {
            return Enumerable.Empty<ChambreDisponibleDto>();
        }

        var dateArrivee = arrivee.Date;
        var dateDepart = depart.Date;
        var nbNuits = (int)(dateDepart - dateArrivee).TotalDays;

        // 1. Récupération des IDs des chambres déjà réservées sur cette période (RG1)
        var chambresReserveesIds = await _context.Reservations
            .AsNoTracking()
            .Where(r => r.Statut != StatutReservation.Annulee &&
                        dateArrivee < r.DateDepart && r.DateArrivee < dateDepart)
            .Select(r => r.ChambreId)
            .Distinct()
            .ToListAsync();

        // 2. Requête sur les chambres physiques disponibles
        var query = _context.Chambres
            .AsNoTracking()
            .Include(c => c.TypeChambre)
                .ThenInclude(tc => tc.Images)
            .Where(c => c.Statut == StatutChambre.Disponible && !chambresReserveesIds.Contains(c.Id));

        if (typeChambreId.HasValue && typeChambreId.Value > 0)
        {
            query = query.Where(c => c.TypeChambreId == typeChambreId.Value);
        }

        if (nbPersonnes.HasValue && nbPersonnes.Value > 0)
        {
            query = query.Where(c => c.TypeChambre != null && c.TypeChambre.Capacite >= nbPersonnes.Value);
        }

        var chambresDisponibles = await query.ToListAsync();

        // 3. Calcul du prix pour chaque type de chambre disponible (RG4)
        var resultats = new List<ChambreDisponibleDto>();
        var cachePrixParType = new Dictionary<int, decimal>();

        foreach (var chambre in chambresDisponibles)
        {
            if (!cachePrixParType.TryGetValue(chambre.TypeChambreId, out var prixTotal))
            {
                prixTotal = await CalculerMontantTotalAsync(chambre.TypeChambreId, dateArrivee, dateDepart);
                cachePrixParType[chambre.TypeChambreId] = prixTotal;
            }

            resultats.Add(new ChambreDisponibleDto
            {
                ChambreId = chambre.Id,
                Numero = chambre.Numero,
                Etage = chambre.Etage,
                TypeChambreId = chambre.TypeChambreId,
                TypeLibelle = chambre.TypeChambre?.Libelle ?? string.Empty,
                TypeDescription = chambre.TypeChambre?.Description,
                Capacite = chambre.TypeChambre?.Capacite ?? 2,
                NbNuits = nbNuits,
                PrixTotal = prixTotal,
                ImageUrl = chambre.TypeChambre?.Images.FirstOrDefault(i => i.EstPrincipale)?.Chemin
                        ?? chambre.TypeChambre?.Images.FirstOrDefault()?.Chemin
            });
        }

        return resultats.OrderBy(r => r.PrixTotal).ThenBy(r => r.Numero);
    }

    /// <summary>
    /// Calcule le montant total d'un séjour nuit par nuit selon la tarification en vigueur (RG4).
    /// </summary>
    public async Task<decimal> CalculerMontantTotalAsync(int typeChambreId, DateTime arrivee, DateTime depart)
    {
        if (depart <= arrivee) return 0m;

        var dateArrivee = arrivee.Date;
        var dateDepart = depart.Date;

        var tarifs = await _context.Tarifs
            .AsNoTracking()
            .Where(t => t.TypeChambreId == typeChambreId)
            .ToListAsync();

        decimal montantTotal = 0m;

        for (var date = dateArrivee; date < dateDepart; date = date.AddDays(1))
        {
            // Recherche du tarif en vigueur pour cette nuit
            var tarifNuit = tarifs.FirstOrDefault(t => t.DateDebut.Date <= date && date < t.DateFin.Date)
                         ?? tarifs.FirstOrDefault(); // Tarif par défaut si hors saison spécifique

            if (tarifNuit != null)
            {
                montantTotal += tarifNuit.PrixNuit;
            }
        }

        return montantTotal;
    }

    /// <summary>
    /// Enregistre une réservation de façon transactionnelle avec contrôle de non-chevauchement (RG1, RG2, RG3, RG6).
    /// </summary>
    public async Task<ReservationResultDto> CreerReservationAsync(ReservationRequestDto request)
    {
        // RG2 – Dates valides
        if (request.DateDepart <= request.DateArrivee)
        {
            return ReservationResultDto.Echec("La date de départ doit être strictement postérieure à la date d'arrivée.");
        }

        if (request.DateArrivee.Date < DateTime.UtcNow.Date)
        {
            return ReservationResultDto.Echec("La date d'arrivée ne peut pas être dans le passé.");
        }

        if (request.NbPersonnes <= 0)
        {
            return ReservationResultDto.Echec("Le nombre de personnes doit être supérieur à zéro.");
        }

        // Vérification de la chambre et de sa capacité (RG3)
        var chambre = await _context.Chambres
            .Include(c => c.TypeChambre)
            .FirstOrDefaultAsync(c => c.Id == request.ChambreId);

        if (chambre == null)
        {
            return ReservationResultDto.Echec("La chambre spécifiée n'existe pas.");
        }

        if (chambre.Statut != StatutChambre.Disponible)
        {
            return ReservationResultDto.Echec("La chambre n'est pas disponible (en maintenance ou hors service).");
        }

        if (chambre.TypeChambre != null && request.NbPersonnes > chambre.TypeChambre.Capacite)
        {
            return ReservationResultDto.Echec($"La capacité de cette chambre est de {chambre.TypeChambre.Capacite} personnes.");
        }

        // Vérification du client
        var clientExiste = await _context.Clients.AnyAsync(c => c.Id == request.ClientId);
        if (!clientExiste)
        {
            return ReservationResultDto.Echec("Le client spécifié n'existe pas.");
        }

        // Transaction ACID pour éviter les conflits d'accès concurrents (Exigence de fiabilité)
        await using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            bool estOccupee = await _context.Reservations.AnyAsync(r =>
                r.ChambreId == request.ChambreId &&
                r.Statut != StatutReservation.Annulee &&
                request.DateArrivee < r.DateDepart && r.DateArrivee < request.DateDepart);

            if (estOccupee)
            {
                await transaction.RollbackAsync();
                return ReservationResultDto.Echec("La chambre a été réservée entre-temps sur cette période.");
            }

            // Calcul du tarif (RG4)
            var montant = await CalculerMontantTotalAsync(chambre.TypeChambreId, request.DateArrivee, request.DateDepart);

            var reservation = new Reservation
            {
                Reference = Guid.NewGuid(), // RG6 – GUID unique
                ClientId = request.ClientId,
                ChambreId = request.ChambreId,
                DateArrivee = request.DateArrivee.Date,
                DateDepart = request.DateDepart.Date,
                NbPersonnes = request.NbPersonnes,
                MontantTotal = montant,
                Statut = StatutReservation.Confirmee,
                CreeParUserId = request.CreeParUserId,
                DateCreation = DateTime.UtcNow
            };

            _context.Reservations.Add(reservation);
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            _logger.LogInformation("Réservation créée avec succès : Ref {Ref}, Chambre {Chambre}, Client {Client}",
                reservation.Reference, chambre.Numero, request.ClientId);

            return ReservationResultDto.Reussite(reservation);
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            _logger.LogError(ex, "Erreur lors de la création de la réservation pour la chambre {ChambreId}", request.ChambreId);
            return ReservationResultDto.Echec("Une erreur inattendue est survenue lors de l'enregistrement.");
        }
    }

    /// <summary>
    /// Annule une réservation (RG8).
    /// </summary>
    public async Task<bool> AnnulerReservationAsync(int reservationId, string? raison = null)
    {
        var reservation = await _context.Reservations.FindAsync(reservationId);
        if (reservation == null || reservation.Statut == StatutReservation.Annulee)
        {
            return false;
        }

        reservation.Annuler();
        await _context.SaveChangesAsync();

        _logger.LogInformation("Réservation {Id} annulée. Raison : {Raison}", reservationId, raison ?? "Non précisée");
        return true;
    }

    /// <summary>
    /// Vérifie la disponibilité d'une chambre précise (RG1).
    /// </summary>
    public async Task<bool> VerifierDisponibiliteChambreAsync(
        int chambreId,
        DateTime arrivee,
        DateTime depart,
        int? exclureReservationId = null)
    {
        if (depart <= arrivee) return false;

        var chambre = await _context.Chambres.FindAsync(chambreId);
        if (chambre == null || chambre.Statut != StatutChambre.Disponible)
        {
            return false;
        }

        var query = _context.Reservations.AsNoTracking().Where(r =>
            r.ChambreId == chambreId &&
            r.Statut != StatutReservation.Annulee &&
            arrivee < r.DateDepart && r.DateArrivee < depart);

        if (exclureReservationId.HasValue)
        {
            query = query.Where(r => r.Id != exclureReservationId.Value);
        }

        return !await query.AnyAsync();
    }

    public async Task<Reservation?> ObtenirParReferenceAsync(Guid reference)
    {
        return await _context.Reservations
            .AsNoTracking()
            .Include(r => r.Client)
            .Include(r => r.Chambre)
                .ThenInclude(c => c!.TypeChambre)
            .Include(r => r.Paiements)
            .FirstOrDefaultAsync(r => r.Reference == reference);
    }

    public async Task<Reservation?> ObtenirParIdAsync(int id)
    {
        return await _context.Reservations
            .AsNoTracking()
            .Include(r => r.Client)
            .Include(r => r.Chambre)
                .ThenInclude(c => c!.TypeChambre)
            .Include(r => r.Paiements)
            .FirstOrDefaultAsync(r => r.Id == id);
    }

    public async Task<IEnumerable<Reservation>> ObtenirReservationsClientAsync(int clientId)
    {
        return await _context.Reservations
            .AsNoTracking()
            .Include(r => r.Chambre)
                .ThenInclude(c => c!.TypeChambre)
            .Include(r => r.Paiements)
            .Where(r => r.ClientId == clientId)
            .OrderByDescending(r => r.DateCreation)
            .ToListAsync();
    }
}
