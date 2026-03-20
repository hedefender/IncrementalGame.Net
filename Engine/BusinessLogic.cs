using System;
using System.Collections.Generic;
using System.Linq;
using IncrementalGame.Net.Data;
using IncrementalGame.Net.Models;

namespace IncrementalGame.Net.Engine
{
    public class BusinessLogic
    {
        private readonly Business _business;
        private long _lastProductionTime;

        public BusinessLogic(Business business)
        {
            _business = business;
            if (_business.Owned > 0)
            {
                _lastProductionTime = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            }
        }

        public Business Model => _business;

        public double CurrentCost => GetBulkCost(1);

        public double GetBulkCost(int amount)
        {
            if (amount <= 0) return 0;
            // Cost = BaseCost * (GrowthRate^Owned) * (GrowthRate^Amount - 1) / (GrowthRate - 1)
            double r = _business.GrowthRate;
            double n = amount;
            double currentBase = _business.BaseCost * Math.Pow(r, _business.Owned);
            
            if (Math.Abs(r - 1.0) < 0.0001) return currentBase * n; // Should not happen with growth > 1
            
            return currentBase * (Math.Pow(r, n) - 1) / (r - 1);
        }

        public int GetMaxAffordable(double currentMoney)
        {
            double r = _business.GrowthRate;
            double c = _business.BaseCost * Math.Pow(r, _business.Owned);
            
            if (currentMoney < c) return 0;
            
            // n = log_r( (Money * (r-1) / c) + 1 )
            double n = Math.Log((currentMoney * (r - 1) / c) + 1, r);
            return (int)Math.Floor(n);
        }

        // Calculate current revenue including multipliers from upgrades and achievements
        public double GetCurrentRevenue(IEnumerable<Upgrade> activeUpgrades, IEnumerable<Achievement> unlockedAchievements)
        {
            if (_business.Owned == 0) return 0;
            
            double multiplier = 1.0;
            
            // Upgrade multipliers (Global)
            multiplier *= activeUpgrades
                .Where(u => u.BusinessId == null)
                .Aggregate(1.0, (acc, u) => acc * u.Multiplier);
                
            // Upgrade multipliers (Business Specific)
            multiplier *= activeUpgrades
                .Where(u => u.BusinessId == _business.Id)
                .Aggregate(1.0, (acc, u) => acc * u.Multiplier);

            // Achievement multipliers (Global & Specific)
            foreach (var ach in unlockedAchievements)
            {
                // If it's a global achievement (no business id) or targets this business
                if (ach.BusinessId == null || ach.BusinessId == _business.Id)
                {
                    foreach (var buff in ach.PassiveBuffs)
                    {
                        multiplier *= buff.BonusMultiplier;
                    }
                }
            }
            
            return _business.BaseRevenue * _business.Owned * multiplier;
        }

        public void Purchase(int amount = 1)
        {
            bool wasZero = _business.Owned == 0;
            _business.Owned += amount;
            if (wasZero && _business.Owned > 0)
            {
                _lastProductionTime = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            }
        }

        public bool CanProduce()
        {
            if (_business.Owned == 0) return false;
            long currentTime = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            return (currentTime - _lastProductionTime) >= (_business.ProdSpeed * 10);
        }

        public double Produce(IEnumerable<Upgrade> activeUpgrades, IEnumerable<Achievement> unlockedAchievements)
        {
            if (_business.Owned == 0) return 0;
            long currentTime = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            long elapsed = currentTime - _lastProductionTime;
            
            double productionTimeMs = _business.ProdSpeed * 10;

            if (elapsed >= productionTimeMs)
            {
                _lastProductionTime = currentTime;
                return GetCurrentRevenue(activeUpgrades, unlockedAchievements);
            }
            return 0;
        }

        public double GetProductionProgress()
        {
            if (_business.Owned == 0) return 0;
            long currentTime = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            long elapsed = currentTime - _lastProductionTime;
            double productionTimeMs = _business.ProdSpeed * 10;
            return Math.Min(1.0, elapsed / productionTimeMs);
        }
    }
}
