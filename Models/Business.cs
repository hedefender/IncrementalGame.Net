using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Collections.Generic;

namespace IncrementalGame.Net.Models
{
    [Table("Businesses")]
    public class Business
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Column("id")]
        public int Id { get; set; }

        [Required]
        [Column("Name")]
        public string Name { get; set; }

        [Required]
        [Column("Base_Cost")]
        public double BaseCost { get; set; }

        [Required]
        [Column("Base_Revenue")]
        public double BaseRevenue { get; set; }

        [Required]
        [Column("Growth_Rate")]
        public double GrowthRate { get; set; }

        [Required]
        [Column("prod_speed")]
        public double ProdSpeed { get; set; }

        [Column("owned")]
        public int Owned { get; set; } = 0;

        // Navigation Properties
        public ICollection<Upgrade> Upgrades { get; set; }
        public ICollection<Achievement> Achievements { get; set; }
        public ICollection<PrestigeUpgrade> PrestigeUpgrades { get; set; }
    }
}
