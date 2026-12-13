using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Hotel.Data;
using Hotel.Web.Models;

namespace Hotel.Web.Controllers;

public class HomeController : Controller
{
    private readonly HotelDbContext _context;

    public HomeController(HotelDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var types = await _context.TypesChambres
            .Include(t => t.Tarifs)
            .Include(t => t.Images)
            .ToListAsync();

        var avisClients = await _context.AvisClients
            .AsNoTracking()
            .Include(a => a.Client)
            .Include(a => a.Reservation)
                .ThenInclude(r => r!.Chambre)
                    .ThenInclude(c => c!.TypeChambre)
            .Where(a => a.EstApprouve)
            .OrderByDescending(a => a.DateCreation)
            .Take(3)
            .ToListAsync();

        ViewBag.AvisClients = avisClients;

        return View(types);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
