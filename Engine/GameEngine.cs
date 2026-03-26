using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using System.IO;
using IncrementalGame.Net.Data;
using IncrementalGame.Net.Models;

namespace IncrementalGame.Net.Engine
{
    public class GameEngine
    {
        public Action<double> OnMoneyChanged { get; set; }
        public Action<Business> OnBusinessPurchased { get; set; }
        public Action<Upgrade> OnUpgradePurchased { get; set; }
        public Action<Achievement> OnAchievementUnlocked { get; set; }
        public Action<Business, double> OnRevenueProduced { get; set; }
        public Action OnGameWon { get; set; }

        private double _money; // This will be replaced by Money property
        private double _totalEarnings;
        private double _targetMoney = 1000000000000000.0;

        public List<BusinessLogic> Businesses { get; private set; } = new();
        public List<Upgrade> Upgrades { get; private set; } = new();
        public List<Achievement> Achievements { get; private set; } = new List<Achievement>();
        
        public double TestMultiplier { get; set; } = 1.0;

        public double Money => _money;
        public double TargetMoney => _targetMoney;

        public async Task InitGameAsync()
        {
            using var context = new AppDbContext();
            
            // Ensure Database is Created
            await context.Database.EnsureCreatedAsync();

            // Seed Businesses
            if (!await context.Businesses.AnyAsync())
            {
                Console.WriteLine("Database is missing businesses. Seeding businesses from CSV...");
                string bizCsvPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "businesses.csv");
                if (File.Exists(bizCsvPath))
                {
                    var bizLines = File.ReadAllLines(bizCsvPath).Skip(1);
                    var newBusinesses = bizLines.Where(l => !string.IsNullOrWhiteSpace(l)).Select(line => {
                        var cols = line.Split(',');
                        return new Business {
                            Name = cols[1],
                            BaseCost = double.Parse(cols[2], System.Globalization.CultureInfo.InvariantCulture),
                            BaseRevenue = double.Parse(cols[3], System.Globalization.CultureInfo.InvariantCulture),
                            GrowthRate = double.Parse(cols[4], System.Globalization.CultureInfo.InvariantCulture),
                            ProdSpeed = double.Parse(cols[5], System.Globalization.CultureInfo.InvariantCulture)
                        };
                    });
                    context.Businesses.AddRange(newBusinesses);
                    await context.SaveChangesAsync();
                }
            }

            // Seed Upgrades
            if (!await context.Upgrades.AnyAsync())
            {
                string upgCsvPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "upgrades.csv");
                if (File.Exists(upgCsvPath))
                {
                    var lines = File.ReadAllLines(upgCsvPath).Where(l => !string.IsNullOrWhiteSpace(l)).ToList();
                    if (lines.Count > 0 && !char.IsDigit(lines[0][0])) lines.RemoveAt(0);
                    var newUpgrades = lines.Select(line => {
                        var cols = line.Split(',');
                        int? bId = int.TryParse(cols[1], out int bIdCsv) && bIdCsv > 0 ? bIdCsv : null;
                        return new Upgrade { Name = cols[2], Effect = cols[5], Cost = double.Parse(cols[3], System.Globalization.CultureInfo.InvariantCulture), Multiplier = double.Parse(cols[4], System.Globalization.CultureInfo.InvariantCulture), Required = int.Parse(cols[6]), BusinessId = bId };
                    });
                    context.Upgrades.AddRange(newUpgrades);
                    await context.SaveChangesAsync();
                }
            }

