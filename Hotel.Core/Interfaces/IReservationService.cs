using Hotel.Core.DTOs;

namespace Hotel.Core.Interfaces;

public interface IReservationService
{
    /// <summary>
    /// Recherche les chambres disponibles selon les dates et critères (RG1, RG3).
    /// </summary>
    Task<IEnumerable<ChambreDisponibleDto>> RechercherDisponibilitesAsync(
        DateTime arrivee,
        DateTime depart,
        int? typeChambreId = null,
        int? nbPersonnes = null);

    /// <summary>
    /// Calcule le montant total d'un séjour selon les tarifs nuit par nuit (RG4).
    /// </summary>
    Task<decimal> CalculerMontantTotalAsync(int typeChambreId, DateTime arrivee, DateTime depart);

    /// <summary>
    /// Enregistre une réservation de manière transactionnelle avec double-vérification anti-conflit (RG1, RG2, RG3, RG6).
    /// </summary>
    Task<ReservationResultDto> CreerReservationAsync(ReservationRequestDto request);

    /// <summary>
    /// Annule une réservation existante et libère la chambre (RG8).
    /// </summary>
    Task<bool> AnnulerReservationAsync(int reservationId, string? raison = null);

    /// <summary>
    /// Vérifie si une chambre précise est disponible sur un intervalle (RG1).
    /// </summary>
    Task<bool> VerifierDisponibiliteChambreAsync(
        int chambreId,
        DateTime arrivee,
        DateTime depart,
        int? exclureReservationId = null);

    /// <summary>
    /// Obtient une réservation par son GUID unique (pour le QR Code RG6).
    /// </summary>
    Task<Reservation?> ObtenirParReferenceAsync(Guid reference);

    /// <summary>
    /// Obtient une réservation par son Id.
    /// </summary>
    Task<Reservation?> ObtenirParIdAsync(int id);

    /// <summary>
    /// Récupère l'historique des réservations d'un client (FO-06, BO-03).
    /// </summary>
    Task<IEnumerable<Reservation>> ObtenirReservationsClientAsync(int clientId);
}
