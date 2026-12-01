using CloudSpend.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace CloudSpend.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Expense> Expenses => Set<Expense>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Expense>().Property(x => x.Amount).HasPrecision(12, 2);
    }
}
