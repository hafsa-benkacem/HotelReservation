using Hotel.Core;
using Hotel.Core.Interfaces;
using Hotel.Data;
using Microsoft.EntityFrameworkCore;

namespace Hotel.Services;

public class AuditService : IAuditService
{
    private readonly HotelDbContext _context;

    public AuditService(HotelDbContext context)
    {
        _context = context;
    }

    public async Task EnregistrerAsync(string utilisateurEmail, string role, string action, string entite, string entiteId, string details)
    {
        _context.AuditLogs.Add(new AuditLog
        {
            DateAction = DateTime.UtcNow,
            UtilisateurEmail = string.IsNullOrWhiteSpace(utilisateurEmail) ? "Système" : utilisateurEmail,
            UtilisateurRole = string.IsNullOrWhiteSpace(role) ? "-" : role,
            Action = action,
            Entite = entite,
            EntiteId = entiteId,
            Details = details
        });
        await _context.SaveChangesAsync();
    }

    public async Task<List<AuditLog>> ObtenirRecentsAsync(int max = 200, string? filtreAction = null, string? recherche = null)
    {
        var query = _context.AuditLogs.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(filtreAction) && filtreAction != "Toutes")
        {
            query = query.Where(a => a.Action == filtreAction);
        }

        if (!string.IsNullOrWhiteSpace(recherche))
        {
            var term = recherche.Trim().ToLower();
            query = query.Where(a =>
                a.UtilisateurEmail.ToLower().Contains(term) ||
                a.Entite.ToLower().Contains(term) ||
                a.EntiteId.ToLower().Contains(term) ||
                a.Details.ToLower().Contains(term));
        }

        return await query
            .OrderByDescending(a => a.DateAction)
            .Take(max)
            .ToListAsync();
    }
}
