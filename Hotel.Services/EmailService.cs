using System.Text;
using System.Text.Json;
using Hotel.Core;
using Hotel.Core.DTOs;
using Hotel.Core.Interfaces;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using MimeKit;

namespace Hotel.Services;

public class EmailService : IEmailService
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<EmailService> _logger;

    private static readonly string SharedAppFolder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "MaisonZellige");

    private static readonly string LegacyAppFolder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "GrandHotelPrestige");

    private static readonly string SharedSmtpConfigPath = Path.Combine(SharedAppFolder, "smtp-settings.json");
    private static readonly string LegacySmtpConfigPath = Path.Combine(LegacyAppFolder, "smtp-settings.json");
    private static readonly string SharedEmailArchiveFolder = Path.Combine(SharedAppFolder, "EmailsEnvoyes");

    public EmailService(IConfiguration configuration, ILogger<EmailService> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public string ObtenirDossierArchivesEmails()
    {
        Directory.CreateDirectory(SharedEmailArchiveFolder);
        return SharedEmailArchiveFolder;
    }

    public SmtpSettingsDto ObtenirParametresSmtp()
    {
        try
        {
            var pathToRead = File.Exists(SharedSmtpConfigPath)
                ? SharedSmtpConfigPath
                : (File.Exists(LegacySmtpConfigPath) ? LegacySmtpConfigPath : null);

            if (pathToRead != null)
            {
                var json = File.ReadAllText(pathToRead);
                var saved = JsonSerializer.Deserialize<SmtpSettingsDto>(json);
                if (saved != null)
                {
                    if (string.IsNullOrWhiteSpace(saved.Expediteur))
                        saved.Expediteur = "contact@maison-zellige.com";
                    if (string.IsNullOrWhiteSpace(saved.NomExpediteur))
                        saved.NomExpediteur = "Maison Zellige · Hôtel & Spa";
                    if (saved.Port <= 0)
                        saved.Port = 587;

                    // Migration transparente depuis l'ancien dossier si besoin
                    if (pathToRead == LegacySmtpConfigPath && !File.Exists(SharedSmtpConfigPath))
                    {
                        SauvegarderParametresSmtp(saved);
                    }
                    return saved;
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Impossible de lire la configuration SMTP partagée.");
        }

        return new SmtpSettingsDto
        {
            Host = _configuration["Smtp:Host"] ?? string.Empty,
            Port = int.TryParse(_configuration["Smtp:Port"], out var p) && p > 0 ? p : 587,
            Expediteur = string.IsNullOrWhiteSpace(_configuration["Smtp:Expediteur"]) ? "contact@maison-zellige.com" : _configuration["Smtp:Expediteur"]!,
            NomExpediteur = string.IsNullOrWhiteSpace(_configuration["Smtp:NomExpediteur"]) ? "Maison Zellige · Hôtel & Spa" : _configuration["Smtp:NomExpediteur"]!,
            Username = _configuration["Smtp:Username"] ?? string.Empty,
            Password = _configuration["Smtp:Password"] ?? string.Empty
        };
    }

    public void SauvegarderParametresSmtp(SmtpSettingsDto settings)
    {
        Directory.CreateDirectory(SharedAppFolder);
        settings.Host = settings.Host?.Trim() ?? string.Empty;
        settings.Expediteur = string.IsNullOrWhiteSpace(settings.Expediteur) ? "contact@maison-zellige.com" : settings.Expediteur.Trim();
        settings.NomExpediteur = string.IsNullOrWhiteSpace(settings.NomExpediteur) ? "Maison Zellige · Hôtel & Spa" : settings.NomExpediteur.Trim();
        settings.Username = settings.Username?.Trim() ?? string.Empty;

        // Gmail App Password : Google l'affiche parfois par blocs de 4 caractères avec des espaces
        if (!string.IsNullOrWhiteSpace(settings.Password) &&
            settings.Host.Contains("gmail", StringComparison.OrdinalIgnoreCase))
        {
            var compact = settings.Password.Replace(" ", "");
            if (compact.Length == 16)
            {
                settings.Password = compact;
            }
        }

        var json = JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(SharedSmtpConfigPath, json);
        _logger.LogInformation("Configuration SMTP sauvegardée dans {Path} (Host={Host}, Port={Port})",
            SharedSmtpConfigPath, settings.Host, settings.Port);
    }

    public async Task<EmailSendResult> EnvoyerEmailAsync(string destinataire, string sujet, string contenuHtml, byte[]? pieceJointe = null, string? nomPieceJointe = null)
    {
        if (string.IsNullOrWhiteSpace(destinataire))
        {
            return new EmailSendResult
            {
                Succes = false,
                Message = "Adresse e-mail du destinataire manquante."
            };
        }

        string? fichierEml = null;
        try
        {
            var smtp = ObtenirParametresSmtp();
            var expediteur = string.IsNullOrWhiteSpace(smtp.Expediteur) ? "contact@maison-zellige.com" : smtp.Expediteur.Trim();
            var nomExpediteur = string.IsNullOrWhiteSpace(smtp.NomExpediteur) ? "Maison Zellige · Hôtel & Spa" : smtp.NomExpediteur.Trim();

            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(nomExpediteur, expediteur));
            message.To.Add(MailboxAddress.Parse(destinataire.Trim()));
            message.Subject = sujet;

            var builder = new BodyBuilder
            {
                HtmlBody = contenuHtml
            };

            if (pieceJointe != null && !string.IsNullOrEmpty(nomPieceJointe))
            {
                builder.Attachments.Add(nomPieceJointe, pieceJointe, ContentType.Parse("application/pdf"));
            }

            message.Body = builder.ToMessageBody();

            // Archivage systématique en fichier .eml (accessible depuis Admin & Web)
            var dossierEmails = ObtenirDossierArchivesEmails();
            fichierEml = Path.Combine(dossierEmails, $"{DateTime.UtcNow:yyyyMMdd_HHmmss_fff}_{SanitizeFileName(destinataire.Trim())}.eml");
            await message.WriteToAsync(fichierEml);
            _logger.LogInformation("E-mail archivé localement : {Fichier}", fichierEml);

            // Si aucun serveur SMTP configuré -> mode archive/simulation transparent
            if (string.IsNullOrWhiteSpace(smtp.Host))
            {
                return new EmailSendResult
                {
                    Succes = true,
                    EstModeSimulation = true,
                    CheminArchiveEml = fichierEml,
                    Message = "E-mail archivé localement (.eml). Configurez un serveur SMTP dans l'onglet 'E-mails & SMTP' pour l'envoi réel."
                };
            }

            // Envoi SMTP réel via MailKit
            using var client = new SmtpClient();
            client.Timeout = 15000;
            var security = smtp.Port switch
            {
                465 => SecureSocketOptions.SslOnConnect,
                587 => SecureSocketOptions.StartTls,
                _ => SecureSocketOptions.Auto
            };

            await client.ConnectAsync(smtp.Host.Trim(), smtp.Port > 0 ? smtp.Port : 587, security);
            if (!string.IsNullOrWhiteSpace(smtp.Username) && !string.IsNullOrWhiteSpace(smtp.Password))
            {
                var password = smtp.Host.Contains("gmail", StringComparison.OrdinalIgnoreCase) &&
                               smtp.Password.Replace(" ", "").Length == 16
                    ? smtp.Password.Replace(" ", "")
                    : smtp.Password;

                await client.AuthenticateAsync(smtp.Username.Trim(), password);
            }
            await client.SendAsync(message);
            await client.DisconnectAsync(true);

            _logger.LogInformation("E-mail envoyé avec succès via SMTP ({Host}:{Port}) à {Destinataire}", smtp.Host, smtp.Port, destinataire);

            return new EmailSendResult
            {
                Succes = true,
                EstModeSimulation = false,
                CheminArchiveEml = fichierEml,
                Message = $"E-mail envoyé avec succès à {destinataire} via {smtp.Host}."
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Échec de l'envoi d'e-mail à {Destinataire}", destinataire);
            return new EmailSendResult
            {
                Succes = false,
                EstModeSimulation = false,
                CheminArchiveEml = fichierEml,
                Message = $"Échec de l'envoi SMTP : {ex.Message}",
                ErreurDetail = ex.Message
            };
        }
    }

    public async Task<EmailSendResult> EnvoyerConfirmationReservationAsync(Reservation reservation, byte[]? bonPdf = null)
    {
        var clientNom = reservation.Client != null ? $"{reservation.Client.Prenom} {reservation.Client.Nom}".Trim() : "Cher client";
        var clientEmail = reservation.Client?.Email;
        if (string.IsNullOrWhiteSpace(clientEmail))
        {
            return new EmailSendResult { Succes = false, Message = "Le client n'a pas d'adresse e-mail renseignée." };
        }

        var refCourte = reservation.Reference.ToString()[..8].ToUpperInvariant();
        var sujet = $"Maison Zellige · Confirmation de votre réservation #{refCourte}";

        var extrasRows = new StringBuilder();
        if (reservation.MontantRemise > 0)
        {
            extrasRows.Append($@"
                <tr>
                    <td style=""padding: 10px 15px; border-bottom: 1px solid #E3DFD5; color: #256D4E;""><strong>Remise Promo ({reservation.CodePromo?.Code ?? ""}) :</strong></td>
                    <td style=""padding: 10px 15px; border-bottom: 1px solid #E3DFD5; color: #256D4E; font-weight: bold;"">-{reservation.MontantRemise:N2} DH</td>
                </tr>");
        }
        if (reservation.Prestations != null && reservation.Prestations.Count > 0)
        {
            foreach (var p in reservation.Prestations)
            {
                extrasRows.Append($@"
                <tr>
                    <td style=""padding: 10px 15px; border-bottom: 1px solid #E3DFD5;""><strong>Extra ({p.LibelleSnapshot} ×{p.Quantite}) :</strong></td>
                    <td style=""padding: 10px 15px; border-bottom: 1px solid #E3DFD5;"">{p.SousTotal:N2} DH</td>
                </tr>");
            }
        }

        var bodyHtml = BuildEmailShell(
            "Confirmation de votre séjour",
            $@"
                <p>Bonjour <strong>{clientNom}</strong>,</p>
                <p>Nous avons le plaisir de vous confirmer la prise en compte de votre réservation à <strong>Maison Zellige · Hôtel &amp; Spa</strong>.</p>
                
                <table style=""width: 100%; border-collapse: collapse; margin: 20px 0; background-color: white; border-radius: 6px; overflow: hidden; border: 1px solid #E3DFD5;"">
                    <tr style=""background-color: #183D33; color: white;"">
                        <th colspan=""2"" style=""padding: 10px 15px; text-align: left;"">Détails de votre Réservation</th>
                    </tr>
                    <tr>
                        <td style=""padding: 10px 15px; border-bottom: 1px solid #E3DFD5;""><strong>Référence :</strong></td>
                        <td style=""padding: 10px 15px; border-bottom: 1px solid #E3DFD5; font-family: monospace;"">#{refCourte} ({reservation.Reference})</td>
                    </tr>
                    <tr>
                        <td style=""padding: 10px 15px; border-bottom: 1px solid #E3DFD5;""><strong>Chambre :</strong></td>
                        <td style=""padding: 10px 15px; border-bottom: 1px solid #E3DFD5;"">N° {reservation.Chambre?.Numero ?? "-"} - {reservation.Chambre?.TypeChambre?.Libelle ?? "Suite"}</td>
                    </tr>
                    <tr>
                        <td style=""padding: 10px 15px; border-bottom: 1px solid #E3DFD5;""><strong>Arrivée (Check-in) :</strong></td>
                        <td style=""padding: 10px 15px; border-bottom: 1px solid #E3DFD5;"">{reservation.DateArrivee:dddd dd MMMM yyyy} (à partir de 15h00)</td>
                    </tr>
                    <tr>
                        <td style=""padding: 10px 15px; border-bottom: 1px solid #E3DFD5;""><strong>Départ (Check-out) :</strong></td>
                        <td style=""padding: 10px 15px; border-bottom: 1px solid #E3DFD5;"">{reservation.DateDepart:dddd dd MMMM yyyy} (jusqu'à 12h00)</td>
                    </tr>
                    {extrasRows}
                    <tr>
                        <td style=""padding: 10px 15px; border-bottom: 1px solid #E3DFD5;""><strong>Montant Total TTC :</strong></td>
                        <td style=""padding: 10px 15px; border-bottom: 1px solid #E3DFD5; font-weight: bold; color: #0F2922;"">{reservation.MontantTotal:N2} DH</td>
                    </tr>
                </table>

                <p>Vous trouverez en pièce jointe votre <strong>Bon de réservation officiel</strong> muni d'un <strong>QR Code sécurisé</strong> à présenter à la réception.</p>");

        var nomPieceJointe = bonPdf != null ? $"Bon_Reservation_{refCourte}.pdf" : null;
        return await EnvoyerEmailAsync(clientEmail, sujet, bodyHtml, bonPdf, nomPieceJointe);
    }

    public async Task<EmailSendResult> EnvoyerConfirmationPaiementAsync(Reservation reservation, Paiement paiement, byte[]? bonPdf = null)
    {
        var clientNom = reservation.Client != null ? $"{reservation.Client.Prenom} {reservation.Client.Nom}".Trim() : "Cher client";
        var clientEmail = reservation.Client?.Email;
        if (string.IsNullOrWhiteSpace(clientEmail))
        {
            return new EmailSendResult { Succes = false, Message = "Le client n'a pas d'adresse e-mail renseignée." };
        }

        var refCourte = reservation.Reference.ToString()[..8].ToUpperInvariant();
        var totalPaye = reservation.TotalPaye();
        var reste = reservation.ResteAPayer();
        var sujet = $"Maison Zellige · Reçu de paiement #{refCourte}";

        var bodyHtml = BuildEmailShell(
            "Reçu Officiel de Paiement",
            $@"
                <p>Bonjour <strong>{clientNom}</strong>,</p>
                <p>Nous accusons réception de votre paiement. Voici le récapitulatif de votre transaction :</p>

                <table style=""width: 100%; border-collapse: collapse; margin: 20px 0; background-color: white; border-radius: 6px; overflow: hidden; border: 1px solid #E3DFD5;"">
                    <tr style=""background-color: #256D4E; color: white;"">
                        <th colspan=""2"" style=""padding: 10px 15px; text-align: left;"">Détails du Paiement</th>
                    </tr>
                    <tr>
                        <td style=""padding: 10px 15px; border-bottom: 1px solid #E3DFD5;""><strong>Réservation :</strong></td>
                        <td style=""padding: 10px 15px; border-bottom: 1px solid #E3DFD5; font-family: monospace;"">#{refCourte} (Chambre N° {reservation.Chambre?.Numero ?? "-"})</td>
                    </tr>
                    <tr>
                        <td style=""padding: 10px 15px; border-bottom: 1px solid #E3DFD5;""><strong>Montant réglé :</strong></td>
                        <td style=""padding: 10px 15px; border-bottom: 1px solid #E3DFD5; font-weight: bold; color: #256D4E;"">{paiement.Montant:N2} DH ({paiement.Mode})</td>
                    </tr>
                    <tr>
                        <td style=""padding: 10px 15px; border-bottom: 1px solid #E3DFD5;""><strong>Total réglé à ce jour :</strong></td>
                        <td style=""padding: 10px 15px; border-bottom: 1px solid #E3DFD5;"">{totalPaye:N2} DH / {reservation.MontantTotal:N2} DH</td>
                    </tr>
                    <tr>
                        <td style=""padding: 10px 15px; border-bottom: 1px solid #E3DFD5;""><strong>Reste à payer :</strong></td>
                        <td style=""padding: 10px 15px; border-bottom: 1px solid #E3DFD5; font-weight: bold; color: #0F2922;"">{reste:N2} DH</td>
                    </tr>
                </table>");

        var nomPieceJointe = bonPdf != null ? $"Bon_Reservation_{refCourte}.pdf" : null;
        return await EnvoyerEmailAsync(clientEmail, sujet, bodyHtml, bonPdf, nomPieceJointe);
    }

    public async Task<EmailSendResult> EnvoyerBienvenueClientAsync(Client client)
    {
        if (string.IsNullOrWhiteSpace(client.Email))
            return new EmailSendResult { Succes = false, Message = "E-mail client manquant." };

        var sujet = "Maison Zellige · Bienvenue dans votre Espace Privilège";
        var bodyHtml = BuildEmailShell(
            "Bienvenue à Maison Zellige",
            $@"
                <p>Bonjour <strong>{client.Prenom} {client.Nom}</strong>,</p>
                <p>Votre compte client <strong>Maison Zellige · Hôtel &amp; Spa</strong> est désormais actif.</p>
                <p>Vous pouvez dès à présent réserver nos chambres et suites en direct, personnaliser votre séjour avec nos prestations Spa &amp; Gastronomie, télécharger vos bons QR Code et factures officielles, et suivre toutes vos réservations depuis votre tableau de bord.</p>
                <div style=""background: #F8F1E1; border: 1px solid #D4AF6A; border-radius: 6px; padding: 14px; margin: 18px 0;"">
                    <strong style=""color: #0F2922;"">Offre de Bienvenue :</strong> utilisez le code <strong style=""font-family: monospace; color: #B58E47;"">BIENVENUE200</strong> (-200 DH) ou <strong style=""font-family: monospace; color: #B58E47;"">ZELLIGE15</strong> (-15%) lors de votre prochaine réservation !
                </div>");

        return await EnvoyerEmailAsync(client.Email, sujet, bodyHtml);
    }

    public async Task<EmailSendResult> EnvoyerMerciEtAvisAsync(Reservation reservation)
    {
        var clientEmail = reservation.Client?.Email;
        if (string.IsNullOrWhiteSpace(clientEmail))
            return new EmailSendResult { Succes = false, Message = "E-mail client manquant." };

        var refCourte = reservation.Reference.ToString()[..8].ToUpperInvariant();
        var sujet = $"Maison Zellige · Merci pour votre séjour #{refCourte}";
        var bodyHtml = BuildEmailShell(
            "Au plaisir de vous revoir",
            $@"
                <p>Bonjour <strong>{reservation.Client?.Prenom} {reservation.Client?.Nom}</strong>,</p>
                <p>Toute l'équipe de <strong>Maison Zellige · Hôtel &amp; Spa</strong> vous remercie pour votre séjour en chambre <strong>N° {reservation.Chambre?.Numero ?? "-"}</strong>.</p>
                <p>Votre avis compte énormément pour nous : connectez-vous à votre <strong>Espace Client</strong> sur notre site web pour partager votre note et vos impressions sur votre séjour #{refCourte}.</p>
                <p>Votre facture officielle (avec TVA &amp; taxe de séjour) est également disponible en téléchargement depuis votre espace.</p>");

        return await EnvoyerEmailAsync(clientEmail, sujet, bodyHtml);
    }

    public async Task<EmailSendResult> EnvoyerAnnulationReservationAsync(Reservation reservation, string? raison = null)
    {
        var clientEmail = reservation.Client?.Email;
        if (string.IsNullOrWhiteSpace(clientEmail))
            return new EmailSendResult { Succes = false, Message = "E-mail client manquant." };

        var refCourte = reservation.Reference.ToString()[..8].ToUpperInvariant();
        var sujet = $"Maison Zellige · Annulation de la réservation #{refCourte}";
        var bodyHtml = BuildEmailShell(
            "Confirmation d'annulation",
            $@"
                <p>Bonjour <strong>{reservation.Client?.Prenom} {reservation.Client?.Nom}</strong>,</p>
                <p>Nous vous confirmons l'annulation de votre réservation <strong>#{refCourte}</strong> (Chambre N° {reservation.Chambre?.Numero ?? "-"}, du {reservation.DateArrivee:dd/MM/yyyy} au {reservation.DateDepart:dd/MM/yyyy}).</p>
                {(string.IsNullOrWhiteSpace(raison) ? "" : $@"<p style=""color:#64706D;"">Motif : {raison}</p>")}
                <p>Nous espérons avoir le plaisir de vous accueillir très prochainement à Maison Zellige.</p>");

        return await EnvoyerEmailAsync(clientEmail, sujet, bodyHtml);
    }

    private static string BuildEmailShell(string sousTitre, string innerHtml)
    {
        return $@"
        <div style=""font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif; max-width: 600px; margin: 0 auto; background-color: #F6F4EF; border: 1px solid #E3DFD5; border-radius: 8px; overflow: hidden;"">
            <div style=""background-color: #0F2922; color: white; padding: 25px; text-align: center; border-bottom: 3px solid #D4AF6A;"">
                <h1 style=""color: #D4AF6A; margin: 0; font-size: 24px; letter-spacing: 1px;"">MAISON ZELLIGE · HÔTEL &amp; SPA</h1>
                <p style=""margin: 5px 0 0 0; font-size: 14px; color: #DCE5E1;"">{sousTitre}</p>
            </div>
            <div style=""padding: 25px; color: #1C2422; line-height: 1.6;"">
                {innerHtml}
                <p style=""margin-top: 25px;"">Pour toute demande particulière, n'hésitez pas à nous contacter.</p>
                <p>Cordialement,<br><strong>La Réception de Maison Zellige</strong><br><span style=""color: #64706D; font-size: 12px;"">contact@maison-zellige.com</span></p>
            </div>
        </div>";
    }

    public string? GenererApercuHtmlDepuisEml(string cheminEml)
    {
        if (string.IsNullOrWhiteSpace(cheminEml) || !File.Exists(cheminEml))
            return null;

        var message = MimeMessage.Load(cheminEml);
        static string Enc(string? s) => System.Net.WebUtility.HtmlEncode(s ?? string.Empty);

        var subject = Enc(message.Subject ?? "(Sans objet)");
        var from = Enc(message.From.ToString());
        var to = Enc(message.To.ToString());
        var date = Enc(message.Date.ToLocalTime().ToString("dd/MM/yyyy HH:mm:ss"));
        var pieces = message.Attachments
            .OfType<MimePart>()
            .Select(a => Enc(a.FileName ?? "piece-jointe"))
            .ToList();

        var bodyContent = !string.IsNullOrWhiteSpace(message.HtmlBody)
            ? message.HtmlBody
            : $"<pre style=\"white-space:pre-wrap;font-family:inherit;\">{Enc(message.TextBody)}</pre>";

        var previewHtml = $@"<!DOCTYPE html>
<html lang=""fr"">
<head>
<meta charset=""utf-8"" />
<title>{subject}</title>
<style>
  body {{ margin:0; padding:24px; background:#F6F4EF; font-family:'Segoe UI',sans-serif; color:#1C2422; }}
  .meta {{ max-width:680px; margin:0 auto 16px auto; background:#FFFFFF; border:1px solid #E3DFD5; border-radius:10px; padding:16px 20px; font-size:13px; }}
  .meta h2 {{ margin:0 0 10px 0; color:#0F2922; font-size:17px; }}
  .meta-row {{ margin:4px 0; }}
  .meta-label {{ font-weight:600; color:#64706D; display:inline-block; min-width:110px; }}
  .mail-wrap {{ max-width:680px; margin:0 auto; }}
</style>
</head>
<body>
  <div class=""meta"">
    <h2>{subject}</h2>
    <div class=""meta-row""><span class=""meta-label"">De :</span> {from}</div>
    <div class=""meta-row""><span class=""meta-label"">À :</span> {to}</div>
    <div class=""meta-row""><span class=""meta-label"">Date :</span> {date}</div>
    {(pieces.Count > 0 ? $@"<div class=""meta-row""><span class=""meta-label"">Pièces jointes :</span> {string.Join(", ", pieces)}</div>" : "")}
  </div>
  <div class=""mail-wrap"">
    {bodyContent}
  </div>
</body>
</html>";

        var previewDir = Path.Combine(Path.GetTempPath(), "MaisonZellige_EmailPreviews");
        Directory.CreateDirectory(previewDir);
        var previewPath = Path.Combine(previewDir, Path.GetFileNameWithoutExtension(cheminEml) + ".html");
        File.WriteAllText(previewPath, previewHtml, Encoding.UTF8);
        return previewPath;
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
