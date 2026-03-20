using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Collections.Generic;

namespace IncrementalGame.Net.Models
{
    [Table("achievements")]
    public class Achievement
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Column("achievement_id")]
        public int Id { get; set; }

        [Column("business_id")]
        public int? BusinessId { get; set; }

        [Required]
        [Column("title")]
        public string Title { get; set; }

        [Required]
        [Column("requirement_count")]
        public double RequirementCount { get; set; }

        [Column("is_unlocked")]
        public bool IsUnlocked { get; set; } = false;

        [Column("is_affirmed")]
        public bool IsAffirmed { get; set; } = false;

        [ForeignKey("BusinessId")]
        public Business Business { get; set; }

        public ICollection<PassiveBuff> PassiveBuffs { get; set; }
    }
}
