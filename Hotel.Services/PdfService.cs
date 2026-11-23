using Hotel.Core;
using Hotel.Core.Interfaces;
using QRCoder;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Hotel.Services;

public class PdfService : IPdfService
{
    static PdfService()
    {
        // Licence Community gratuite pour QuestPDF
        QuestPDF.Settings.License = LicenseType.Community;
    }

    /// <summary>
    /// Génère un QR Code sous forme d'image PNG avec QRCoder.
    /// </summary>
    public byte[] GenererQrCodePng(string donnees, int pixelsParModule = 10)
    {
        using var qrGenerator = new QRCodeGenerator();
        using var qrCodeData = qrGenerator.CreateQrCode(donnees, QRCodeGenerator.ECCLevel.Q);
        var qrCode = new PngByteQRCode(qrCodeData);
        return qrCode.GetGraphic(pixelsParModule);
    }

    /// <summary>
    /// Génère le bon de réservation PDF haut de gamme avec QuestPDF (BO-10 / FO-05).
    /// </summary>
    public byte[] GenererBonReservationPdf(Reservation reservation)
    {
        // 1. Génération du QR Code encodant la référence GUID (RG6)
        var referenceStr = reservation.Reference.ToString();
        var qrCodeBytes = GenererQrCodePng(referenceStr, 8);

        // 2. Construction du Document PDF
        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(35);
                page.PageColor(Colors.White);
                page.DefaultTextStyle(x => x.FontSize(10).FontColor("#1F2933"));

                // ==========================================
                // EN-TÊTE DU DOCUMENT
                // ==========================================
                page.Header().Column(header =>
                {
                    header.Item().Row(row =>
                    {
                        // Titre & Logo Hôtel
                        row.RelativeItem().Column(col =>
                        {
                            col.Item().Text("GRAND HÔTEL PRESTIGE")
                                .FontSize(20).Bold().FontColor("#1B2A41");
                            col.Item().Text("Bon Officiel de Réservation")
                                .FontSize(13).FontColor("#C9A24D").SemiBold();
                            col.Item().Text("12 Avenue des Palmiers, 75008 Paris · +33 1 42 68 55 00 · contact@grandhotel.fr")
                                .FontSize(8).FontColor("#6B7280");
                        });

                        // QR Code à scanner à l'arrivée (BO-14)
                        row.ConstantItem(90).Column(col =>
                        {
                            col.Item().Width(80).Height(80).Image(qrCodeBytes);
                            col.Item().Text("Scanner à l'arrivée")
                                .FontSize(7).FontColor("#6B7280").AlignCenter();
                        });
                    });

                    // Liseré doré de séparation
                    header.Item().PaddingTop(10).LineHorizontal(2).LineColor("#C9A24D");
                });

                // ==========================================
                // CONTENU PRINCIPAL
                // ==========================================
                page.Content().PaddingTop(20).Column(content =>
                {
                    // Bloc Référence et Statut
                    content.Item().Background("#F7F4EE").Padding(12).Row(row =>
                    {
                        row.RelativeItem().Column(col =>
                        {
                            col.Item().Text("RÉFÉRENCE UNIQUE (GUID)").FontSize(8).Bold().FontColor("#6B7280");
                            col.Item().Text(reservation.Reference.ToString()).FontSize(11).Bold().FontColor("#1B2A41");
                        });

                        row.ConstantItem(120).AlignRight().Column(col =>
                        {
                            col.Item().Text("STATUT").FontSize(8).Bold().FontColor("#6B7280");
                            var statutTexte = reservation.Statut switch
                            {
                                StatutReservation.Confirmee => "CONFIRMÉE",
                                StatutReservation.EnAttente => "EN ATTENTE",
                                StatutReservation.Annulee => "ANNULÉE",
                                _ => "TERMINÉE"
                            };
                            var statutCouleur = reservation.Statut == StatutReservation.Confirmee ? "#2E8B57" :
                                                reservation.Statut == StatutReservation.Annulee ? "#C0392B" : "#E0A100";

                            col.Item().Text(statutTexte).FontSize(11).Bold().FontColor(statutCouleur);
                        });
                    });

                    // Grille 2 Colonnes : Client & Séjour
                    content.Item().PaddingTop(18).Row(row =>
                    {
                        // Colonne 1 : Titulaire
                        row.RelativeItem().Border(1).BorderColor("#E2DDD3").Padding(12).Column(col =>
                        {
                            col.Item().Text("TITULAIRE DU SÉJOUR").FontSize(10).Bold().FontColor("#1B2A41");
                            col.Item().PaddingTop(5).Text($"Nom & Prénom : {reservation.Client?.Prenom} {reservation.Client?.Nom}").Bold();
                            col.Item().Text($"E-mail : {reservation.Client?.Email}");
                            col.Item().Text($"Téléphone : {reservation.Client?.Telephone ?? "Non renseigné"}");
                            col.Item().Text($"Pièce d'identité : {reservation.Client?.PieceIdentite ?? "À présenter à l'arrivée"}");
                        });

                        row.ConstantItem(15);

                        // Colonne 2 : Dates & Hébergement
                        row.RelativeItem().Border(1).BorderColor("#E2DDD3").Padding(12).Column(col =>
                        {
                            col.Item().Text("DÉTAILS DU SÉJOUR").FontSize(10).Bold().FontColor("#1B2A41");
                            col.Item().PaddingTop(5).Text($"Chambre : {reservation.Chambre?.TypeChambre?.Libelle} (N° {reservation.Chambre?.Numero})").Bold();
                            col.Item().Text($"Arrivée : {reservation.DateArrivee:dd/MM/yyyy} (à partir de 15h00)");
                            col.Item().Text($"Départ : {reservation.DateDepart:dd/MM/yyyy} (jusqu'à 12h00)");
                            col.Item().Text($"Durée : {(reservation.DateDepart - reservation.DateArrivee).Days} nuits · {reservation.NbPersonnes} personne(s)");
                        });
                    });

                    // Tableau Récapitulatif Tarifaire
                    content.Item().PaddingTop(25).Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn(3);
                            columns.RelativeColumn(1);
                            columns.RelativeColumn(1);
                        });

                        // En-tête de table
                        table.Header(header =>
                        {
                            header.Cell().Background("#1B2A41").Padding(7).Text("Désignation").FontColor(Colors.White).Bold();
                            header.Cell().Background("#1B2A41").Padding(7).AlignCenter().Text("Nuits").FontColor(Colors.White).Bold();
                            header.Cell().Background("#1B2A41").Padding(7).AlignRight().Text("Total").FontColor(Colors.White).Bold();
                        });

                        var nbNuits = (reservation.DateDepart - reservation.DateArrivee).Days;
                        table.Cell().BorderBottom(1).BorderColor("#E2DDD3").Padding(8)
                            .Text($"Séjour en {reservation.Chambre?.TypeChambre?.Libelle ?? "Chambre Standard"} - Chambre N° {reservation.Chambre?.Numero}");
                        table.Cell().BorderBottom(1).BorderColor("#E2DDD3").Padding(8).AlignCenter().Text(nbNuits.ToString());
                        table.Cell().BorderBottom(1).BorderColor("#E2DDD3").Padding(8).AlignRight().Text($"{reservation.MontantTotal:N2} €").Bold();
                    });

