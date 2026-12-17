using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations.Schema;

namespace Recommendation_engine
{
    [Table("user_tag_preferences")]
    [PrimaryKey(nameof(UserID), nameof(TagID))]
    public class UTG
    {
        [Column("user_id")]
        public string UserID { get; set; } = null!;

        [Column("tag_id")]
        public long TagID { get; set; }

        [Column("raw_score")]
        public double RawScore { get; set; }

        [Column("score")]
        public double Score { get; set; }
    }
}
