using Hotel.Core.DTOs;

namespace Hotel.Core.Interfaces;

public interface IReservationService
{
    Task<IEnumerable<ChambreDisponibleDto>> RechercherDisponibilitesAsync(
        DateTime arrivee,
        DateTime depart,
        int? typeChambreId = null,
        int? nbPersonnes = null);

    Task<decimal> CalculerMontantTotalAsync(int typeChambreId, DateTime arrivee, DateTime depart);

    Task<CodePromoValidationDto> ValiderCodePromoAsync(string code, decimal montantBase);

    Task<ReservationResultDto> CreerReservationAsync(ReservationRequestDto request);

    Task<bool> AnnulerReservationAsync(int reservationId, string? raison = null);

    Task<(bool Succes, string Message)> CheckInAsync(int reservationId);

    Task<(bool Succes, string Message)> CheckOutAsync(int reservationId);

    Task<(bool Succes, string Message)> AjouterPrestationAsync(int reservationId, int prestationId, int quantite = 1);

    Task<bool> VerifierDisponibiliteChambreAsync(
        int chambreId,
        DateTime arrivee,
        DateTime depart,
        int? exclureReservationId = null);

    Task<Reservation?> ObtenirParReferenceAsync(Guid reference);

    Task<Reservation?> ObtenirParIdAsync(int id);

    Task<IEnumerable<Reservation>> ObtenirReservationsClientAsync(int clientId);
}
