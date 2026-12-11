using InventoryMvcApp.Models;
using Microsoft.EntityFrameworkCore;

namespace InventoryMvcApp.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Category> Categories { get; set; }
    public DbSet<Equipment> Equipments { get; set; }
    public DbSet<Borrower> Borrowers { get; set; }
    public DbSet<BorrowRecord> BorrowRecords { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Equipment>(e =>
        {
            e.HasIndex(x => x.AssetTag).IsUnique();
            e.Property(x => x.UnitCost).HasColumnType("decimal(18,2)");
            e.HasOne(x => x.Category)
             .WithMany(c => c.Equipments)
             .HasForeignKey(x => x.CategoryId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<BorrowRecord>(r =>
        {
            r.HasOne(x => x.Borrower)
             .WithMany(b => b.BorrowRecords)
             .HasForeignKey(x => x.BorrowerId)
             .OnDelete(DeleteBehavior.Restrict);

            r.HasOne(x => x.Equipment)
             .WithMany(e => e.BorrowRecords)
             .HasForeignKey(x => x.EquipmentId)
             .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
