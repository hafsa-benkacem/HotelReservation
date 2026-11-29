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

public class ReservationRequestDto
{
    public int ClientId { get; set; }
    public int ChambreId { get; set; }
    public DateTime DateArrivee { get; set; }
    public DateTime DateDepart { get; set; }
    public int NbPersonnes { get; set; }
    public string? CreeParUserId { get; set; }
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