            // Seed Achievements
            if (!await context.Achievements.AnyAsync())
            {
                string achCsvPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "achievements.csv");
                if (File.Exists(achCsvPath))
                {
                    var lines = File.ReadAllLines(achCsvPath).Where(l => !string.IsNullOrWhiteSpace(l)).ToList();
                    if (lines.Count > 0 && !char.IsDigit(lines[0][0])) lines.RemoveAt(0);
                    var newAchs = lines.Select(line => {
                        var cols = line.Split(',');
                        return new Achievement { Title = cols[2], BusinessId = int.TryParse(cols[1], out int bId) ? bId : null, RequirementCount = double.Parse(cols[3], System.Globalization.CultureInfo.InvariantCulture) };
                    });
                    context.Achievements.AddRange(newAchs);
                    await context.SaveChangesAsync();
                }
            }

            // Seed Passive Buffs
            if (!await context.PassiveBuffs.AnyAsync())
            {
                string buffCsvPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "passive_buffs.csv");
                if (File.Exists(buffCsvPath))
                {
                    var lines = File.ReadAllLines(buffCsvPath).Where(l => !string.IsNullOrWhiteSpace(l)).ToList();
                    if (lines.Count > 0 && !char.IsDigit(lines[0][0])) lines.RemoveAt(0);
                    var newBuffs = lines.Select(line => {
                        var cols = line.Split(',');
                        return new PassiveBuff { AchievementId = int.TryParse(cols[1], out int aId) ? aId : null, Description = cols[2], BonusMultiplier = double.Parse(cols[3], System.Globalization.CultureInfo.InvariantCulture) };
                    });
                    context.PassiveBuffs.AddRange(newBuffs);
                    await context.SaveChangesAsync();
                }
            }

            await CreateViewsAsync();
            await LoadDataFromDatabaseAsync();
        }

        private async Task CreateViewsAsync()
        {
            using var context = new AppDbContext();
            
            // Drop existing to ensure update
            await context.Database.ExecuteSqlRawAsync("DROP VIEW IF EXISTS v_Full_Economy;");
            await context.Database.ExecuteSqlRawAsync("DROP VIEW IF EXISTS v_Achievement_Tracker;");
            await context.Database.ExecuteSqlRawAsync("DROP VIEW IF EXISTS v_Revenue_Breakdown;");

            // v_Revenue_Breakdown - Detailed analysis per business
            // Includes Global Upgrades and Global Achievements
            string viewRevBreakdown = @"
                CREATE VIEW v_Revenue_Breakdown AS
                WITH GlobalUpgrades AS (
                    SELECT TOTAL(multiplier) as multi FROM upgrades WHERE business_id IS NULL AND is_purchased = 1
                ),
                GlobalAchievements AS (
                    SELECT TOTAL(pb.bonus_multiplier) as multi 
                    FROM passive_buffs pb 
                    JOIN achievements a ON pb.achievement_id = a.achievement_id 
                    WHERE a.business_id IS NULL AND a.is_unlocked = 1
                )
                SELECT 
                    b.id,
                    b.Name as BusinessName, 
                    b.owned as UnitsOwned,
                    b.Base_Revenue as BaseRevenue,
                    (SELECT TOTAL(u.multiplier) FROM upgrades u WHERE u.business_id = b.id AND u.is_purchased = 1) as UpgradeBonus,
                    (SELECT TOTAL(pb.bonus_multiplier) FROM passive_buffs pb JOIN achievements a ON pb.achievement_id = a.achievement_id WHERE a.business_id = b.id AND a.is_unlocked = 1) as AchievementBonus,
                    (SELECT multi FROM GlobalUpgrades) as GlobalUpgBonus,
                    (SELECT multi FROM GlobalAchievements) as GlobalAchBonus,
                    (b.Base_Revenue * b.owned * 
                     MAX(1, (SELECT TOTAL(u.multiplier) FROM upgrades u WHERE u.business_id = b.id AND u.is_purchased = 1)) * 
                     MAX(1, (SELECT TOTAL(pb.bonus_multiplier) FROM passive_buffs pb JOIN achievements a ON pb.achievement_id = a.achievement_id WHERE a.business_id = b.id AND a.is_unlocked = 1)) *
                     MAX(1, (SELECT multi FROM GlobalUpgrades)) *
                     MAX(1, (SELECT multi FROM GlobalAchievements))
                    ) as CycleRevenue
                FROM Businesses b;";

            // v_Achievement_Tracker
            string viewAchTracker = @"
                CREATE VIEW v_Achievement_Tracker AS
                SELECT 
                    a.title as Achievement, 
                    a.requirement_count as Required_Amount, 
                    b.Name as Target_Business
                FROM achievements a
                JOIN Businesses b ON a.business_id = b.id;";

            await context.Database.ExecuteSqlRawAsync(viewRevBreakdown);
            await context.Database.ExecuteSqlRawAsync(viewAchTracker);
        }

        public async Task<List<RevenueBreakdown>> GetRevenueBreakdownAsync()
        {
            using var context = new AppDbContext();
            return await context.RevenueBreakdowns.ToListAsync();
        }

        public async Task LoadDataFromDatabaseAsync()
        {
            using var context = new AppDbContext();

            var gameState = await context.GameStates.FirstOrDefaultAsync(g => g.Id == 1);
            if (gameState != null) { _money = gameState.Money; _totalEarnings = gameState.TotalEarnings; }
            else { _money = 10; _totalEarnings = 0; context.GameStates.Add(new GameState { Id = 1, Money = _money, TotalEarnings = _totalEarnings }); await context.SaveChangesAsync(); }

            var dbBusinesses = await context.Businesses.ToListAsync();
            Businesses = dbBusinesses.Select(b => new BusinessLogic(b)).ToList();
            Upgrades = await context.Upgrades.ToListAsync();
            Achievements = await context.Achievements.Include(a => a.PassiveBuffs).ToListAsync();
            
            OnMoneyChanged?.Invoke(_money);
        }

        public async Task SaveGameAsync()
        {
            using var context = new AppDbContext();
            var gameState = await context.GameStates.FirstOrDefaultAsync(g => g.Id == 1);
            if (gameState != null) { gameState.Money = _money; gameState.TotalEarnings = _totalEarnings; }

            foreach (var bLogic in Businesses) {
                var dbBusiness = await context.Businesses.FindAsync(bLogic.Model.Id);
                if (dbBusiness != null) dbBusiness.Owned = bLogic.Model.Owned;
            }

            foreach (var u in Upgrades) {
                var dbUpgrade = await context.Upgrades.FindAsync(u.Id);
                if (dbUpgrade != null) dbUpgrade.IsPurchased = u.IsPurchased;
            }

            foreach (var a in Achievements) {
                var dbAch = await context.Achievements.FindAsync(a.Id);
                if (dbAch != null) { dbAch.IsUnlocked = a.IsUnlocked; dbAch.IsAffirmed = a.IsAffirmed; }
            }

            await context.SaveChangesAsync();
        }

        // Bulk Purchase Multiplier: 1, 10, 100, or -1 for "Max"
        public int BuyMultiplier { get; set; } = 1;

        public async Task<bool> BuyBusinessAsync(int businessId)
        {
            // Assuming _businesses is a List<Business> and _businessLogics is a Dictionary<int, BusinessLogic>
            // and _gameState is a GameState object. These fields would need to be defined elsewhere in the class.
            // For this change, we'll adapt to the existing structure.
            var businessLogic = Businesses.FirstOrDefault(b => b.Model.Id == businessId);
            if (businessLogic == null) return false;

            int amountToBuy = BuyMultiplier;
            
            if (BuyMultiplier == -1) // Max
            {
                // This requires a GetMaxAffordable method on BusinessLogic
                // For now, we'll assume it exists or adapt.
                // Adapting: Calculate max affordable based on current _money
                amountToBuy = businessLogic.GetMaxAffordable(_money);
                if (amountToBuy <= 0) return false;
            }

            // This requires a GetBulkCost method on BusinessLogic
            // Adapting: Calculate bulk cost based on current logic
            double cost = businessLogic.GetBulkCost(amountToBuy);

            if (_money >= cost)
            {
                _money -= cost;
                businessLogic.Purchase(amountToBuy); // Assuming Purchase can take an amount
                
                OnMoneyChanged?.Invoke(_money); // Removed _lastCalculatedRps as it's not in original signature
                OnBusinessPurchased?.Invoke(businessLogic.Model);
                
                await CheckAchievementsAsync(); // Changed to async
                return true;
            }
            return false;
        }

        public bool PurchaseUpgrade(Upgrade upgrade)
        {
            if (_money >= upgrade.Cost && upgrade.IsPurchased == 0)
            {
                _money -= upgrade.Cost;
                upgrade.IsPurchased = 1;
                OnMoneyChanged?.Invoke(_money);
                OnUpgradePurchased?.Invoke(upgrade);
                return true;
            }
            return false;
        }

        private async Task CheckAchievementsAsync()
        {
            foreach (var ach in Achievements.Where(a => !a.IsUnlocked))
            {
                if (ach.BusinessId != null)
                {
                    var biz = Businesses.FirstOrDefault(b => b.Model.Id == ach.BusinessId);
                    if (biz != null && biz.Model.Owned >= ach.RequirementCount)
                    {
                        ach.IsUnlocked = true;
                        OnAchievementUnlocked?.Invoke(ach);
                    }
                }
            }
            await Task.CompletedTask;
        }

        public void AddMoney(double amount)
        {
            if (amount < 0) throw new ArgumentException("Amount cannot be negative!");
            _money += amount;
            OnMoneyChanged?.Invoke(_money);
        }

        // Called periodically by a UI Timer
        public void Update()
        {
            var activeUpgrades = Upgrades.Where(u => u.IsPurchased == 1).ToList();
            var unlockedAchievements = Achievements.Where(a => a.IsUnlocked).ToList();

            foreach (var bLogic in Businesses)
            {
                if (bLogic.CanProduce())
                {
                    double revenue = bLogic.Produce(activeUpgrades, unlockedAchievements);
                    revenue *= TestMultiplier; // Apply Test Multiplier
                    if (revenue > 0)
                    {
                        _money += revenue;
                        _totalEarnings += revenue;

                        OnMoneyChanged?.Invoke(_money);
                        OnRevenueProduced?.Invoke(bLogic.Model, revenue);

                        if (_money >= _targetMoney)
                        {
                            OnGameWon?.Invoke();
                        }
                    }
                }
            }
        }

        public double GetRevenuePerSecond()
        {
            double total = 0;
            var activeUpgrades = Upgrades.Where(u => u.IsPurchased == 1).ToList();
            var unlockedAchievements = Achievements.Where(a => a.IsUnlocked).ToList();

            foreach (var bLogic in Businesses)
            {
                if (bLogic.Model.Owned > 0)
                {
                    double revenue = bLogic.GetCurrentRevenue(activeUpgrades, unlockedAchievements);
                    revenue *= TestMultiplier; // Apply Test Multiplier
                    double timeInSeconds = (bLogic.Model.ProdSpeed * 10) / 1000.0;
                    if (timeInSeconds > 0)
                    {
                         total += revenue / timeInSeconds;
                    }
                }
            }
            return total;
        }

        public IEnumerable<Upgrade> GetNextUpgradesOnly()
        {
            var unpurchased = Upgrades.Where(u => u.IsPurchased == 0).OrderBy(u => u.Cost).ToList();
            var nextPerBusiness = new Dictionary<int, Upgrade>();
            var globalUpgrades = new List<Upgrade>();

            foreach (var u in unpurchased)
            {
                if (u.BusinessId == null || u.BusinessId == 0)
                {
                    if (!globalUpgrades.Any()) globalUpgrades.Add(u);
                }
                else
                {
                    if (!nextPerBusiness.ContainsKey(u.BusinessId.Value))
                    {
                        nextPerBusiness[u.BusinessId.Value] = u;
                    }
                }
            }

            var result = nextPerBusiness.Values.ToList();
            result.AddRange(globalUpgrades);
            return result.OrderBy(u => u.Cost);
        }

        public IEnumerable<Upgrade> GetAvailableUpgrades()
        {
            return Upgrades.Where(u => u.IsPurchased == 0);
        }
        
        public async Task ResetGameAsync()
        {
            _money = 10.0;
            _totalEarnings = 0;

            foreach (var bLogic in Businesses)
            {
                bLogic.Model.Owned = 0;
            }

            foreach (var u in Upgrades)
            {
                u.IsPurchased = 0;
            }
            
            foreach (var a in Achievements)
            {
                a.IsUnlocked = false;
                a.IsAffirmed = false;
            }
            
            await SaveGameAsync();
        }
    }
}
