using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Media;
using Hotel.Core;

namespace Hotel.Admin.Models;

public enum ToastKind
{
    Success,
    Info,
    Warning,
    Error
}

public class ToastNotification
{
    public Guid Id { get; } = Guid.NewGuid();
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public ToastKind Kind { get; set; } = ToastKind.Success;

    public string IconKey => Kind switch
    {
        ToastKind.Success => "IconCheck",
        ToastKind.Warning => "IconAlertTriangle",
        ToastKind.Error => "IconX",
        _ => "IconInfo"
    };

    public Geometry? IconGeometry => Application.Current?.TryFindResource(IconKey) as Geometry;

    public string AccentHex => Kind switch
    {
        ToastKind.Success => "#256D4E",
        ToastKind.Warning => "#C68814",
        ToastKind.Error => "#B5372A",
        _ => "#3D6B5E"
    };
    public string BadgeBgHex => Kind switch
    {
        ToastKind.Success => "#E7F3ED",
        ToastKind.Warning => "#FDF4DE",
        ToastKind.Error => "#FCECEB",
        _ => "#EAF2EF"
    };
    public string? ActionLabel { get; set; }
    public Action? ActionCallback { get; set; }
    public bool HasAction => !string.IsNullOrWhiteSpace(ActionLabel) && ActionCallback != null;
}

public class StaffMemberItem
{
    public AppUser User { get; set; } = null!;
    public string Id => User.Id;
    public string Nom => User.Nom;
    public string Prenom => User.Prenom;
    public string NomComplet => $"{User.Prenom} {User.Nom}".Trim();
    public string Email => User.Email ?? string.Empty;
    public string Role { get; set; } = "Employe";
    public bool EstActif => User.EstActif;
    public string StatutLibelle => User.EstActif ? "Actif" : "Désactivé";
    public string RoleBadgeColor => Role == "Admin" ? "#D4AF6A" : "#3D6B5E";
}

public class ReservationListItem
{
    public Reservation Reservation { get; set; } = null!;
    public int Id => Reservation.Id;
    public Guid Reference => Reservation.Reference;
    public string ReferenceCourte => $"#{Reservation.Reference.ToString()[..8].ToUpperInvariant()}";
    public string ClientNomComplet => Reservation.Client != null ? $"{Reservation.Client.Prenom} {Reservation.Client.Nom}".Trim() : "Client";
    public string ClientEmail => Reservation.Client?.Email ?? string.Empty;
    public string ChambreNumero => Reservation.Chambre?.Numero ?? "-";
    public string TypeChambreLibelle => Reservation.Chambre?.TypeChambre?.Libelle ?? "-";
    public DateTime DateArrivee => Reservation.DateArrivee;
    public DateTime DateDepart => Reservation.DateDepart;
    public int NbPersonnes => Reservation.NbPersonnes;
    public decimal MontantTotal => Reservation.MontantTotal;
    public decimal TotalPaye => Reservation.TotalPaye();
    public decimal ResteAPayer => Reservation.ResteAPayer();
    public decimal TotalPrestations => Reservation.TotalPrestations();
    public decimal MontantRemise => Reservation.MontantRemise;
    public StatutReservation Statut => Reservation.Statut;
    public string StatutLibelle => Reservation.Statut switch
    {
        StatutReservation.Confirmee => "Confirmée",
        StatutReservation.EnSejour => "En séjour",
        StatutReservation.EnAttente => "En attente",
        StatutReservation.Annulee => "Annulée",
        StatutReservation.Terminee => "Terminée",
        _ => Reservation.Statut.ToString()
    };
    public string StatutBadgeBg => Reservation.Statut switch
    {
        StatutReservation.Confirmee => "#E7F3ED",
        StatutReservation.EnSejour => "#F8F1E1",
        StatutReservation.EnAttente => "#FDF4DE",
        StatutReservation.Annulee => "#FCECEB",
        StatutReservation.Terminee => "#EAF2EF",
        _ => "#F3F4F6"
    };
    public string StatutBadgeFg => Reservation.Statut switch
    {
        StatutReservation.Confirmee => "#256D4E",
        StatutReservation.EnSejour => "#B58E47",
        StatutReservation.EnAttente => "#C68814",
        StatutReservation.Annulee => "#B5372A",
        StatutReservation.Terminee => "#183D33",
        _ => "#4B5563"
    };
}

public class EmailArchiveItem
{
    public string FileName { get; set; } = string.Empty;
    public string FullPath { get; set; } = string.Empty;
    public DateTime DateCreation { get; set; }
    public string TailleKo { get; set; } = string.Empty;
}

public class TapeChartDayHeader
{
    public DateTime Date { get; set; }
    public string DayName { get; set; } = string.Empty;
    public string DayNumber { get; set; } = string.Empty;
    public bool EstAujourdhui { get; set; }
    public string HeaderBg => EstAujourdhui ? "#D4AF6A" : "#0F2922";
    public string HeaderFg => EstAujourdhui ? "#0A1D17" : "#FFFFFF";
}

public class TapeChartCell
{
    public DateTime Date { get; set; }
    public int? ReservationId { get; set; }
    public string Text { get; set; } = string.Empty;
    public string Tooltip { get; set; } = "Libre";
    public string BackgroundHex { get; set; } = "#FAF8F3";
    public string ForegroundHex { get; set; } = "#64706D";
    public string BorderHex { get; set; } = "#E3DFD5";
    public bool HasReservation => ReservationId.HasValue;
}

public class TapeChartRow
{
    public int ChambreId { get; set; }
    public string Numero { get; set; } = string.Empty;
    public string TypeLibelle { get; set; } = string.Empty;
    public string PropreteLibelle { get; set; } = string.Empty;
    public string PropreteBg { get; set; } = "#E7F3ED";
    public string PropreteFg { get; set; } = "#256D4E";
    public ObservableCollection<TapeChartCell> Cells { get; set; } = new();
}

public class DailyRevenueBar
{
    public string Label { get; set; } = string.Empty;
    public decimal Montant { get; set; }
    public double BarHeight { get; set; }
    public string MontantText => $"{Montant:N0}";
    public string Tooltip { get; set; } = string.Empty;
}
