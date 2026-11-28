using Hotel.Core;

namespace Hotel.Core.Interfaces;

public interface IAlerteService
{
    /// <summary>
    /// Analyse la base de données et génère les alertes automatiques (Arrivée proche, Départ proche, Paiement incomplet, Maintenance).
    /// </summary>
    Task GenererAlertesAutomatiquesAsync();

    /// <summary>
    /// Récupère toutes les alertes non lues triées par date décroissante.
    /// </summary>
    Task<List<Alerte>> ObtenirAlertesActivesAsync();

    /// <summary>
    /// Marque une alerte spécifique comme traitée/lue.
    /// </summary>
    Task MarquerCommeLueAsync(int alerteId);

    /// <summary>
    /// Marque toutes les alertes actives comme traitées/lues.
    /// </summary>
    Task MarquerToutesCommeLuesAsync();
}
