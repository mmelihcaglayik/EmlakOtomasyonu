using EmlakOtomasyonu.Entities;
using EmlakOtomasyonu.Services;
using Microsoft.EntityFrameworkCore;

namespace EmlakOtomasyonu.DataAccess
{
    /// <summary>
    /// Uygulamanın SQLite veritabanı bağlamı (EF Core DbContext).
    /// </summary>
    public class EmlakDbContext : DbContext
    {
        public DbSet<Customer> Customers { get; set; } = null!;
        public DbSet<Property> Properties { get; set; } = null!;
        public DbSet<Appointment> Appointments { get; set; } = null!;

        public EmlakDbContext()
        {
        }

        public EmlakDbContext(DbContextOptions<EmlakDbContext> options)
            : base(options)
        {
        }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
                optionsBuilder.UseSqlite(AppConfig.GetConnectionString());
            }
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Customer>(entity =>
            {
                entity.HasKey(c => c.Id);
                entity.Property(c => c.FullName).IsRequired().HasMaxLength(150);
                entity.Property(c => c.Phone).IsRequired().HasMaxLength(30);
                entity.Property(c => c.Email).HasMaxLength(150);
                entity.Property(c => c.Notes).HasMaxLength(1000);
            });

            modelBuilder.Entity<Property>(entity =>
            {
                entity.HasKey(p => p.Id);
                entity.Property(p => p.Title).IsRequired().HasMaxLength(200);
                entity.Property(p => p.Price).HasColumnType("decimal(18,2)");
                entity.Property(p => p.RoomCount).HasMaxLength(30);
                entity.Property(p => p.City).IsRequired().HasMaxLength(80);
                entity.Property(p => p.District).IsRequired().HasMaxLength(80);
                entity.Property(p => p.Address).HasMaxLength(400);
                entity.Property(p => p.Description).HasMaxLength(2000);

                // Customer -> Properties (1-N)
                entity.HasOne(p => p.Owner)
                      .WithMany(c => c.Properties)
                      .HasForeignKey(p => p.OwnerId)
                      .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<Appointment>(entity =>
            {
                entity.HasKey(a => a.Id);
                entity.Property(a => a.Notes).HasMaxLength(1000);

                // Property -> Appointments (1-N)
                entity.HasOne(a => a.Property)
                      .WithMany()
                      .HasForeignKey(a => a.PropertyId)
                      .OnDelete(DeleteBehavior.Restrict);

                // Customer -> Appointments (1-N)
                entity.HasOne(a => a.Customer)
                      .WithMany()
                      .HasForeignKey(a => a.CustomerId)
                      .OnDelete(DeleteBehavior.Restrict);
            });
        }
    }
}
