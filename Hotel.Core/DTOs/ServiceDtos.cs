namespace Hotel.Core.DTOs;

public class ChambreDisponibleDto
{
    public int ChambreId { get; set; }
    public string Numero { get; set; } = string.Empty;
    public int Etage { get; set; }
    public int TypeChambreId { get; set; }
    public string TypeLibelle { get; set; } = string.Empty;
    public string? TypeDescription { get; set; }
    public int Capacite { get; set; }
    public int NbNuits { get; set; }
    public decimal PrixTotal { get; set; }
    public decimal PrixParNuitMoyen => NbNuits > 0 ? Math.Round(PrixTotal / NbNuits, 2) : PrixTotal;
    public string? ImageUrl { get; set; }
}

public class PrestationSelectionDto
{
    public int PrestationId { get; set; }
    public int Quantite { get; set; } = 1;
}

public class CodePromoValidationDto
{
    public bool EstValide { get; set; }
    public string Message { get; set; } = string.Empty;
    public int? CodePromoId { get; set; }
    public string? Code { get; set; }
    public decimal MontantRemise { get; set; }
}

public class ReservationRequestDto
{
    public int ClientId { get; set; }
    public int ChambreId { get; set; }
    public DateTime DateArrivee { get; set; }
    public DateTime DateDepart { get; set; }
    public int NbPersonnes { get; set; }
    public string? CreeParUserId { get; set; }
    public string? CodePromo { get; set; }
    public List<PrestationSelectionDto> Prestations { get; set; } = new();
}

public class ReservationResultDto
{
    public bool Succes { get; set; }
    public string? MessageErreur { get; set; }
    public Reservation? Reservation { get; set; }

    public static ReservationResultDto Reussite(Reservation reservation) => new()
    {
        Succes = true,
        Reservation = reservation
    };

    public static ReservationResultDto Echec(string message) => new()
    {
        Succes = false,
        MessageErreur = message
    };
}

public class SmtpSettingsDto
{
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 587;
    public string Expediteur { get; set; } = "contact@maison-zellige.com";
    public string NomExpediteur { get; set; } = "Maison Zellige · Hôtel & Spa";
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public class EmailSendResult
{
    public bool Succes { get; set; }
    public bool EstModeSimulation { get; set; }
    public string Message { get; set; } = string.Empty;
    public string? CheminArchiveEml { get; set; }
    public string? ErreurDetail { get; set; }
}
