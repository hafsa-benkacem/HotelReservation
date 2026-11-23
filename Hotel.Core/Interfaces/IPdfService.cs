using Hotel.Core;

namespace Hotel.Core.Interfaces;

public interface IPdfService
{
    /// <summary>
    /// Génère un QR Code sous forme d'image PNG en octets (RG6 / BO-10).
    /// </summary>
    byte[] GenererQrCodePng(string donnees, int pixelsParModule = 10);

    /// <summary>
    /// Génère le bon de réservation au format PDF incluant le QR Code (BO-10 / FO-05).
    /// </summary>
    byte[] GenererBonReservationPdf(Reservation reservation);
}
