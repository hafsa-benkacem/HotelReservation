using System.Globalization;
using System.Text;
using ClosedXML.Excel;
using CsvHelper;
using CsvHelper.Configuration;
using Hotel.Core;
using Hotel.Core.Interfaces;

namespace Hotel.Services;

public class ExcelExportService : IExcelExportService
{
    public byte[] ExporterChambresExcel(IEnumerable<Chambre> chambres)
    {
        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add("Inventaire Chambres");

        // En-tête
        ws.Cell(1, 1).Value = "Numéro";
        ws.Cell(1, 2).Value = "Étage";
        ws.Cell(1, 3).Value = "Catégorie";
        ws.Cell(1, 4).Value = "Capacité";
        ws.Cell(1, 5).Value = "Statut Actuel";

        var headerRange = ws.Range(1, 1, 1, 5);
        headerRange.Style.Font.Bold = true;
        headerRange.Style.Font.FontColor = XLColor.White;
        headerRange.Style.Fill.BackgroundColor = XLColor.FromArgb(15, 41, 34); // Émeraude Profond #0F2922
        headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

        int row = 2;
        foreach (var c in chambres)
        {
            ws.Cell(row, 1).Value = c.Numero;
            ws.Cell(row, 2).Value = c.Etage;
            ws.Cell(row, 3).Value = c.TypeChambre?.Libelle ?? "";
            ws.Cell(row, 4).Value = c.TypeChambre?.Capacite ?? 0;
            ws.Cell(row, 5).Value = c.Statut.ToString();

            // Alternance légère de couleurs
            if (row % 2 == 1)
            {
                ws.Range(row, 1, row, 5).Style.Fill.BackgroundColor = XLColor.FromArgb(246, 244, 239); // Albâtre #F6F4EF
            }

            row++;
        }

        ws.Columns().AdjustToContents();

        using var ms = new MemoryStream();
        workbook.SaveAs(ms);
        return ms.ToArray();
    }

    public byte[] ExporterReservationsExcel(IEnumerable<Reservation> reservations)
    {
        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add("Réservations");

        // En-têtes
        ws.Cell(1, 1).Value = "Référence (GUID)";
        ws.Cell(1, 2).Value = "Nom Client";
        ws.Cell(1, 3).Value = "Prénom Client";
        ws.Cell(1, 4).Value = "Email Client";
        ws.Cell(1, 5).Value = "Chambre";
        ws.Cell(1, 6).Value = "Catégorie";
        ws.Cell(1, 7).Value = "Date Arrivée";
        ws.Cell(1, 8).Value = "Date Départ";
        ws.Cell(1, 9).Value = "Montant Total TTC";
        ws.Cell(1, 10).Value = "Total Payé";
        ws.Cell(1, 11).Value = "Reste à Payer";
        ws.Cell(1, 12).Value = "Statut";

        var headerRange = ws.Range(1, 1, 1, 12);
        headerRange.Style.Font.Bold = true;
        headerRange.Style.Font.FontColor = XLColor.White;
        headerRange.Style.Fill.BackgroundColor = XLColor.FromArgb(15, 41, 34); // Émeraude Profond #0F2922
        headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

        int row = 2;
        foreach (var r in reservations)
        {
            ws.Cell(row, 1).Value = r.Reference.ToString();
            ws.Cell(row, 2).Value = r.Client?.Nom ?? "";
            ws.Cell(row, 3).Value = r.Client?.Prenom ?? "";
            ws.Cell(row, 4).Value = r.Client?.Email ?? "";
            ws.Cell(row, 5).Value = r.Chambre?.Numero ?? "";
            ws.Cell(row, 6).Value = r.Chambre?.TypeChambre?.Libelle ?? "";
            ws.Cell(row, 7).Value = r.DateArrivee.ToString("dd/MM/yyyy");
            ws.Cell(row, 8).Value = r.DateDepart.ToString("dd/MM/yyyy");
            ws.Cell(row, 9).Value = r.MontantTotal;
            ws.Cell(row, 9).Style.NumberFormat.Format = "#,##0.00 \"DH\"";
            ws.Cell(row, 10).Value = r.TotalPaye();
            ws.Cell(row, 10).Style.NumberFormat.Format = "#,##0.00 \"DH\"";
            ws.Cell(row, 11).Value = r.ResteAPayer();
            ws.Cell(row, 11).Style.NumberFormat.Format = "#,##0.00 \"DH\"";
            ws.Cell(row, 12).Value = r.Statut.ToString();

            if (row % 2 == 1)
            {
                ws.Range(row, 1, row, 12).Style.Fill.BackgroundColor = XLColor.FromArgb(246, 244, 239);
            }

            row++;
        }

        ws.Columns().AdjustToContents();

        using var ms = new MemoryStream();
        workbook.SaveAs(ms);
        return ms.ToArray();
    }

    public byte[] ExporterReservationsCsv(IEnumerable<Reservation> reservations)
    {
        var records = reservations.Select(r => new ReservationCsvRecord
        {
            Reference = r.Reference.ToString(),
            ClientNom = r.Client?.Nom ?? "",
            ClientPrenom = r.Client?.Prenom ?? "",
            ClientEmail = r.Client?.Email ?? "",
            ChambreNumero = r.Chambre?.Numero ?? "",
            Categorie = r.Chambre?.TypeChambre?.Libelle ?? "",
            DateArrivee = r.DateArrivee.ToString("yyyy-MM-dd"),
            DateDepart = r.DateDepart.ToString("yyyy-MM-dd"),
            MontantTotal = r.MontantTotal,
            TotalPaye = r.TotalPaye(),
            ResteAPayer = r.ResteAPayer(),
            Statut = r.Statut.ToString()
        }).ToList();

        var config = new CsvConfiguration(CultureInfo.GetCultureInfo("fr-FR"))
        {
            Delimiter = ";"
        };

        using var sw = new StringWriter();
        using var csv = new CsvWriter(sw, config);
        csv.WriteRecords(records);

        return Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sw.ToString())).ToArray();
    }
}
