using Hotel.Core;
using Hotel.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Hotel.Admin.Services;

public class StaffAuthService : IStaffAuthService
{
    private readonly HotelDbContext _context;
    private readonly PasswordHasher<AppUser> _passwordHasher;

    public AppUser? CurrentStaff { get; private set; }
    public string? CurrentRole { get; private set; }
    public bool IsAdmin => CurrentRole == "Admin";

    public StaffAuthService(HotelDbContext context)
    {
        _context = context;
        _passwordHasher = new PasswordHasher<AppUser>();
    }

    public async Task<StaffLoginResult> LoginAsync(string email, string password)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            return StaffLoginResult.Failed("Veuillez saisir votre adresse e-mail et votre mot de passe.");
        }

        var normalizedEmail = email.Trim().ToUpperInvariant();
        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.NormalizedEmail == normalizedEmail || u.NormalizedUserName == normalizedEmail);

        if (user == null)
        {
            return StaffLoginResult.Failed("Identifiant ou mot de passe incorrect.");
        }

        if (!user.EstActif)
        {
            return StaffLoginResult.Failed("Ce compte employé a été désactivé par la direction.");
        }

        if (string.IsNullOrEmpty(user.PasswordHash))
        {
            return StaffLoginResult.Failed("Erreur de configuration du compte utilisateur.");
        }

        var verifyResult = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, password);
        if (verifyResult == PasswordVerificationResult.Failed)
        {
            return StaffLoginResult.Failed("Identifiant ou mot de passe incorrect.");
        }

        // Récupération des rôles de l'utilisateur
        var roleId = await _context.UserRoles
            .Where(ur => ur.UserId == user.Id)
            .Select(ur => ur.RoleId)
            .FirstOrDefaultAsync();

        var roleName = roleId != null
            ? await _context.Roles.Where(r => r.Id == roleId).Select(r => r.Name).FirstOrDefaultAsync()
            : null;

        // RG10 – Accès : seuls les rôles Admin et Employé accèdent au back-office ; clients strictement refusés
        if (roleName != "Admin" && roleName != "Employe")
        {
            return StaffLoginResult.Failed("Accès refusé. Cette application est strictement réservée au personnel de l'hôtel (Administrateur et Employé).");
        }

        CurrentStaff = user;
        CurrentRole = roleName;

        return StaffLoginResult.Succeeded(user, roleName);
    }

    public void Logout()
    {
        CurrentStaff = null;
        CurrentRole = null;
    }
}
