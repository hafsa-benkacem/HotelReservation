namespace Hotel.Core.Interfaces;

public interface IChambreService
{
    Task<IEnumerable<Chambre>> ObtenirToutesAsync();
    Task<Chambre?> ObtenirParIdAsync(int id);
    Task<IEnumerable<TypeChambre>> ObtenirTousTypesAsync();
    Task<TypeChambre?> ObtenirTypeParIdAsync(int id);
    Task<bool> ChangerStatutAsync(int chambreId, StatutChambre nouveauStatut);
    Task<bool> ChangerPropreteAsync(int chambreId, StatutProprete nouvelleProprete);
}
