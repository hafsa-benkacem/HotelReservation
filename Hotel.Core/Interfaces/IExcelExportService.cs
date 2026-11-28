using Hotel.Core;

namespace Hotel.Core.Interfaces;

public class ReservationCsvRecord
{
    public string Reference { get; set; } = string.Empty;
    public string ClientNom { get; set; } = string.Empty;
    public string ClientPrenom { get; set; } = string.Empty;
    public string ClientEmail { get; set; } = string.Empty;
    public string ChambreNumero { get; set; } = string.Empty;
    public string Categorie { get; set; } = string.Empty;
    public string DateArrivee { get; set; } = string.Empty;
    public string DateDepart { get; set; } = string.Empty;
    public decimal MontantTotal { get; set; }
    public decimal TotalPaye { get; set; }
    public decimal ResteAPayer { get; set; }
    public string Statut { get; set; } = string.Empty;
}

public interface IExcelExportService
{
    byte[] ExporterChambresExcel(IEnumerable<Chambre> chambres);
    byte[] ExporterReservationsExcel(IEnumerable<Reservation> reservations);
    byte[] ExporterReservationsCsv(IEnumerable<Reservation> reservations);
}
