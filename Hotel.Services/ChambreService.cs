using Hotel.Core;
using Hotel.Core.Interfaces;
using Hotel.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Hotel.Services;

public class ChambreService : IChambreService
{
    private readonly HotelDbContext _context;
    private readonly ILogger<ChambreService> _logger;

    public ChambreService(HotelDbContext context, ILogger<ChambreService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<IEnumerable<Chambre>> ObtenirToutesAsync()
    {
        return await _context.Chambres
            .AsNoTracking()
            .Include(c => c.TypeChambre)
            .OrderBy(c => c.Numero)
            .ToListAsync();
    }

    public async Task<Chambre?> ObtenirParIdAsync(int id)
    {
        return await _context.Chambres
            .AsNoTracking()
            .Include(c => c.TypeChambre)
                .ThenInclude(t => t!.Tarifs)
            .Include(c => c.TypeChambre)
                .ThenInclude(t => t!.Images)
            .FirstOrDefaultAsync(c => c.Id == id);
    }

    public async Task<IEnumerable<TypeChambre>> ObtenirTousTypesAsync()
    {
        return await _context.TypesChambres
            .AsNoTracking()
            .Include(t => t.Tarifs)
            .Include(t => t.Images)
            .OrderBy(t => t.Capacite)
            .ToListAsync();
    }

    public async Task<TypeChambre?> ObtenirTypeParIdAsync(int id)
    {
        return await _context.TypesChambres
            .AsNoTracking()
            .Include(t => t.Tarifs)
            .Include(t => t.Images)
            .Include(t => t.Chambres)
            .FirstOrDefaultAsync(t => t.Id == id);
    }

    public async Task<bool> ChangerStatutAsync(int chambreId, StatutChambre nouveauStatut)
    {
        var chambre = await _context.Chambres.FindAsync(chambreId);
        if (chambre == null) return false;

        chambre.Statut = nouveauStatut;
        await _context.SaveChangesAsync();

        _logger.LogInformation("Statut de la chambre {Numero} changé en {Statut}", chambre.Numero, nouveauStatut);
        return true;
    }

    public async Task<bool> ChangerPropreteAsync(int chambreId, StatutProprete nouvelleProprete)
    {
        var chambre = await _context.Chambres.FindAsync(chambreId);
        if (chambre == null) return false;

        chambre.Proprete = nouvelleProprete;
        await _context.SaveChangesAsync();

        _logger.LogInformation("Propreté de la chambre {Numero} passée à {Proprete}", chambre.Numero, nouvelleProprete);
        return true;
    }
}
