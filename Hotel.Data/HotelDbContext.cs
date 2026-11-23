using Hotel.Core;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Hotel.Data;

public class HotelDbContext : IdentityDbContext<AppUser>
{
    public HotelDbContext(DbContextOptions<HotelDbContext> options) : base(options)
    {
    }

    public DbSet<Client> Clients => Set<Client>();
    public DbSet<TypeChambre> TypesChambres => Set<TypeChambre>();
    public DbSet<ImageChambre> ImagesChambres => Set<ImageChambre>();
    public DbSet<Tarif> Tarifs => Set<Tarif>();
    public DbSet<Chambre> Chambres => Set<Chambre>();
    public DbSet<Reservation> Reservations => Set<Reservation>();
    public DbSet<Paiement> Paiements => Set<Paiement>();
    public DbSet<Alerte> Alertes => Set<Alerte>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // RG9 – Unicité : le numéro de chambre et l’e-mail du client sont uniques.
        builder.Entity<Client>(entity =>
        {
            entity.HasIndex(c => c.Email).IsUnique();
            entity.HasOne(c => c.User)
                  .WithOne(u => u.Client)
                  .HasForeignKey<Client>(c => c.UserId)
                  .OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<Chambre>(entity =>
        {
            entity.HasIndex(c => c.Numero).IsUnique();
            entity.HasOne(c => c.TypeChambre)
                  .WithMany(t => t.Chambres)
                  .HasForeignKey(c => c.TypeChambreId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Reservation>(entity =>
        {
            entity.HasIndex(r => r.Reference).IsUnique();
            entity.HasIndex(r => new { r.DateArrivee, r.DateDepart });
            entity.Property(r => r.MontantTotal).HasPrecision(18, 2);

            entity.HasOne(r => r.Client)
                  .WithMany(c => c.Reservations)
                  .HasForeignKey(r => r.ClientId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(r => r.Chambre)
                  .WithMany(c => c.Reservations)
                  .HasForeignKey(r => r.ChambreId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Tarif>(entity =>
        {
            entity.Property(t => t.PrixNuit).HasPrecision(18, 2);
            entity.HasOne(t => t.TypeChambre)
                  .WithMany(tc => tc.Tarifs)
                  .HasForeignKey(t => t.TypeChambreId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<ImageChambre>(entity =>
        {
            entity.HasOne(i => i.TypeChambre)
                  .WithMany(tc => tc.Images)
                  .HasForeignKey(i => i.TypeChambreId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Paiement>(entity =>
        {
            entity.Property(p => p.Montant).HasPrecision(18, 2);
            entity.HasOne(p => p.Reservation)
                  .WithMany(r => r.Paiements)
                  .HasForeignKey(p => p.ReservationId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Alerte>(entity =>
        {
            entity.HasOne(a => a.Reservation)
                  .WithMany()
                  .HasForeignKey(a => a.ReservationId)
                  .OnDelete(DeleteBehavior.SetNull);
        });
    }
}
