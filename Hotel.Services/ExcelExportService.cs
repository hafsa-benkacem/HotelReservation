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

    public byte[] ExporterClientsExcel(IEnumerable<Client> clients)
    {
        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add("Clients");

        ws.Cell(1, 1).Value = "Nom";
        ws.Cell(1, 2).Value = "Prénom";
        ws.Cell(1, 3).Value = "E-mail";
        ws.Cell(1, 4).Value = "Téléphone";
        ws.Cell(1, 5).Value = "Pièce d'Identité";
        ws.Cell(1, 6).Value = "Séjours";

        var headerRange = ws.Range(1, 1, 1, 6);
        headerRange.Style.Font.Bold = true;
        headerRange.Style.Font.FontColor = XLColor.White;
        headerRange.Style.Fill.BackgroundColor = XLColor.FromArgb(15, 41, 34);
        headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

        int row = 2;
        foreach (var c in clients)
        {
            ws.Cell(row, 1).Value = c.Nom;
            ws.Cell(row, 2).Value = c.Prenom;
            ws.Cell(row, 3).Value = c.Email;
            ws.Cell(row, 4).Value = c.Telephone ?? "";
            ws.Cell(row, 5).Value = c.PieceIdentite ?? "";
            ws.Cell(row, 6).Value = c.Reservations?.Count ?? 0;

            if (row % 2 == 1)
            {
                ws.Range(row, 1, row, 6).Style.Fill.BackgroundColor = XLColor.FromArgb(246, 244, 239);
            }
            row++;
        }

        ws.Columns().AdjustToContents();
        using var ms = new MemoryStream();
        workbook.SaveAs(ms);
        return ms.ToArray();
    }

    public byte[] ExporterClientsCsv(IEnumerable<Client> clients)
    {
        var records = clients.Select(c => new ClientImportRow
        {
            Nom = c.Nom,
            Prenom = c.Prenom,
            Email = c.Email,
            Telephone = c.Telephone,
            PieceIdentite = c.PieceIdentite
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

    public List<ChambreImportRow> ImporterChambres(string filePath)
    {
        var tables = LireTableDepuisFichier(filePath);
        var result = new List<ChambreImportRow>();
        foreach (var row in tables)
        {
            var numero = LireColonne(row, "numero", "numéro", "num", "chambre", "n° chambre");
            if (string.IsNullOrWhiteSpace(numero)) continue;

            var etageStr = LireColonne(row, "etage", "étage");
            var etage = int.TryParse(etageStr, out var e) && e >= 0 ? e : 1;
            var categorie = LireColonne(row, "categorie", "catégorie", "type", "typechambre", "type de chambre");
            var statut = LireColonne(row, "statut", "statut actuel", "statut operationnel");

            result.Add(new ChambreImportRow
            {
                Numero = numero.Trim(),
                Etage = etage,
                Categorie = string.IsNullOrWhiteSpace(categorie) ? "Standard" : categorie.Trim(),
                Statut = string.IsNullOrWhiteSpace(statut) ? "Disponible" : statut.Trim()
            });
        }
        return result;
    }

    public List<ClientImportRow> ImporterClients(string filePath)
    {
        var tables = LireTableDepuisFichier(filePath);
        var result = new List<ClientImportRow>();
        foreach (var row in tables)
        {
            var email = LireColonne(row, "email", "e-mail", "mail", "courriel");
            var nom = LireColonne(row, "nom", "lastname");
            var prenom = LireColonne(row, "prenom", "prénom", "firstname");
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(nom)) continue;

            result.Add(new ClientImportRow
            {
                Nom = nom.Trim(),
                Prenom = string.IsNullOrWhiteSpace(prenom) ? "-" : prenom.Trim(),
                Email = email.Trim(),
                Telephone = LireColonne(row, "telephone", "téléphone", "tel", "phone"),
                PieceIdentite = LireColonne(row, "pieceidentite", "pièce d'identité", "piece d'identite", "cin", "passeport")
            });
        }
        return result;
    }

    private static List<Dictionary<string, string>> LireTableDepuisFichier(string filePath)
    {
        var ext = Path.GetExtension(filePath).ToLowerInvariant();
        if (ext == ".csv")
        {
            return LireCsv(filePath);
        }
        if (ext == ".xlsx" || ext == ".xlsm")
        {
            return LireExcel(filePath);
        }
        throw new NotSupportedException($"Format non supporté ({ext}). Utilisez .xlsx ou .csv.");
    }

    private static List<Dictionary<string, string>> LireExcel(string filePath)
    {
        var rows = new List<Dictionary<string, string>>();
        using var workbook = new XLWorkbook(filePath);
        var ws = workbook.Worksheets.FirstOrDefault();
        if (ws == null) return rows;

        var used = ws.RangeUsed();
        if (used == null) return rows;

        var firstRow = used.FirstRow().RowNumber();
        var lastRow = used.LastRow().RowNumber();
        var firstCol = used.FirstColumn().ColumnNumber();
        var lastCol = used.LastColumn().ColumnNumber();

        var headers = new Dictionary<int, string>();
        for (int c = firstCol; c <= lastCol; c++)
        {
            var h = NormaliserCle(ws.Cell(firstRow, c).GetString());
            if (!string.IsNullOrEmpty(h))
            {
                headers[c] = h;
            }
        }

        for (int r = firstRow + 1; r <= lastRow; r++)
        {
            var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            bool hasData = false;
            foreach (var kv in headers)
            {
                var val = ws.Cell(r, kv.Key).GetString().Trim();
                if (!string.IsNullOrEmpty(val)) hasData = true;
                dict[kv.Value] = val;
            }
            if (hasData) rows.Add(dict);
        }
        return rows;
    }

    private static List<Dictionary<string, string>> LireCsv(string filePath)
    {
        var rows = new List<Dictionary<string, string>>();
        var content = File.ReadAllText(filePath, Encoding.UTF8);
        if (string.IsNullOrWhiteSpace(content)) return rows;

        var firstLine = content.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? "";
        var delimiter = firstLine.Contains(';') ? ";" : ",";

        var config = new CsvConfiguration(CultureInfo.GetCultureInfo("fr-FR"))
        {
            Delimiter = delimiter,
            MissingFieldFound = null,
            HeaderValidated = null,
            BadDataFound = null
        };

        using var sr = new StringReader(content);
        using var csv = new CsvReader(sr, config);
        if (!csv.Read() || !csv.ReadHeader()) return rows;

        var headers = (csv.HeaderRecord ?? Array.Empty<string>())
            .Select(NormaliserCle)
            .ToArray();

        while (csv.Read())
        {
            var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            bool hasData = false;
            for (int i = 0; i < headers.Length; i++)
            {
                if (string.IsNullOrEmpty(headers[i])) continue;
                var val = csv.GetField(i)?.Trim() ?? string.Empty;
                if (!string.IsNullOrEmpty(val)) hasData = true;
                dict[headers[i]] = val;
            }
            if (hasData) rows.Add(dict);
        }
        return rows;
    }

    private static string NormaliserCle(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return string.Empty;
        var norm = raw.Trim().ToLowerInvariant()
            .Replace("é", "e").Replace("è", "e").Replace("ê", "e")
            .Replace("à", "a").Replace("â", "a")
            .Replace("î", "i").Replace("ï", "i")
            .Replace("ô", "o").Replace("û", "u")
            .Replace("°", "").Replace("'", "").Replace(" ", "").Replace("_", "").Replace("-", "");
        return norm;
    }

    private static string LireColonne(Dictionary<string, string> row, params string[] aliases)
    {
        foreach (var alias in aliases)
        {
            var key = NormaliserCle(alias);
            if (row.TryGetValue(key, out var val) && !string.IsNullOrWhiteSpace(val))
            {
                return val;
            }
        }
        return string.Empty;
    }
}
