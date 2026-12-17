using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations.Schema;

namespace Recommendation_engine
{
    [Table("game_features")]
    [PrimaryKey(nameof(AppId), nameof(TagId))]
    public class game_features
    {
        [Column("appid")]
        public long AppId { get; set; }

        [Column("tag_id")]
        public long TagId { get; set; }

        [Column("normalized_score")]
        public decimal NormalizedScore { get; set; }

        [Column("total_votes")]
        public decimal TotalVotes { get; set; }
    }
}
