using Microsoft.EntityFrameworkCore;
using IncrementalGame.Net.Models;
using System;
using System.IO;

namespace IncrementalGame.Net.Data
{
    public class AppDbContext : DbContext
    {
        public DbSet<Business> Businesses { get; set; }
        public DbSet<Upgrade> Upgrades { get; set; }
        public DbSet<Achievement> Achievements { get; set; }
        public DbSet<PassiveBuff> PassiveBuffs { get; set; }
        public DbSet<PrestigeUpgrade> PrestigeUpgrades { get; set; }
        public DbSet<GameState> GameStates { get; set; }
        public DbSet<RevenueBreakdown> RevenueBreakdowns { get; set; }
        public DbSet<AchievementStatus> AchievementStatuses { get; set; }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            // The DB is assumed to be in the same directory as the executable
            string dbPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "incremental_game.db");
            optionsBuilder.UseSqlite($"Data Source={dbPath}");
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            
            // Any specific constraints (e.g., Default values if not handled by attributes)
            modelBuilder.Entity<Business>()
                .Property(b => b.Owned)
                .HasDefaultValue(0);

            modelBuilder.Entity<Upgrade>()
                .Property(u => u.IsPurchased)
                .HasDefaultValue(0);

            modelBuilder.Entity<PassiveBuff>()
                .Property(p => p.BonusMultiplier) // Changed from BonusPercent to BonusMultiplier
                .HasDefaultValue(2);

            modelBuilder.Entity<PrestigeUpgrade>()
                .Property(p => p.EffectMultiplier)
                .HasDefaultValue(2);

            modelBuilder.Entity<GameState>()
                .Property(g => g.Money)
                .HasDefaultValue(0);

            modelBuilder.Entity<GameState>()
                .Property(g => g.TotalEarnings)
                .HasDefaultValue(0);

            modelBuilder.Entity<RevenueBreakdown>()
                .HasNoKey()
                .ToView("v_Revenue_Breakdown");

            modelBuilder.Entity<AchievementStatus>()
                .HasNoKey()
                .ToView("v_Achievement_Tracker");
        }
    }
}
