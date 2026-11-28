using Microsoft.AspNetCore.Identity;

namespace Hotel.Core;

public enum StatutChambre { Disponible, Maintenance, HorsService }
public enum StatutReservation { EnAttente, Confirmee, Annulee, Terminee }
public enum ModePaiement { Especes, Carte, Virement }
public enum TypeAlerte { ArriveeProche, DepartProche, PaiementIncomplet, Maintenance }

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
    public decimal MontantTotal { get; set; }
    public StatutReservation Statut { get; set; }
    public string? CreeParUserId { get; set; }
    public DateTime DateCreation { get; set; } = DateTime.UtcNow;
    public ICollection<Paiement> Paiements { get; set; } = new List<Paiement>();

    public decimal TotalPaye()
    {
        return Paiements.Sum(p => p.Montant);
    }

    public decimal ResteAPayer()
    {
        return MontantTotal - TotalPaye();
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