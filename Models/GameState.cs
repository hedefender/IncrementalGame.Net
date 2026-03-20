using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace IncrementalGame.Net.Models
{
    [Table("GameState")]
    public class GameState
    {
        [Key]
        [Column("id")]
        public int Id { get; set; } // CHECK (id = 1) in SQLite

        [Column("money")]
        public double Money { get; set; } = 0;

        [Column("total_earnings")]
        public double TotalEarnings { get; set; } = 0;
    }
}