                    // Bilan Financier
                    content.Item().PaddingTop(10).AlignRight().Width(240).Column(bilan =>
                    {
                        var totalPaye = reservation.Paiements?.Sum(p => p.Montant) ?? 0m;
                        var reste = reservation.MontantTotal - totalPaye;

                        bilan.Item().Row(r =>
                        {
                            r.RelativeItem().Text("Total séjour TTC :");
                            r.ConstantItem(80).AlignRight().Text($"{reservation.MontantTotal:N2} €").Bold();
                        });

                        bilan.Item().Row(r =>
                        {
                            r.RelativeItem().Text("Acompte / Payé :");
                            r.ConstantItem(80).AlignRight().Text($"{totalPaye:N2} €").FontColor("#2E8B57");
                        });

                        bilan.Item().PaddingTop(3).BorderTop(1).BorderColor("#C9A24D").Row(r =>
                        {
                            r.RelativeItem().Text("Reste à régler :").Bold().FontColor("#1B2A41");
                            r.ConstantItem(80).AlignRight().Text($"{reste:N2} €").Bold().FontColor("#1B2A41");
                        });
                    });

                    // Consignes d'accueil
                    content.Item().PaddingTop(30).Background("#F7F4EE").Padding(10).Column(consignes =>
                    {
                        consignes.Item().Text("CONDITIONS D'ACCUEIL & CHECK-IN").FontSize(9).Bold().FontColor("#1B2A41");
                        consignes.Item().PaddingTop(3).Text("• Présentez ce bon imprimé ou sur votre smartphone à la réception lors de votre arrivée.")
                            .FontSize(8).FontColor("#6B7280");
                        consignes.Item().Text("• Une pièce d'identité en cours de validité sera demandée pour chaque occupant.")
                            .FontSize(8).FontColor("#6B7280");
                        consignes.Item().Text("• Horaires : Arrivée dès 15h00 | Départ jusqu'à 12h00. Bagagerie disponible 24h/24.")
                            .FontSize(8).FontColor("#6B7280");
                    });
                });

                // ==========================================
                // PIED DE PAGE
                // ==========================================
                page.Footer().Row(footer =>
                {
                    footer.RelativeItem().Text("Grand Hôtel Prestige · Réservations en ligne et Back-office unifiés")
                        .FontSize(8).FontColor("#6B7280");
                    footer.ConstantItem(100).AlignRight().Text(x =>
                    {
                        x.Span("Page ");
                        x.CurrentPageNumber();
                        x.Span(" sur ");
                        x.TotalPages();
                    });
                });
            });
        });

        return document.GeneratePdf();
    }
}
