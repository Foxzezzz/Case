using Microsoft.EntityFrameworkCore;
using BudgetPlanner.Core.Models;

namespace BudgetPlanner.Data
{
    public class AppDbContext : DbContext
    {
        public DbSet<Purchase> Purchases { get; set; }
        public DbSet<BudgetLimit> BudgetLimits { get; set; }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            optionsBuilder.UseSqlite("Data Source=budget_planner.db");
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Purchase>().Property(p => p.Category).HasConversion<string>();
            modelBuilder.Entity<Purchase>().Property(p => p.Type).HasConversion<string>();
            modelBuilder.Entity<Purchase>().Property(p => p.Priority).HasConversion<string>();
            modelBuilder.Entity<Purchase>().Property(p => p.Status).HasConversion<string>();

            modelBuilder.Entity<BudgetLimit>().Property(b => b.Category).HasConversion<string>();
        }
    }
}