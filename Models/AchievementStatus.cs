using System.ComponentModel.DataAnnotations.Schema;

namespace IncrementalGame.Net.Models
{
    public class AchievementStatus
    {
        [Column("Achievement")]
        public string Achievement { get; set; }

        [Column("Required_Amount")]
        public double RequiredAmount { get; set; }

        [Column("Target_Business")]
        public string TargetBusiness { get; set; }
    }
}
