using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace IncrementalGame.Net.Models
{
    [Table("upgrades")]
    public class Upgrade
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Column("upgrade_id")]
        public int Id { get; set; }

        [Column("business_id")]
        public int? BusinessId { get; set; }

        [Required]
        [Column("name")]
        public string Name { get; set; }

        [Required]
        [Column("cost")]
        public double Cost { get; set; }

        [Required]
        [Column("multiplier")]
        public double Multiplier { get; set; }

        [Column("Effect")]
        public string Effect { get; set; }

        [Required]
        [Column("Required")]
        public int Required { get; set; }

        [Column("is_purchased")]
        public int IsPurchased { get; set; } = 0;

        // Navigation Property
        [ForeignKey("BusinessId")]
        public Business Business { get; set; }
    }
}
