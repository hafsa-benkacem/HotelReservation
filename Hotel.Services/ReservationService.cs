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

        var chambresReserveesIds = await _context.Reservations
            .AsNoTracking()
            .Where(r => r.Statut != StatutReservation.Annulee &&
                        dateArrivee < r.DateDepart && r.DateArrivee < dateDepart)
            .Select(r => r.ChambreId)
            .Distinct()
            .ToListAsync();

        var query = _context.Chambres
            .AsNoTracking()
            .Include(c => c.TypeChambre)
                .ThenInclude(tc => tc!.Images)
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
            var tarifNuit = tarifs.FirstOrDefault(t => t.DateDebut.Date <= date && date < t.DateFin.Date)
                         ?? tarifs.FirstOrDefault();

            if (tarifNuit != null)
            {
                montantTotal += tarifNuit.PrixNuit;
            }
        }

        return montantTotal;
    }

    public async Task<CodePromoValidationDto> ValiderCodePromoAsync(string code, decimal montantBase)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return new CodePromoValidationDto { EstValide = false, Message = "Veuillez saisir un code promo." };
        }

        var normalized = code.Trim().ToUpperInvariant();
        var promo = await _context.CodesPromo.FirstOrDefaultAsync(c => c.Code == normalized);

        if (promo == null || !promo.EstValide(DateTime.UtcNow))
        {
            return new CodePromoValidationDto
            {
                EstValide = false,
                Message = "Code promo invalide, expiré ou limite d'utilisation atteinte."
            };
        }

        var remise = promo.CalculerRemise(montantBase);
        return new CodePromoValidationDto
        {
            EstValide = true,
            CodePromoId = promo.Id,
            Code = promo.Code,
            MontantRemise = remise,
            Message = $"Code {promo.Code} appliqué (-{remise:N2} DH)"
        };
    }

    public async Task<ReservationResultDto> CreerReservationAsync(ReservationRequestDto request)
    {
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

        var clientExiste = await _context.Clients.AnyAsync(c => c.Id == request.ClientId);
        if (!clientExiste)
        {
            return ReservationResultDto.Echec("Le client spécifié n'existe pas.");
        }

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

            var montantHebergement = await CalculerMontantTotalAsync(chambre.TypeChambreId, request.DateArrivee, request.DateDepart);
            var nbNuits = Math.Max(1, (int)(request.DateDepart.Date - request.DateArrivee.Date).TotalDays);

            decimal montantRemise = 0m;
            int? codePromoId = null;

            if (!string.IsNullOrWhiteSpace(request.CodePromo))
            {
                var normalized = request.CodePromo.Trim().ToUpperInvariant();
                var promo = await _context.CodesPromo.FirstOrDefaultAsync(c => c.Code == normalized);
                if (promo != null && promo.EstValide(DateTime.UtcNow))
                {
                    montantRemise = promo.CalculerRemise(montantHebergement);
                    codePromoId = promo.Id;
                    promo.NbUtilisations++;
                }
            }

            var reservation = new Reservation
            {
                Reference = Guid.NewGuid(),
                ClientId = request.ClientId,
                ChambreId = request.ChambreId,
                DateArrivee = request.DateArrivee.Date,
                DateDepart = request.DateDepart.Date,
                NbPersonnes = request.NbPersonnes,
                MontantHebergement = montantHebergement,
                MontantRemise = montantRemise,
                CodePromoId = codePromoId,
                Statut = StatutReservation.Confirmee,
                CreeParUserId = request.CreeParUserId,
                DateCreation = DateTime.UtcNow
            };

            if (request.Prestations.Count > 0)
            {
                var ids = request.Prestations.Select(p => p.PrestationId).Distinct().ToList();
                var catalogue = await _context.Prestations
                    .Where(p => ids.Contains(p.Id) && p.EstActif)
                    .ToDictionaryAsync(p => p.Id);

                foreach (var sel in request.Prestations)
                {
                    if (!catalogue.TryGetValue(sel.PrestationId, out var prest)) continue;
                    var qte = CalculerQuantiteEffective(prest, sel.Quantite, nbNuits, request.NbPersonnes);
                    reservation.Prestations.Add(new ReservationPrestation
                    {
                        PrestationId = prest.Id,
                        LibelleSnapshot = prest.Libelle,
                        Quantite = qte,
                        PrixUnitaire = prest.PrixUnitaire,
                        SousTotal = qte * prest.PrixUnitaire,
                        DateAjout = DateTime.UtcNow
                    });
                }
            }

            reservation.RecalculerMontantTotal();

            _context.Reservations.Add(reservation);
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            _logger.LogInformation("Réservation créée : Ref {Ref}, Chambre {Chambre}, Total {Total} DH",
                reservation.Reference, chambre.Numero, reservation.MontantTotal);

            return ReservationResultDto.Reussite(reservation);
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            _logger.LogError(ex, "Erreur lors de la création de la réservation pour la chambre {ChambreId}", request.ChambreId);
            return ReservationResultDto.Echec("Une erreur inattendue est survenue lors de l'enregistrement.");
        }
    }

    public async Task<(bool Succes, string Message)> CheckInAsync(int reservationId)
    {
        var reservation = await _context.Reservations
            .Include(r => r.Chambre)
            .FirstOrDefaultAsync(r => r.Id == reservationId);

        if (reservation == null)
            return (false, "Réservation introuvable.");

        if (reservation.Statut == StatutReservation.Annulee || reservation.Statut == StatutReservation.Terminee)
            return (false, "Impossible d'effectuer le check-in sur une réservation annulée ou terminée.");

        if (reservation.Statut == StatutReservation.EnSejour)
            return (false, "Le client est déjà enregistré (En séjour).");

        if (reservation.Chambre != null && reservation.Chambre.Proprete == StatutProprete.ANettoyer)
            return (false, $"La chambre N° {reservation.Chambre.Numero} est marquée 'À nettoyer'. Validez le ménage avant le check-in.");

        reservation.Statut = StatutReservation.EnSejour;
        reservation.DateCheckIn = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return (true, $"Check-in validé pour la chambre N° {reservation.Chambre?.Numero}.");
    }

    public async Task<(bool Succes, string Message)> CheckOutAsync(int reservationId)
    {
        var reservation = await _context.Reservations
            .Include(r => r.Chambre)
            .FirstOrDefaultAsync(r => r.Id == reservationId);

        if (reservation == null)
            return (false, "Réservation introuvable.");

        if (reservation.Statut == StatutReservation.Annulee)
            return (false, "Impossible de clôturer une réservation annulée.");

        reservation.Statut = StatutReservation.Terminee;
        reservation.DateCheckOut = DateTime.UtcNow;

        if (reservation.Chambre != null)
        {
            reservation.Chambre.Proprete = StatutProprete.ANettoyer;
        }

        await _context.SaveChangesAsync();
        return (true, $"Check-out effectué. Chambre N° {reservation.Chambre?.Numero} passée en statut 'À nettoyer'.");
    }

    public async Task<(bool Succes, string Message)> AjouterPrestationAsync(int reservationId, int prestationId, int quantite = 1)
    {
        if (quantite <= 0) quantite = 1;

        var reservation = await _context.Reservations
            .Include(r => r.Prestations)
            .FirstOrDefaultAsync(r => r.Id == reservationId);

        if (reservation == null)
            return (false, "Réservation introuvable.");

        if (reservation.Statut == StatutReservation.Annulee)
            return (false, "Impossible d'ajouter une prestation à une réservation annulée.");

        var prestation = await _context.Prestations.FindAsync(prestationId);
        if (prestation == null)
            return (false, "Prestation introuvable.");

        if (reservation.MontantHebergement <= 0)
        {
            reservation.MontantHebergement = reservation.MontantTotal - reservation.TotalPrestations() + reservation.MontantRemise;
        }

        var ligne = new ReservationPrestation
        {
            ReservationId = reservation.Id,
            PrestationId = prestation.Id,
            LibelleSnapshot = prestation.Libelle,
            Quantite = quantite,
            PrixUnitaire = prestation.PrixUnitaire,
            SousTotal = quantite * prestation.PrixUnitaire,
            DateAjout = DateTime.UtcNow
        };

        reservation.Prestations.Add(ligne);
        reservation.RecalculerMontantTotal();
        await _context.SaveChangesAsync();

        return (true, $"Prestation '{prestation.Libelle}' (x{quantite}) ajoutée : +{ligne.SousTotal:N2} DH.");
    }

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
            .Include(r => r.Prestations)
            .Include(r => r.CodePromo)
            .Include(r => r.Avis)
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
            .Include(r => r.Prestations)
            .Include(r => r.CodePromo)
            .Include(r => r.Avis)
            .FirstOrDefaultAsync(r => r.Id == id);
    }

    public async Task<IEnumerable<Reservation>> ObtenirReservationsClientAsync(int clientId)
    {
        return await _context.Reservations
            .AsNoTracking()
            .Include(r => r.Chambre)
                .ThenInclude(c => c!.TypeChambre)
            .Include(r => r.Paiements)
            .Include(r => r.Prestations)
            .Include(r => r.Avis)
            .Where(r => r.ClientId == clientId)
            .OrderByDescending(r => r.DateCreation)
            .ToListAsync();
    }

    private static int CalculerQuantiteEffective(Prestation prest, int quantiteDemandee, int nbNuits, int nbPersonnes)
    {
        var baseQty = Math.Max(1, quantiteDemandee);
        return prest.ModeTarification switch
        {
            ModeTarificationPrestation.ParNuit => baseQty * nbNuits,
            ModeTarificationPrestation.ParPersonneParNuit => baseQty * nbNuits * Math.Max(1, nbPersonnes),
            _ => baseQty
        };
    }
}
