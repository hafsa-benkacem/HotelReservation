using Hotel.Core;
using Microsoft.AspNetCore.Identity;

namespace Hotel.Data;

public static class DbInitializer
{
    public static async Task SeedAsync(HotelDbContext context, UserManager<AppUser> userManager, RoleManager<IdentityRole> roleManager)
    {
        // 1. Rôles requis par le cahier des charges
        string[] roles = ["Admin", "Employe", "Client"];
        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        // 2. Administrateur par défaut (Requis par Membre 1 : "seed de l'administrateur")
        var adminEmail = "admin@hotel.com";
        var adminUser = await userManager.FindByEmailAsync(adminEmail);
        if (adminUser == null)
        {
            adminUser = new AppUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                Nom = "Admin",
                Prenom = "Principal",
                EmailConfirmed = true,
                EstActif = true
            };

            var result = await userManager.CreateAsync(adminUser, "Admin123$");
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(adminUser, "Admin");
            }
        }

        // 2.b Employé par défaut (Pour tester le rôle Employé dans Hotel.Admin)
        var employeEmail = "employe@hotel.com";
        var employeUser = await userManager.FindByEmailAsync(employeEmail);
        if (employeUser == null)
        {
            employeUser = new AppUser
            {
                UserName = employeEmail,
                Email = employeEmail,
                Nom = "Dupont",
                Prenom = "Jean",
                EmailConfirmed = true,
                EstActif = true
            };

            var result = await userManager.CreateAsync(employeUser, "Employe123$");
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(employeUser, "Employe");
            }
        }

        // 2.c Client par défaut (Pour tester le Front-office Web Hotel.Web)
        var clientEmail = "client@hotel.com";
        var clientUser = await userManager.FindByEmailAsync(clientEmail);
        if (clientUser == null)
        {
            clientUser = new AppUser
            {
                UserName = clientEmail,
                Email = clientEmail,
                Nom = "Martin",
                Prenom = "Sophie",
                EmailConfirmed = true,
                EstActif = true
            };

            var result = await userManager.CreateAsync(clientUser, "Client123$");
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(clientUser, "Client");

                if (!context.Clients.Any(c => c.Email == clientEmail))
                {
                    context.Clients.Add(new Client
                    {
                        Nom = "Martin",
                        Prenom = "Sophie",
                        Email = clientEmail,
                        Telephone = "0612345678",
                        PieceIdentite = "CIN-AB123456",
                        UserId = clientUser.Id
                    });
                    await context.SaveChangesAsync();
                }
            }
        }

        // 3. Données de démarrage : Types de chambres, tarifs et chambres
        if (!context.TypesChambres.Any())
        {
            var standard = new TypeChambre
            {
                Libelle = "Chambre Standard",
                Description = "Chambre confortable avec lit double, salle de bain privée et Wi-Fi haut débit.",
                Capacite = 2
            };

            var deluxe = new TypeChambre
            {
                Libelle = "Chambre Deluxe",
                Description = "Chambre spacieuse avec vue panoramique, lit king size et minibar.",
                Capacite = 3
            };

            var suite = new TypeChambre
            {
                Libelle = "Suite Présidentielle",
                Description = "Suite de prestige avec grand salon séparé, jacuzzi et service VIP.",
                Capacite = 4
            };

            context.TypesChambres.AddRange(standard, deluxe, suite);
            await context.SaveChangesAsync();

            var now = DateTime.UtcNow.Date;
            context.Tarifs.AddRange(
                new Tarif { TypeChambreId = standard.Id, Saison = "Standard 2026/2027", DateDebut = now, DateFin = now.AddYears(1), PrixNuit = 80m },
                new Tarif { TypeChambreId = deluxe.Id, Saison = "Standard 2026/2027", DateDebut = now, DateFin = now.AddYears(1), PrixNuit = 140m },
                new Tarif { TypeChambreId = suite.Id, Saison = "Standard 2026/2027", DateDebut = now, DateFin = now.AddYears(1), PrixNuit = 280m }
            );

            context.Chambres.AddRange(
                new Chambre { Numero = "101", Etage = 1, Statut = StatutChambre.Disponible, TypeChambreId = standard.Id },
                new Chambre { Numero = "102", Etage = 1, Statut = StatutChambre.Disponible, TypeChambreId = standard.Id },
                new Chambre { Numero = "201", Etage = 2, Statut = StatutChambre.Disponible, TypeChambreId = deluxe.Id },
                new Chambre { Numero = "202", Etage = 2, Statut = StatutChambre.Disponible, TypeChambreId = deluxe.Id },
                new Chambre { Numero = "301", Etage = 3, Statut = StatutChambre.Disponible, TypeChambreId = suite.Id }
            );

            await context.SaveChangesAsync();
        }

        // 4. Données de démarrage : Prestations / Extras
        if (!context.Prestations.Any())
        {
            context.Prestations.AddRange(
                new Prestation
                {
                    Libelle = "Petit-déjeuner Beldi & Continental",
                    Description = "Servi en salle ou sur votre terrasse privée chaque matin.",
                    Categorie = "Restauration",
                    PrixUnitaire = 150m,
                    ModeTarification = ModeTarificationPrestation.ParPersonneParNuit,
                    EstActif = true
                },
                new Prestation
                {
                    Libelle = "Rituel Hammam & Massage Royal (60 min)",
                    Description = "Soin signature aux huiles d'argan et fleurs d'oranger au Spa.",
                    Categorie = "Bien-être",
                    PrixUnitaire = 650m,
                    ModeTarification = ModeTarificationPrestation.ParSejour,
                    EstActif = true
                },
                new Prestation
                {
                    Libelle = "Transfert Aéroport VIP (Aller-Retour)",
                    Description = "Chauffeur privé en berline climatisée avec accueil personnalisé.",
                    Categorie = "Transport",
                    PrixUnitaire = 450m,
                    ModeTarification = ModeTarificationPrestation.ParSejour,
                    EstActif = true
                },
                new Prestation
                {
                    Libelle = "Dîner Gastronomique 3 Services",
                    Description = "Menu dégustation du chef à la Table d'Or (hors boissons).",
                    Categorie = "Restauration",
                    PrixUnitaire = 480m,
                    ModeTarification = ModeTarificationPrestation.ParPersonneParNuit,
                    EstActif = true
                },
                new Prestation
                {
                    Libelle = "Départ Tardif (Late Check-out 16h00)",
                    Description = "Profitez de votre suite jusqu'à 16h00 le jour du départ.",
                    Categorie = "Confort",
                    PrixUnitaire = 350m,
                    ModeTarification = ModeTarificationPrestation.ParSejour,
                    EstActif = true
                }
            );
            await context.SaveChangesAsync();
        }

        // 5. Données de démarrage : Codes Promotionnels
        if (!context.CodesPromo.Any())
        {
            var today = DateTime.UtcNow.Date;
            context.CodesPromo.AddRange(
                new CodePromo
                {
                    Code = "ZELLIGE15",
                    Description = "Offre Privilège : -15% sur votre hébergement",
                    PourcentageRemise = 15m,
                    MontantRemiseFixe = 0m,
                    DateDebut = today.AddDays(-7),
                    DateFin = today.AddYears(1),
                    NbMaxUtilisations = 500,
                    EstActif = true
                },
                new CodePromo
                {
                    Code = "BIENVENUE200",
                    Description = "Remise immédiate de 200 DH pour votre première réservation",
                    PourcentageRemise = 0m,
                    MontantRemiseFixe = 200m,
                    DateDebut = today.AddDays(-7),
                    DateFin = today.AddYears(1),
                    NbMaxUtilisations = 500,
                    EstActif = true
                }
            );
            await context.SaveChangesAsync();
        }
    }
}
