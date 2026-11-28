using Hotel.Core;

namespace Hotel.Core.Interfaces;

public interface IEmailService
{
    Task EnvoyerEmailAsync(string destinataire, string sujet, string contenuHtml, byte[]? pieceJointe = null, string? nomPieceJointe = null);
    Task EnvoyerConfirmationReservationAsync(Reservation reservation, byte[]? bonPdf = null);
}
