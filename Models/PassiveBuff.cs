using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace IncrementalGame.Net.Models
{
    [Table("passive_buffs")]
    public class PassiveBuff
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Column("buff_id")]
        public int Id { get; set; }

        [Column("achievement_id")]
        public int? AchievementId { get; set; }

        [Required]
        [Column("description")]
        public string Description { get; set; }

        [Column("bonus_multiplier")]
        public double BonusMultiplier { get; set; } = 1.0;

        [ForeignKey("AchievementId")]
        public Achievement Achievement { get; set; }
    }
}
