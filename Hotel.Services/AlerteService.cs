using Hotel.Core;
using Hotel.Core.Interfaces;
using Hotel.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Hotel.Services;

public class AlerteService : IAlerteService
{
    private readonly HotelDbContext _context;
    private readonly ILogger<AlerteService> _logger;

    public AlerteService(HotelDbContext context, ILogger<AlerteService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task GenererAlertesAutomatiquesAsync()
    {
        try
        {
            var aujourdHui = DateTime.Today;
            var demain = aujourdHui.AddDays(1);

            // 1. Alertes d'arrivée proche (dans les 24h / aujourd'hui)
            var arriveesProches = await _context.Reservations
                .Include(r => r.Client)
                .Include(r => r.Chambre)
                .Where(r => r.Statut != StatutReservation.Annulee &&
                            r.Statut != StatutReservation.Terminee &&
                            r.DateArrivee.Date >= aujourdHui && r.DateArrivee.Date <= demain)
                .ToListAsync();

            foreach (var r in arriveesProches)
            {
                var existeAlerte = await _context.Alertes.AnyAsync(a =>
                    a.ReservationId == r.Id &&
                    a.Type == TypeAlerte.ArriveeProche &&
                    !a.EstLue);

                if (!existeAlerte)
                {
                    _context.Alertes.Add(new Alerte
                    {
                        Type = TypeAlerte.ArriveeProche,
                        ReservationId = r.Id,
                        Message = $"Arrivée prévue le {r.DateArrivee:dd/MM} : Chambre {r.Chambre?.Numero} pour {r.Client?.Prenom} {r.Client?.Nom}.",
                        DateCreation = DateTime.UtcNow,
                        EstLue = false
                    });
                }
            }

            // 2. Alertes de départ proche (aujourd'hui)
            var departsAujourdHui = await _context.Reservations
                .Include(r => r.Client)
                .Include(r => r.Chambre)
                .Where(r => (r.Statut == StatutReservation.Confirmee || r.Statut == StatutReservation.EnSejour) &&
                            r.DateDepart.Date == aujourdHui)
                .ToListAsync();

            foreach (var r in departsAujourdHui)
            {
                var existeAlerte = await _context.Alertes.AnyAsync(a =>
                    a.ReservationId == r.Id &&
                    a.Type == TypeAlerte.DepartProche &&
                    !a.EstLue);

                if (!existeAlerte)
                {
                    _context.Alertes.Add(new Alerte
                    {
                        Type = TypeAlerte.DepartProche,
                        ReservationId = r.Id,
                        Message = $"Départ prévu aujourd'hui (Check-out 11h00) : Chambre {r.Chambre?.Numero} ({r.Client?.Prenom} {r.Client?.Nom}).",
                        DateCreation = DateTime.UtcNow,
                        EstLue = false
                    });
                }
            }

            // 3. Alertes de paiement incomplet
            var reservationsImpayees = await _context.Reservations
                .Include(r => r.Client)
                .Include(r => r.Paiements)
                .Where(r => (r.Statut == StatutReservation.Confirmee || r.Statut == StatutReservation.EnSejour) &&
                            r.DateArrivee.Date <= demain)
                .ToListAsync();

            foreach (var r in reservationsImpayees)
            {
                var reste = r.ResteAPayer();
                if (reste > 0)
                {
                    var existeAlerte = await _context.Alertes.AnyAsync(a =>
                        a.ReservationId == r.Id &&
                        a.Type == TypeAlerte.PaiementIncomplet &&
                        !a.EstLue);

                    if (!existeAlerte)
                    {
                        _context.Alertes.Add(new Alerte
                        {
                            Type = TypeAlerte.PaiementIncomplet,
                            ReservationId = r.Id,
                            Message = $"Paiement incomplet : Reste {reste:N2} DH à percevoir pour la réservation #{r.Reference.ToString()[..8]} ({r.Client?.Nom}).",
                            DateCreation = DateTime.UtcNow,
                            EstLue = false
                        });
                    }
                }
            }

            // 4. Alertes chambres en maintenance
            var chambresMaintenance = await _context.Chambres
                .Include(c => c.TypeChambre)
                .Where(c => c.Statut == StatutChambre.Maintenance)
                .ToListAsync();

            foreach (var ch in chambresMaintenance)
            {
                var existeAlerte = await _context.Alertes.AnyAsync(a =>
                    a.Type == TypeAlerte.Maintenance &&
                    a.Message.Contains($"Chambre {ch.Numero}") &&
                    !a.EstLue);

                if (!existeAlerte)
                {
                    _context.Alertes.Add(new Alerte
                    {
                        Type = TypeAlerte.Maintenance,
                        Message = $"Alerte technique : Chambre {ch.Numero} ({ch.TypeChambre?.Libelle}) actuellement en cours de maintenance.",
                        DateCreation = DateTime.UtcNow,
                        EstLue = false
                    });
                }
            }

            await _context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la génération automatique des alertes.");
        }
    }

    public async Task<List<Alerte>> ObtenirAlertesActivesAsync()
    {
        return await _context.Alertes
            .Include(a => a.Reservation)
                .ThenInclude(r => r!.Client)
            .Where(a => !a.EstLue)
            .OrderByDescending(a => a.DateCreation)
            .ToListAsync();
    }

    public async Task MarquerCommeLueAsync(int alerteId)
    {
        var alerte = await _context.Alertes.FindAsync(alerteId);
        if (alerte != null)
        {
            alerte.EstLue = true;
            await _context.SaveChangesAsync();
        }
    }

    public async Task MarquerToutesCommeLuesAsync()
    {
        var nonLues = await _context.Alertes.Where(a => !a.EstLue).ToListAsync();
        foreach (var a in nonLues)
        {
            a.EstLue = true;
        }
        await _context.SaveChangesAsync();
    }
}
