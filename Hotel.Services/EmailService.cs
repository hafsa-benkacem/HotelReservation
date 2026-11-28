using Hotel.Core;
using Hotel.Core.Interfaces;
using MailKit.Net.Smtp;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using MimeKit;

namespace Hotel.Services;

public class EmailService : IEmailService
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<EmailService> _logger;

    public EmailService(IConfiguration configuration, ILogger<EmailService> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public async Task EnvoyerEmailAsync(string destinataire, string sujet, string contenuHtml, byte[]? pieceJointe = null, string? nomPieceJointe = null)
    {
        try
        {
            var host = _configuration["Smtp:Host"] ?? "localhost";
            var port = int.TryParse(_configuration["Smtp:Port"], out var p) ? p : 25;
            var expediteur = _configuration["Smtp:Expediteur"] ?? "contact@hotel-prestige.com";
            var nomExpediteur = _configuration["Smtp:NomExpediteur"] ?? "Grand Hôtel Prestige";
            var utilisateur = _configuration["Smtp:Username"];
            var motDePasse = _configuration["Smtp:Password"];

            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(nomExpediteur, expediteur));
            message.To.Add(MailboxAddress.Parse(destinataire));
            message.Subject = sujet;

            var builder = new BodyBuilder
            {
                HtmlBody = contenuHtml
            };

            if (pieceJointe != null && !string.IsNullOrEmpty(nomPieceJointe))
            {
                builder.Attachments.Add(nomPieceJointe, pieceJointe);
            }

            message.Body = builder.ToMessageBody();

            // Sauvegarde de secours en fichier local (.eml) pour test / démo hors-ligne
            var dossierEmails = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "EmailsEnvoyes");
            Directory.CreateDirectory(dossierEmails);
            var fichierEml = Path.Combine(dossierEmails, $"{DateTime.UtcNow:yyyyMMdd_HHmmss}_{SanitizeFileName(destinataire)}.eml");
            await message.WriteToAsync(fichierEml);
            _logger.LogInformation("E-mail archivé localement pour démonstration : {Fichier}", fichierEml);

            // Tentative d'envoi SMTP réel si configuré
            if (!string.IsNullOrWhiteSpace(_configuration["Smtp:Host"]))
            {
                using var client = new SmtpClient();
                await client.ConnectAsync(host, port, MailKit.Security.SecureSocketOptions.Auto);
                if (!string.IsNullOrEmpty(utilisateur) && !string.IsNullOrEmpty(motDePasse))
                {
                    await client.AuthenticateAsync(utilisateur, motDePasse);
                }
                await client.SendAsync(message);
                await client.DisconnectAsync(true);
                _logger.LogInformation("E-mail envoyé avec succès via SMTP à {Destinataire}", destinataire);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning("Simulation d'envoi d'e-mail (SMTP non connecté ou hors ligne) : {Message}", ex.Message);
        }
    }

    public async Task EnvoyerConfirmationReservationAsync(Reservation reservation, byte[]? bonPdf = null)
    {
        var clientNom = reservation.Client != null ? $"{reservation.Client.Prenom} {reservation.Client.Nom}" : "Cher client";
        var clientEmail = reservation.Client?.Email;
        if (string.IsNullOrWhiteSpace(clientEmail)) return;

        var sujet = $"✦ Grand Hôtel Prestige - Confirmation de votre réservation #{reservation.Reference.ToString()[..8]}";

        var bodyHtml = $@"
        <div style=""font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif; max-width: 600px; margin: 0 auto; background-color: #F7F4EE; border: 1px solid #E2DDD3; border-radius: 8px; overflow: hidden;"">
            <div style=""background-color: #1B2A41; color: white; padding: 25px; text-align: center;"">
                <h1 style=""color: #C9A24D; margin: 0; font-size: 24px;"">✦ GRAND HÔTEL PRESTIGE ✦</h1>
                <p style=""margin: 5px 0 0 0; font-size: 14px; color: #E2DDD3;"">Confirmation de votre séjour</p>
            </div>
            <div style=""padding: 25px; color: #1F2933;"">
                <p>Bonjour <strong>{clientNom}</strong>,</p>
                <p>Nous avons le plaisir de vous confirmer la prise en compte de votre réservation au sein de notre établissement de prestige.</p>
                
                <table style=""width: 100%; border-collapse: collapse; margin: 20px 0; background-color: white; border-radius: 6px; overflow: hidden; border: 1px solid #E2DDD3;"">
                    <tr style=""background-color: #324A5F; color: white;"">
                        <th colspan=""2"" style=""padding: 10px 15px; text-align: left;"">Détails de votre Réservation</th>
                    </tr>
                    <tr>
                        <td style=""padding: 10px 15px; border-bottom: 1px solid #E2DDD3;""><strong>Référence :</strong></td>
                        <td style=""padding: 10px 15px; border-bottom: 1px solid #E2DDD3; font-family: monospace;"">{reservation.Reference}</td>
                    </tr>
                    <tr>
                        <td style=""padding: 10px 15px; border-bottom: 1px solid #E2DDD3;""><strong>Chambre :</strong></td>
                        <td style=""padding: 10px 15px; border-bottom: 1px solid #E2DDD3;"">N° {reservation.Chambre?.Numero} - {reservation.Chambre?.TypeChambre?.Libelle}</td>
                    </tr>
                    <tr>
                        <td style=""padding: 10px 15px; border-bottom: 1px solid #E2DDD3;""><strong>Arrivée (Check-in) :</strong></td>
                        <td style=""padding: 10px 15px; border-bottom: 1px solid #E2DDD3;"">{reservation.DateArrivee:dddd dd MMMM yyyy} (à partir de 15h00)</td>
                    </tr>
                    <tr>
                        <td style=""padding: 10px 15px; border-bottom: 1px solid #E2DDD3;""><strong>Départ (Check-out) :</strong></td>
                        <td style=""padding: 10px 15px; border-bottom: 1px solid #E2DDD3;"">{reservation.DateDepart:dddd dd MMMM yyyy} (jusqu'à 11h00)</td>
                    </tr>
                    <tr>
                        <td style=""padding: 10px 15px; border-bottom: 1px solid #E2DDD3;""><strong>Montant Total TTC :</strong></td>
                        <td style=""padding: 10px 15px; border-bottom: 1px solid #E2DDD3; font-weight: bold; color: #1B2A41;"">{reservation.MontantTotal:N2} €</td>
                    </tr>
                </table>

                <p>Vous trouverez en pièce jointe de ce courriel votre <strong>Bon de réservation officiel</strong> muni d'un <strong>QR Code sécurisé</strong> à présenter lors de votre arrivée à la réception.</p>

                <p style=""margin-top: 25px;"">Pour toute demande particulière, n'hésitez pas à nous contacter.</p>
                <p>Cordialement,<br><strong>La Réception du Grand Hôtel Prestige</strong><br><span style=""color: #6B7280; font-size: 12px;"">120 Avenue des Champs-Élysées, 75008 Paris · +33 1 40 00 00 00</span></p>
            </div>
        </div>";

        var nomPieceJointe = $"Bon_Reservation_{reservation.Reference.ToString()[..8]}.pdf";
        await EnvoyerEmailAsync(clientEmail, sujet, bodyHtml, bonPdf, nomPieceJointe);
    }

    private static string SanitizeFileName(string fileName)
    {
        foreach (var c in Path.GetInvalidFileNameChars())
        {
            fileName = fileName.Replace(c, '_');
        }
        return fileName;
    }
}
