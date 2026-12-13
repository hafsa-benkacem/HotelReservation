using Hotel.Core;

namespace Hotel.Core.Interfaces;

public interface IPdfService
{
    byte[] GenererQrCodePng(string donnees, int pixelsParModule = 10);

    byte[] GenererBonReservationPdf(Reservation reservation);

    byte[] GenererFacturePdf(Reservation reservation);
}
