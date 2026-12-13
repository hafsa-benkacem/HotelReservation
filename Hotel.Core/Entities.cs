using Microsoft.AspNetCore.Identity;

namespace Hotel.Core;

public enum StatutChambre { Disponible, Maintenance, HorsService }
public enum StatutProprete { Propre, ANettoyer, EnCours, Inspectee }
public enum StatutReservation { EnAttente, Confirmee, EnSejour, Annulee, Terminee }
public enum ModePaiement { Especes, Carte, Virement }
public enum TypeAlerte { ArriveeProche, DepartProche, PaiementIncomplet, Maintenance }
public enum ModeTarificationPrestation { ParSejour, ParNuit, ParPersonneParNuit }

public class AppUser : IdentityUser
{
    public string Nom { get; set; } = "";
    public string Prenom { get; set; } = "";
    public bool EstActif { get; set; } = true;
    public Client? Client { get; set; }
}

public class Client
{
    public int Id { get; set; }
    public string Nom { get; set; } = "";
    public string Prenom { get; set; } = "";
    public string Email { get; set; } = "";
    public string? Telephone { get; set; }
    public string? PieceIdentite { get; set; }
    public string? UserId { get; set; }
    public AppUser? User { get; set; }
    public DateTime DateCreation { get; set; } = DateTime.UtcNow;
    public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
}

public class TypeChambre
{
    public int Id { get; set; }
    public string Libelle { get; set; } = "";
    public string? Description { get; set; }
    public int Capacite { get; set; }
    public ICollection<Chambre> Chambres { get; set; } = new List<Chambre>();
    public ICollection<Tarif> Tarifs { get; set; } = new List<Tarif>();
    public ICollection<ImageChambre> Images { get; set; } = new List<ImageChambre>();
}

public class ImageChambre
{
    public int Id { get; set; }
    public int TypeChambreId { get; set; }
    public TypeChambre? TypeChambre { get; set; }
    public string Chemin { get; set; } = "";
    public bool EstPrincipale { get; set; }
}

public class Tarif
{
    public int Id { get; set; }
    public int TypeChambreId { get; set; }
    public TypeChambre? TypeChambre { get; set; }
    public string Saison { get; set; } = "";
    public DateTime DateDebut { get; set; }
    public DateTime DateFin { get; set; }
    public decimal PrixNuit { get; set; }
}

public class Chambre
{
    public int Id { get; set; }
    public string Numero { get; set; } = "";
    public int Etage { get; set; }
    public StatutChambre Statut { get; set; }
    public StatutProprete Proprete { get; set; } = StatutProprete.Propre;
    public int TypeChambreId { get; set; }
    public TypeChambre? TypeChambre { get; set; }
    public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();

    public bool EstDisponible(DateTime arrivee, DateTime depart)
    {
        if (Statut != StatutChambre.Disponible) return false;
        return !Reservations.Any(r => r.Statut != StatutReservation.Annulee &&
                                      arrivee < r.DateDepart && r.DateArrivee < depart);
    }
}

public class Prestation
{
    public int Id { get; set; }
    public string Libelle { get; set; } = "";
    public string? Description { get; set; }
    public string Categorie { get; set; } = "Services";
    public decimal PrixUnitaire { get; set; }
    public ModeTarificationPrestation ModeTarification { get; set; } = ModeTarificationPrestation.ParSejour;
    public bool EstActif { get; set; } = true;
}

public class ReservationPrestation
{
    public int Id { get; set; }
    public int ReservationId { get; set; }
    public Reservation? Reservation { get; set; }
    public int PrestationId { get; set; }
    public Prestation? Prestation { get; set; }
    public string LibelleSnapshot { get; set; } = "";
    public int Quantite { get; set; } = 1;
    public decimal PrixUnitaire { get; set; }
    public decimal SousTotal { get; set; }
    public DateTime DateAjout { get; set; } = DateTime.UtcNow;
}

public class CodePromo
{
    public int Id { get; set; }
    public string Code { get; set; } = "";
    public string? Description { get; set; }
    public decimal PourcentageRemise { get; set; }
    public decimal MontantRemiseFixe { get; set; }
    public DateTime DateDebut { get; set; } = DateTime.UtcNow.Date;
    public DateTime DateFin { get; set; } = DateTime.UtcNow.Date.AddMonths(6);
    public int? NbMaxUtilisations { get; set; }
    public int NbUtilisations { get; set; }
    public bool EstActif { get; set; } = true;

