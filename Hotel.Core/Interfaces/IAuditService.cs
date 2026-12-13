using Hotel.Core;

namespace Hotel.Core.Interfaces;

public interface IAuditService
{
    Task EnregistrerAsync(string utilisateurEmail, string role, string action, string entite, string entiteId, string details);
    Task<List<AuditLog>> ObtenirRecentsAsync(int max = 200, string? filtreAction = null, string? recherche = null);
}
