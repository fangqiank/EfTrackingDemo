using EfTrackingDemo.Models;
using Microsoft.EntityFrameworkCore;

namespace EfTrackingDemo.Data
{
    public class AppDbContext(DbContextOptions<AppDbContext> options): DbContext(options)
    {
        public DbSet<Customer> Customers => Set<Customer>();
    }
}
