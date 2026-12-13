using System.ComponentModel.DataAnnotations;
using Hotel.Core;
using Hotel.Core.DTOs;

namespace Hotel.Web.Models;

public class RechercheDisponibiliteViewModel
{
    [Required(ErrorMessage = "La date d'arrivée est obligatoire.")]
    [DataType(DataType.Date)]
    [Display(Name = "Date d'arrivée")]
    public DateTime DateArrivee { get; set; } = DateTime.Today;

    [Required(ErrorMessage = "La date de départ est obligatoire.")]
    [DataType(DataType.Date)]
    [Display(Name = "Date de départ")]
    public DateTime DateDepart { get; set; } = DateTime.Today.AddDays(1);

    [Range(1, 10, ErrorMessage = "Le nombre de personnes doit être compris entre 1 et 10.")]
    [Display(Name = "Personnes")]
    public int NbPersonnes { get; set; } = 2;

    [Display(Name = "Catégorie de chambre")]
    public int? TypeChambreId { get; set; }

    public string Tri { get; set; } = "prix_asc";
    public int Page { get; set; } = 1;
    public int TotalPages { get; set; } = 1;
    public int TotalResultats { get; set; }

    public IEnumerable<ChambreDisponibleDto> Resultats { get; set; } = new List<ChambreDisponibleDto>();
    public IEnumerable<TypeChambre> TypesChambres { get; set; } = new List<TypeChambre>();
}

public class ReservationConfirmViewModel
{
    [Required]
    public int ChambreId { get; set; }

    public string NumeroChambre { get; set; } = string.Empty;
    public string TypeChambreLibelle { get; set; } = string.Empty;
    public string? TypeChambreDescription { get; set; }

    [Required]
    [DataType(DataType.Date)]
    [Display(Name = "Date d'arrivée")]
    public DateTime DateArrivee { get; set; }

    [Required]
    [DataType(DataType.Date)]
    [Display(Name = "Date de départ")]
    public DateTime DateDepart { get; set; }

    [Required]
    [Display(Name = "Nombre de personnes")]
    public int NbPersonnes { get; set; }

    public int NbNuits { get; set; }

    public decimal MontantHebergement { get; set; }
    public decimal MontantRemise { get; set; }

    [Display(Name = "Montant total")]
    public decimal MontantTotal { get; set; }

    [Display(Name = "Code promo")]
    public string? CodePromo { get; set; }

    public List<int> SelectedPrestationIds { get; set; } = new();
    public List<Prestation> PrestationsDisponibles { get; set; } = new();

    public string ClientNom { get; set; } = string.Empty;
    public string ClientPrenom { get; set; } = string.Empty;
    public string ClientEmail { get; set; } = string.Empty;
    public string? ClientTelephone { get; set; }
    public string? ImageUrl { get; set; }
}

public class PaiementEnLigneViewModel
{
    [Required]
    public Guid Reference { get; set; }

    public int ReservationId { get; set; }
    public string ChambreLibelle { get; set; } = string.Empty;
    public string NumeroChambre { get; set; } = string.Empty;
    public string DatesSejour { get; set; } = string.Empty;
    public decimal MontantTotal { get; set; }
    public decimal DejaPaye { get; set; }
    public decimal ResteAPayer { get; set; }

    [Required(ErrorMessage = "Le montant est obligatoire.")]
    [Range(1, 100000, ErrorMessage = "Le montant doit être supérieur à 0.")]
    [Display(Name = "Montant à régler")]
    public decimal Montant { get; set; }

    [Required(ErrorMessage = "Le nom du titulaire est obligatoire.")]
    [Display(Name = "Titulaire de la carte")]
    public string NomTitulaire { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le numéro de carte est obligatoire.")]
    [Display(Name = "Numéro de carte")]
    [RegularExpression(@"^(\d{4}[\s-]?){3}\d{4}$", ErrorMessage = "Veuillez entrer un numéro de carte valide à 16 chiffres.")]
    public string NumeroCarte { get; set; } = string.Empty;

    [Required(ErrorMessage = "La date d'expiration est obligatoire.")]
    [Display(Name = "Date d'expiration (MM/AA)")]
    [RegularExpression(@"^(0[1-9]|1[0-2])\/?([0-9]{2})$", ErrorMessage = "Format MM/AA requis.")]
    public string DateExpiration { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le CVV est obligatoire.")]
    [Display(Name = "Cryptogramme (CVV)")]
    [RegularExpression(@"^[0-9]{3,4}$", ErrorMessage = "3 ou 4 chiffres requis.")]
    public string Cvv { get; set; } = string.Empty;
}
