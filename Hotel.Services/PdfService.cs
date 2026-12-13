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
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public byte[] GenererQrCodePng(string donnees, int pixelsParModule = 10)
    {
        using var qrGenerator = new QRCodeGenerator();
        using var qrCodeData = qrGenerator.CreateQrCode(donnees, QRCodeGenerator.ECCLevel.Q);
        var qrCode = new PngByteQRCode(qrCodeData);
        return qrCode.GetGraphic(pixelsParModule);
    }

    public byte[] GenererBonReservationPdf(Reservation reservation)
    {
        var referenceStr = reservation.Reference.ToString();
        var qrCodeBytes = GenererQrCodePng(referenceStr, 8);

        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(35);
                page.PageColor(Colors.White);
                page.DefaultTextStyle(x => x.FontSize(10).FontColor("#1C2422"));

                page.Header().Column(header =>
                {
                    header.Item().Row(row =>
                    {
                        row.RelativeItem().Column(col =>
                        {
                            col.Item().Text("MAISON ZELLIGE · HÔTEL & SPA")
                                .FontSize(20).Bold().FontColor("#0F2922");
                            col.Item().Text("Bon Officiel de Réservation")
                                .FontSize(13).FontColor("#B58E47").SemiBold();
                            col.Item().Text("12 Avenue des Oliviers, Marrakech · +212 5 24 00 00 00 · contact@maison-zellige.com")
                                .FontSize(8).FontColor("#64706D");
                        });

                        row.ConstantItem(90).Column(col =>
                        {
                            col.Item().Width(80).Height(80).Image(qrCodeBytes);
                            col.Item().Text("Scanner à l'arrivée")
                                .FontSize(7).FontColor("#64706D").AlignCenter();
                        });
                    });

                    header.Item().PaddingTop(10).LineHorizontal(2).LineColor("#D4AF6A");
                });

                page.Content().PaddingTop(20).Column(content =>
                {
                    content.Item().Background("#F6F4EF").Padding(12).Row(row =>
                    {
                        row.RelativeItem().Column(col =>
                        {
                            col.Item().Text("RÉFÉRENCE UNIQUE (GUID)").FontSize(8).Bold().FontColor("#64706D");
                            col.Item().Text(reservation.Reference.ToString()).FontSize(11).Bold().FontColor("#0F2922");
                        });

                        row.ConstantItem(120).AlignRight().Column(col =>
                        {
                            col.Item().Text("STATUT").FontSize(8).Bold().FontColor("#64706D");
                            var statutTexte = reservation.Statut switch
                            {
                                StatutReservation.Confirmee => "CONFIRMÉE",
                                StatutReservation.EnSejour => "EN SÉJOUR",
                                StatutReservation.EnAttente => "EN ATTENTE",
                                StatutReservation.Annulee => "ANNULÉE",
                                _ => "TERMINÉE"
                            };
                            var statutCouleur = reservation.Statut is StatutReservation.Confirmee or StatutReservation.EnSejour ? "#256D4E" :
                                                reservation.Statut == StatutReservation.Annulee ? "#B5372A" : "#C68814";

                            col.Item().Text(statutTexte).FontSize(11).Bold().FontColor(statutCouleur);
                        });
                    });

                    content.Item().PaddingTop(18).Row(row =>
                    {
                        row.RelativeItem().Border(1).BorderColor("#E3DFD5").Padding(12).Column(col =>
                        {
                            col.Item().Text("TITULAIRE DU SÉJOUR").FontSize(10).Bold().FontColor("#0F2922");
                            col.Item().PaddingTop(5).Text($"Nom & Prénom : {reservation.Client?.Prenom} {reservation.Client?.Nom}").Bold();
                            col.Item().Text($"E-mail : {reservation.Client?.Email}");
                            col.Item().Text($"Téléphone : {reservation.Client?.Telephone ?? "Non renseigné"}");
                            col.Item().Text($"Pièce d'identité : {reservation.Client?.PieceIdentite ?? "À présenter à l'arrivée"}");
                        });

                        row.ConstantItem(15);

                        row.RelativeItem().Border(1).BorderColor("#E3DFD5").Padding(12).Column(col =>
                        {
                            col.Item().Text("DÉTAILS DU SÉJOUR").FontSize(10).Bold().FontColor("#0F2922");
                            col.Item().PaddingTop(5).Text($"Chambre : {reservation.Chambre?.TypeChambre?.Libelle} (N° {reservation.Chambre?.Numero})").Bold();
                            col.Item().Text($"Arrivée : {reservation.DateArrivee:dd/MM/yyyy} (à partir de 15h00)");
                            col.Item().Text($"Départ : {reservation.DateDepart:dd/MM/yyyy} (jusqu'à 12h00)");
                            col.Item().Text($"Durée : {(reservation.DateDepart - reservation.DateArrivee).Days} nuits · {reservation.NbPersonnes} personne(s)");
                        });
                    });

                    content.Item().PaddingTop(25).Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn(3);
                            columns.RelativeColumn(1);
                            columns.RelativeColumn(1);
                        });

                        table.Header(header =>
                        {
                            header.Cell().Background("#0F2922").Padding(7).Text("Désignation").FontColor(Colors.White).Bold();
                            header.Cell().Background("#0F2922").Padding(7).AlignCenter().Text("Qté / Nuits").FontColor(Colors.White).Bold();
                            header.Cell().Background("#0F2922").Padding(7).AlignRight().Text("Total").FontColor(Colors.White).Bold();
                        });

                        var nbNuits = Math.Max(1, (reservation.DateDepart - reservation.DateArrivee).Days);
                        var hebergement = reservation.MontantHebergement > 0
                            ? reservation.MontantHebergement
                            : reservation.MontantTotal - reservation.TotalPrestations() + reservation.MontantRemise;

                        table.Cell().BorderBottom(1).BorderColor("#E3DFD5").Padding(8)
                            .Text($"Hébergement · {reservation.Chambre?.TypeChambre?.Libelle ?? "Chambre"} (N° {reservation.Chambre?.Numero})");
                        table.Cell().BorderBottom(1).BorderColor("#E3DFD5").Padding(8).AlignCenter().Text(nbNuits.ToString());
                        table.Cell().BorderBottom(1).BorderColor("#E3DFD5").Padding(8).AlignRight().Text($"{hebergement:N2} DH").Bold();

                        if (reservation.MontantRemise > 0)
                        {
                            table.Cell().BorderBottom(1).BorderColor("#E3DFD5").Padding(8)
                                .Text($"Remise Code Promo {(reservation.CodePromo?.Code ?? "")}").FontColor("#256D4E");
                            table.Cell().BorderBottom(1).BorderColor("#E3DFD5").Padding(8).AlignCenter().Text("-");
                            table.Cell().BorderBottom(1).BorderColor("#E3DFD5").Padding(8).AlignRight().Text($"-{reservation.MontantRemise:N2} DH").FontColor("#256D4E").Bold();
                        }

                        foreach (var extra in reservation.Prestations)
                        {
                            table.Cell().BorderBottom(1).BorderColor("#E3DFD5").Padding(8).Text($"Extra · {extra.LibelleSnapshot}");
                            table.Cell().BorderBottom(1).BorderColor("#E3DFD5").Padding(8).AlignCenter().Text(extra.Quantite.ToString());
                            table.Cell().BorderBottom(1).BorderColor("#E3DFD5").Padding(8).AlignRight().Text($"{extra.SousTotal:N2} DH").Bold();
                        }
                    });

                    content.Item().PaddingTop(10).AlignRight().Width(240).Column(bilan =>
                    {
                        var totalPaye = reservation.Paiements?.Sum(p => p.Montant) ?? 0m;
                        var reste = Math.Max(0m, reservation.MontantTotal - totalPaye);

                        bilan.Item().Row(r =>
                        {
                            r.RelativeItem().Text("Total séjour TTC :");
                            r.ConstantItem(95).AlignRight().Text($"{reservation.MontantTotal:N2} DH").Bold();
                        });

                        bilan.Item().Row(r =>
                        {
                            r.RelativeItem().Text("Acompte / Payé :");
                            r.ConstantItem(95).AlignRight().Text($"{totalPaye:N2} DH").FontColor("#256D4E");
                        });

                        bilan.Item().PaddingTop(3).BorderTop(1).BorderColor("#D4AF6A").Row(r =>
                        {
                            r.RelativeItem().Text("Reste à régler :").Bold().FontColor("#0F2922");
                            r.ConstantItem(95).AlignRight().Text($"{reste:N2} DH").Bold().FontColor("#0F2922");
                        });
                    });

                    content.Item().PaddingTop(30).Background("#F6F4EF").Padding(10).Column(consignes =>
                    {
                        consignes.Item().Text("CONDITIONS D'ACCUEIL & CHECK-IN").FontSize(9).Bold().FontColor("#0F2922");
                        consignes.Item().PaddingTop(3).Text("• Présentez ce bon imprimé ou sur votre smartphone à la réception lors de votre arrivée.")
                            .FontSize(8).FontColor("#64706D");
                        consignes.Item().Text("• Une pièce d'identité en cours de validité sera demandée pour chaque occupant.")
                            .FontSize(8).FontColor("#64706D");
                        consignes.Item().Text("• Horaires : Arrivée dès 15h00 | Départ jusqu'à 12h00. Bagagerie disponible 24h/24.")
                            .FontSize(8).FontColor("#64706D");
                    });
                });

                page.Footer().Row(footer =>
                {
                    footer.RelativeItem().Text("Maison Zellige · Hôtel & Spa · Réservations en ligne et Back-office unifiés")
                        .FontSize(8).FontColor("#64706D");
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

    public byte[] GenererFacturePdf(Reservation reservation)
    {
        var nbNuits = Math.Max(1, (reservation.DateDepart - reservation.DateArrivee).Days);
        var numeroFacture = $"FAC-{DateTime.UtcNow:yyyy}-{reservation.Reference.ToString()[..8].ToUpperInvariant()}";

        var totalTtcPrestationsEtHebergement = reservation.MontantTotal;
        // TVA Hôtellerie Maroc = 10% incluse dans le montant TTC des nuitées & prestations
        var montantHt = Math.Round(totalTtcPrestationsEtHebergement / 1.10m, 2);
        var montantTva = totalTtcPrestationsEtHebergement - montantHt;
        // Taxe de séjour touristique indicative (25 DH / pers / nuit)
        var taxeSejour = 25m * Math.Max(1, reservation.NbPersonnes) * nbNuits;
        var totalGlobalFacture = totalTtcPrestationsEtHebergement + taxeSejour;
        var totalPaye = reservation.Paiements?.Sum(p => p.Montant) ?? 0m;
        var netAPayer = Math.Max(0m, totalGlobalFacture - totalPaye);

        var qrCodeBytes = GenererQrCodePng($"{numeroFacture}|{reservation.Reference}", 6);

        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(35);
                page.PageColor(Colors.White);
                page.DefaultTextStyle(x => x.FontSize(9.5f).FontColor("#1C2422"));

                page.Header().Column(header =>
                {
                    header.Item().Row(row =>
                    {
                        row.RelativeItem().Column(col =>
                        {
                            col.Item().Text("MAISON ZELLIGE · HÔTEL & SPA")
                                .FontSize(18).Bold().FontColor("#0F2922");
                            col.Item().Text("12 Avenue des Oliviers, 40000 Marrakech, Maroc")
                                .FontSize(8.5f).FontColor("#64706D");
                            col.Item().Text("RC : 148920 · ICE : 002948175000048 · IF : 51920412")
                                .FontSize(8).FontColor("#64706D");
                        });

                        row.ConstantItem(180).AlignRight().Column(col =>
                        {
                            col.Item().Text("FACTURE OFFICIELLE").FontSize(15).Bold().FontColor("#B58E47");
                            col.Item().Text($"N° {numeroFacture}").FontSize(10).Bold().FontColor("#0F2922");
                            col.Item().Text($"Émise le : {DateTime.Now:dd/MM/yyyy}").FontSize(8.5f).FontColor("#64706D");
                        });
                    });

                    header.Item().PaddingTop(8).LineHorizontal(2).LineColor("#D4AF6A");
                });

                page.Content().PaddingTop(16).Column(content =>
                {
                    content.Item().Row(row =>
                    {
                        row.RelativeItem().Background("#F6F4EF").Padding(12).Column(col =>
                        {
                            col.Item().Text("FACTURÉ À").FontSize(8).Bold().FontColor("#64706D");
                            col.Item().PaddingTop(3).Text($"{reservation.Client?.Prenom} {reservation.Client?.Nom}").FontSize(11).Bold().FontColor("#0F2922");
                            col.Item().Text($"E-mail : {reservation.Client?.Email}");
                            col.Item().Text($"Tél : {reservation.Client?.Telephone ?? "-"} · Pièce : {reservation.Client?.PieceIdentite ?? "-"}");
                        });

                        row.ConstantItem(14);

                        row.RelativeItem().Border(1).BorderColor("#E3DFD5").Padding(12).Column(col =>
                        {
                            col.Item().Text("RÉFÉRENCE SÉJOUR").FontSize(8).Bold().FontColor("#64706D");
                            col.Item().PaddingTop(3).Text($"Chambre N° {reservation.Chambre?.Numero} ({reservation.Chambre?.TypeChambre?.Libelle})").Bold();
                            col.Item().Text($"Du {reservation.DateArrivee:dd/MM/yyyy} au {reservation.DateDepart:dd/MM/yyyy} ({nbNuits} nuits)");
                            col.Item().Text($"Occupants : {reservation.NbPersonnes} · Réf. #{reservation.Reference.ToString()[..8].ToUpperInvariant()}");
                        });
                    });

                    // Tableau des lignes de facturation
                    content.Item().PaddingTop(18).Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn(4);
                            columns.RelativeColumn(1);
                            columns.RelativeColumn(1.4f);
                            columns.RelativeColumn(1.4f);
                        });

                        table.Header(header =>
                        {
                            header.Cell().Background("#0F2922").Padding(7).Text("Description").FontColor(Colors.White).Bold();
                            header.Cell().Background("#0F2922").Padding(7).AlignCenter().Text("Qté").FontColor(Colors.White).Bold();
                            header.Cell().Background("#0F2922").Padding(7).AlignRight().Text("P.U. TTC").FontColor(Colors.White).Bold();
                            header.Cell().Background("#0F2922").Padding(7).AlignRight().Text("Total TTC").FontColor(Colors.White).Bold();
                        });

                        var hebergement = reservation.MontantHebergement > 0
                            ? reservation.MontantHebergement
                            : reservation.MontantTotal - reservation.TotalPrestations() + reservation.MontantRemise;
                        var puNuit = Math.Round(hebergement / nbNuits, 2);

                        table.Cell().BorderBottom(1).BorderColor("#E3DFD5").Padding(7)
                            .Text($"Hébergement {reservation.Chambre?.TypeChambre?.Libelle} (Ch. {reservation.Chambre?.Numero})");
                        table.Cell().BorderBottom(1).BorderColor("#E3DFD5").Padding(7).AlignCenter().Text($"{nbNuits} nuit(s)");
                        table.Cell().BorderBottom(1).BorderColor("#E3DFD5").Padding(7).AlignRight().Text($"{puNuit:N2} DH");
                        table.Cell().BorderBottom(1).BorderColor("#E3DFD5").Padding(7).AlignRight().Text($"{hebergement:N2} DH").Bold();

                        if (reservation.MontantRemise > 0)
                        {
                            table.Cell().BorderBottom(1).BorderColor("#E3DFD5").Padding(7)
                                .Text($"Remise promotionnelle ({reservation.CodePromo?.Code ?? "CODE"})").FontColor("#256D4E");
                            table.Cell().BorderBottom(1).BorderColor("#E3DFD5").Padding(7).AlignCenter().Text("1");
                            table.Cell().BorderBottom(1).BorderColor("#E3DFD5").Padding(7).AlignRight().Text($"-{reservation.MontantRemise:N2} DH").FontColor("#256D4E");
                            table.Cell().BorderBottom(1).BorderColor("#E3DFD5").Padding(7).AlignRight().Text($"-{reservation.MontantRemise:N2} DH").FontColor("#256D4E").Bold();
                        }

                        foreach (var extra in reservation.Prestations)
                        {
                            table.Cell().BorderBottom(1).BorderColor("#E3DFD5").Padding(7).Text($"Prestation : {extra.LibelleSnapshot}");
                            table.Cell().BorderBottom(1).BorderColor("#E3DFD5").Padding(7).AlignCenter().Text(extra.Quantite.ToString());
                            table.Cell().BorderBottom(1).BorderColor("#E3DFD5").Padding(7).AlignRight().Text($"{extra.PrixUnitaire:N2} DH");
                            table.Cell().BorderBottom(1).BorderColor("#E3DFD5").Padding(7).AlignRight().Text($"{extra.SousTotal:N2} DH").Bold();
                        }

                        table.Cell().BorderBottom(1).BorderColor("#E3DFD5").Padding(7)
                            .Text($"Taxe de séjour touristique (25,00 DH × {reservation.NbPersonnes} pers. × {nbNuits} nuit(s))");
                        table.Cell().BorderBottom(1).BorderColor("#E3DFD5").Padding(7).AlignCenter().Text((reservation.NbPersonnes * nbNuits).ToString());
                        table.Cell().BorderBottom(1).BorderColor("#E3DFD5").Padding(7).AlignRight().Text("25,00 DH");
                        table.Cell().BorderBottom(1).BorderColor("#E3DFD5").Padding(7).AlignRight().Text($"{taxeSejour:N2} DH").Bold();
                    });

                    // Bloc TVA + Totaux + QR Code
                    content.Item().PaddingTop(18).Row(row =>
                    {
                        row.RelativeItem().Column(col =>
                        {
                            col.Item().Text("RÈGLEMENTS ENREGISTRÉS").FontSize(8.5f).Bold().FontColor("#0F2922");
                            if (reservation.Paiements != null && reservation.Paiements.Any())
                            {
                                foreach (var p in reservation.Paiements)
                                {
                                    col.Item().Text($"• {p.DatePaiement:dd/MM/yyyy} — {p.Mode} : {p.Montant:N2} DH").FontSize(8.5f).FontColor("#64706D");
                                }
                            }
                            else
                            {
                                col.Item().Text("Aucun règlement enregistré à ce jour.").FontSize(8.5f).FontColor("#64706D");
                            }

                            col.Item().PaddingTop(10).Width(64).Height(64).Image(qrCodeBytes);
                        });

                        row.ConstantItem(250).Background("#F6F4EF").Padding(12).Column(bilan =>
                        {
                            bilan.Item().Row(r =>
                            {
                                r.RelativeItem().Text("Total HT (Héb. & Extras) :");
                                r.ConstantItem(95).AlignRight().Text($"{montantHt:N2} DH");
                            });
                            bilan.Item().Row(r =>
                            {
                                r.RelativeItem().Text("TVA Hôtellerie (10%) :");
                                r.ConstantItem(95).AlignRight().Text($"{montantTva:N2} DH");
                            });
                            bilan.Item().Row(r =>
                            {
                                r.RelativeItem().Text("Taxe de séjour :");
                                r.ConstantItem(95).AlignRight().Text($"{taxeSejour:N2} DH");
                            });
                            bilan.Item().PaddingTop(4).BorderTop(1).BorderColor("#D4AF6A").Row(r =>
                            {
                                r.RelativeItem().Text("TOTAL FACTURE TTC :").Bold().FontColor("#0F2922");
                                r.ConstantItem(95).AlignRight().Text($"{totalGlobalFacture:N2} DH").Bold().FontColor("#0F2922");
                            });
                            bilan.Item().PaddingTop(3).Row(r =>
                            {
                                r.RelativeItem().Text("Déjà payé :");
                                r.ConstantItem(95).AlignRight().Text($"-{totalPaye:N2} DH").FontColor("#256D4E").Bold();
                            });
                            bilan.Item().PaddingTop(4).BorderTop(1.5f).BorderColor("#0F2922").Row(r =>
                            {
                                r.RelativeItem().Text("NET À PAYER :").FontSize(11).Bold().FontColor("#0F2922");
                                r.ConstantItem(95).AlignRight().Text($"{netAPayer:N2} DH").FontSize(11).Bold().FontColor("#B58E47");
                            });
                        });
                    });
                });

                page.Footer().Row(footer =>
                {
                    footer.RelativeItem().Text("Maison Zellige · Hôtel & Spa — Facture acquittée / à régler selon mentions ci-dessus.")
                        .FontSize(8).FontColor("#64706D");
                    footer.ConstantItem(100).AlignRight().Text(x =>
                    {
                        x.Span("Page ");
                        x.CurrentPageNumber();
                        x.Span(" / ");
                        x.TotalPages();
                    });
                });
            });
        });

        return document.GeneratePdf();
    }
}