    public bool EstValide(DateTime dateRef)
    {
        if (!EstActif) return false;
        if (dateRef.Date < DateDebut.Date || dateRef.Date > DateFin.Date) return false;
        if (NbMaxUtilisations.HasValue && NbUtilisations >= NbMaxUtilisations.Value) return false;
        return true;
    }

    public decimal CalculerRemise(decimal montantBase)
    {
        if (montantBase <= 0) return 0m;
        decimal remise = PourcentageRemise > 0
            ? Math.Round(montantBase * (PourcentageRemise / 100m), 2)
            : MontantRemiseFixe;
        return Math.Min(montantBase, Math.Max(0m, remise));
    }
}

public class AvisClient
{
    public int Id { get; set; }
    public int ReservationId { get; set; }
    public Reservation? Reservation { get; set; }
    public int ClientId { get; set; }
    public Client? Client { get; set; }
    public int Note { get; set; } = 5;
    public string Commentaire { get; set; } = "";
    public bool EstApprouve { get; set; } = true;
    public DateTime DateCreation { get; set; } = DateTime.UtcNow;
}

public class AuditLog
{
    public int Id { get; set; }
    public DateTime DateAction { get; set; } = DateTime.UtcNow;
    public string UtilisateurEmail { get; set; } = "";
    public string UtilisateurRole { get; set; } = "";
    public string Action { get; set; } = "";
    public string Entite { get; set; } = "";
    public string EntiteId { get; set; } = "";
    public string Details { get; set; } = "";
}

public class Reservation
{
    public int Id { get; set; }
    public Guid Reference { get; set; } = Guid.NewGuid();
    public int ClientId { get; set; }
    public Client? Client { get; set; }
    public int ChambreId { get; set; }
    public Chambre? Chambre { get; set; }
    public DateTime DateArrivee { get; set; }
    public DateTime DateDepart { get; set; }
    public int NbPersonnes { get; set; }
    public decimal MontantHebergement { get; set; }
    public decimal MontantRemise { get; set; }
    public int? CodePromoId { get; set; }
    public CodePromo? CodePromo { get; set; }
    public decimal MontantTotal { get; set; }
    public StatutReservation Statut { get; set; }
    public DateTime? DateCheckIn { get; set; }
    public DateTime? DateCheckOut { get; set; }
    public string? CreeParUserId { get; set; }
    public DateTime DateCreation { get; set; } = DateTime.UtcNow;
    public ICollection<Paiement> Paiements { get; set; } = new List<Paiement>();
    public ICollection<ReservationPrestation> Prestations { get; set; } = new List<ReservationPrestation>();
    public AvisClient? Avis { get; set; }

    public decimal TotalPrestations()
    {
        return Prestations.Sum(p => p.SousTotal);
    }

    public decimal TotalPaye()
    {
        return Paiements.Sum(p => p.Montant);
    }

    public decimal ResteAPayer()
    {
        return Math.Max(0m, MontantTotal - TotalPaye());
    }

    public void RecalculerMontantTotal()
    {
        var baseHebergement = MontantHebergement > 0 ? MontantHebergement : MontantTotal;
        MontantTotal = Math.Max(0m, baseHebergement - MontantRemise) + TotalPrestations();
    }

    public void Annuler()
    {
        Statut = StatutReservation.Annulee;
    }
}

public class Paiement
{
    public int Id { get; set; }
    public int ReservationId { get; set; }
    public Reservation? Reservation { get; set; }
    public decimal Montant { get; set; }
    public ModePaiement Mode { get; set; }
    public DateTime DatePaiement { get; set; } = DateTime.UtcNow;
}

public class Alerte
{
    public int Id { get; set; }
    public TypeAlerte Type { get; set; }
    public string Message { get; set; } = "";
    public int? ReservationId { get; set; }
    public Reservation? Reservation { get; set; }
    public bool EstLue { get; set; }
    public DateTime DateCreation { get; set; } = DateTime.UtcNow;
}
