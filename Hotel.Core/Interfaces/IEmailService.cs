using Hotel.Core;
using Hotel.Core.DTOs;

namespace Hotel.Core.Interfaces;

public interface IEmailService
{
    Task<EmailSendResult> EnvoyerEmailAsync(string destinataire, string sujet, string contenuHtml, byte[]? pieceJointe = null, string? nomPieceJointe = null);
    Task<EmailSendResult> EnvoyerConfirmationReservationAsync(Reservation reservation, byte[]? bonPdf = null);
    Task<EmailSendResult> EnvoyerConfirmationPaiementAsync(Reservation reservation, Paiement paiement, byte[]? bonPdf = null);
    Task<EmailSendResult> EnvoyerBienvenueClientAsync(Client client);
    Task<EmailSendResult> EnvoyerMerciEtAvisAsync(Reservation reservation);
    Task<EmailSendResult> EnvoyerAnnulationReservationAsync(Reservation reservation, string? raison = null);
    SmtpSettingsDto ObtenirParametresSmtp();
    void SauvegarderParametresSmtp(SmtpSettingsDto settings);
    string ObtenirDossierArchivesEmails();
    string? GenererApercuHtmlDepuisEml(string cheminEml);
}
