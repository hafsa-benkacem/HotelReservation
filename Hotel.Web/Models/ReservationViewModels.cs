using System.ComponentModel.DataAnnotations;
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

    public IEnumerable<ChambreDisponibleDto> Resultats { get; set; } = new List<ChambreDisponibleDto>();
    public IEnumerable<Hotel.Core.TypeChambre> TypesChambres { get; set; } = new List<Hotel.Core.TypeChambre>();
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

    [Display(Name = "Montant total")]
    public decimal MontantTotal { get; set; }

    // Infos client pré-remplies
    public string ClientNom { get; set; } = string.Empty;
    public string ClientPrenom { get; set; } = string.Empty;
    public string ClientEmail { get; set; } = string.Empty;
    public string? ClientTelephone { get; set; }
}
