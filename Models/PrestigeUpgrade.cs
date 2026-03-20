using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace IncrementalGame.Net.Models
{
    [Table("prestige_upgrades")]
    public class PrestigeUpgrade
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Column("prestige_id")]
        public int Id { get; set; }

        [Column("business_id")]
        public int? BusinessId { get; set; }

        [Required]
        [Column("name")]
        public string Name { get; set; }

        [Required]
        [Column("point_cost")]
        public double PointCost { get; set; }

        [Column("effect_multiplier")]
        public double EffectMultiplier { get; set; } = 2;

        [Column("mult_type")]
        public string MultType { get; set; }

        [ForeignKey("BusinessId")]
        public Business Business { get; set; }
    }
}
