using Hotel.Core;
using Hotel.Core.Interfaces;
using Hotel.Data;
using Hotel.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hotel.Web.Controllers;

public class AccountController : Controller
{
    private readonly UserManager<AppUser> _userManager;
    private readonly SignInManager<AppUser> _signInManager;
    private readonly HotelDbContext _context;
    private readonly IEmailService _emailService;
    private readonly IAuditService _auditService;
    private readonly ILogger<AccountController> _logger;

    public AccountController(
        UserManager<AppUser> userManager,
        SignInManager<AppUser> signInManager,
        HotelDbContext context,
        IEmailService emailService,
        IAuditService auditService,
        ILogger<AccountController> logger)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _context = context;
        _emailService = emailService;
        _auditService = auditService;
        _logger = logger;
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Register(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View(new RegisterViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // RG9 – Unicité de l'e-mail du client
        var existingEmail = await _userManager.FindByEmailAsync(model.Email);
        if (existingEmail != null || await _context.Clients.AnyAsync(c => c.Email == model.Email))
        {
            ModelState.AddModelError("Email", "Cette adresse e-mail est déjà associée à un compte.");
            return View(model);
        }

        var user = new AppUser
        {
            UserName = model.Email,
            Email = model.Email,
            Nom = model.Nom.Trim(),
            Prenom = model.Prenom.Trim(),
            PhoneNumber = model.Telephone?.Trim(),
            EmailConfirmed = true,
            EstActif = true
        };

        var result = await _userManager.CreateAsync(user, model.Password);
        if (result.Succeeded)
        {
            // Attribution du rôle Client
            await _userManager.AddToRoleAsync(user, "Client");

            // FO-01 : Création automatique de la fiche Client liée
            var client = new Client
            {
                Nom = user.Nom,
                Prenom = user.Prenom,
                Email = user.Email,
                Telephone = user.PhoneNumber,
                PieceIdentite = model.PieceIdentite?.Trim(),
                UserId = user.Id,
                DateCreation = DateTime.UtcNow
            };

            _context.Clients.Add(client);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Nouveau client créé : {Email} (UserId: {UserId})", user.Email, user.Id);
            await _auditService.EnregistrerAsync(user.Email ?? "", "Client", "Inscription", "Client", client.Id.ToString(), $"Nouveau compte client : {client.Prenom} {client.Nom}");

            try
            {
                await _emailService.EnvoyerBienvenueClientAsync(client);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Impossible d'envoyer l'e-mail de bienvenue à {Email}", client.Email);
            }

            await _signInManager.SignInAsync(user, isPersistent: false);
            if (string.IsNullOrEmpty(returnUrl))
            {
                return RedirectToAction("MesReservations", "Reservations");
            }
            return RedirectToLocal(returnUrl);
        }

        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(string.Empty, error.Description);
        }

        return View(model);
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = await _userManager.FindByEmailAsync(model.Email);
        if (user == null)
        {
            ModelState.AddModelError(string.Empty, "Identifiants invalides.");
            return View(model);
        }

        // Vérification de l'activation du compte
        if (!user.EstActif)
        {
            ModelState.AddModelError(string.Empty, "Ce compte a été désactivé par l'administrateur.");
            return View(model);
        }

        var result = await _signInManager.PasswordSignInAsync(
            user.UserName!,
            model.Password,
            model.RememberMe,
            lockoutOnFailure: false);

        if (result.Succeeded)
        {
            _logger.LogInformation("Connexion réussie pour l'utilisateur {Email}", model.Email);
            if (string.IsNullOrEmpty(returnUrl))
            {
                return RedirectToAction("MesReservations", "Reservations");
            }
            return RedirectToLocal(returnUrl);
        }

        ModelState.AddModelError(string.Empty, "Adresse e-mail ou mot de passe incorrect.");
        return View(model);
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        _logger.LogInformation("Déconnexion de l'utilisateur en cours.");
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult AccessDenied()
    {
        return View();
    }

    [HttpGet]
    [Authorize]
    public async Task<IActionResult> Profil()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();

        var client = await _context.Clients
            .Include(c => c.Reservations)
            .FirstOrDefaultAsync(c => c.UserId == user.Id || c.Email == user.Email);

        var model = new ProfilViewModel
        {
            Nom = user.Nom,
            Prenom = user.Prenom,
            Email = user.Email ?? "",
            Telephone = client?.Telephone ?? user.PhoneNumber,
            PieceIdentite = client?.PieceIdentite,
            DateCreation = client?.DateCreation ?? DateTime.UtcNow,
            TotalReservations = client?.Reservations?.Count ?? 0
        };

        return View(model);
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Profil(ProfilViewModel model)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        user.Nom = model.Nom.Trim();
        user.Prenom = model.Prenom.Trim();
        user.PhoneNumber = model.Telephone?.Trim();
        await _userManager.UpdateAsync(user);

        var client = await _context.Clients.FirstOrDefaultAsync(c => c.UserId == user.Id || c.Email == user.Email);
        if (client != null)
        {
            client.Nom = user.Nom;
            client.Prenom = user.Prenom;
            client.Telephone = user.PhoneNumber;
            client.PieceIdentite = model.PieceIdentite?.Trim();
            await _context.SaveChangesAsync();
        }

        if (!string.IsNullOrWhiteSpace(model.NouveauMotDePasse))
        {
            if (string.IsNullOrWhiteSpace(model.AncienMotDePasse))
            {
                ModelState.AddModelError("AncienMotDePasse", "Veuillez renseigner votre mot de passe actuel pour le modifier.");
                return View(model);
            }

            var passwordResult = await _userManager.ChangePasswordAsync(user, model.AncienMotDePasse, model.NouveauMotDePasse);
            if (!passwordResult.Succeeded)
            {
                foreach (var err in passwordResult.Errors)
                {
                    ModelState.AddModelError(string.Empty, err.Description);
                }
                return View(model);
            }

            await _signInManager.RefreshSignInAsync(user);
        }

        TempData["Success"] = "Vos informations de profil ont été enregistrées avec succès !";
        return RedirectToAction(nameof(Profil));
    }

    private IActionResult RedirectToLocal(string? returnUrl)
    {
        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }
        return RedirectToAction("Index", "Home");
    }
}
