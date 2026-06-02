using Microsoft.EntityFrameworkCore;

namespace EfTrackingBenchmark
{
    public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
    {
        public DbSet<Customer> Customers => Set<Customer>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Customer>(entity =>
            {
                entity.HasIndex(c => c.Name);
                entity.HasIndex(c => c.CreatedAt);
            });
        }
    }
}
