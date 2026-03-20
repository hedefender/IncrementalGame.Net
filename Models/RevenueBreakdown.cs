using System.ComponentModel.DataAnnotations.Schema;

namespace IncrementalGame.Net.Models
{
    public class RevenueBreakdown
    {
        [Column("id")]
        public int Id { get; set; }

        [Column("BusinessName")]
        public string BusinessName { get; set; }

        [Column("UnitsOwned")]
        public int UnitsOwned { get; set; }

        [Column("BaseRevenue")]
        public double BaseRevenue { get; set; }

        [Column("UpgradeBonus")]
        public double UpgradeBonus { get; set; }

        [Column("AchievementBonus")]
        public double AchievementBonus { get; set; }

        [Column("GlobalUpgBonus")]
        public double GlobalUpgBonus { get; set; }

        [Column("GlobalAchBonus")]
        public double GlobalAchBonus { get; set; }

        [Column("CycleRevenue")]
        public double CycleRevenue { get; set; }
    }
}
