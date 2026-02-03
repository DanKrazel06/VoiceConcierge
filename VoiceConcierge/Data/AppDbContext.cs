using Microsoft.EntityFrameworkCore;
using VoiceConcierge.Records;

namespace VoiceConcierge.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options)
            : base(options)
        {
        }

        public DbSet<Client> Clients => Set<Client>();
        public DbSet<FAQ> FAQs => Set<FAQ>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Client>(entity =>
            {
                entity.HasKey(e => e.Id);

                entity.Property(e => e.Name)
                      .HasMaxLength(200);

                entity.Property(e => e.Email)
                      .HasMaxLength(255);

                entity.HasIndex(e => e.Email)
                      .IsUnique();
            });

            modelBuilder.Entity<FAQ>(entity =>
            {
                entity.HasKey(e => e.Id);

                entity.Property(e => e.Question)
                      .IsRequired()
                      .HasMaxLength(1000);

                entity.Property(e => e.Answer)
                      .HasMaxLength(2000);
            });
        }
    }
}
