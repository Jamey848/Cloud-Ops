using Recommendations_engine;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Recommendation_engine
{
    [Table("preferences")]
    public class Preferences
    {
        [Key]
        [Required]
        [Column("preference_id")]
        public int PreferenceID { get; set; }

        [Required]
        [Column("app_id")]
        public long AppID { get; set; }

        [Required]
        [Column("user_id")]
        public string UserID { get; set; }

        [Column("is_liked")]
        public bool? IsLiked { get; set; }

        [Column("is_disliked")]
        public bool? IsDisliked { get; set; }

        [Column("is_favorite")]
        public bool? IsFavorite { get; set; }

        [Column("is_refunded")]
        public bool? IsRefunded { get; set; }

        [Column("is_reviewed")]
        public bool? IsReviewed { get; set; }

        [Column("is_hidden")]
        public bool? IsHidden { get; set; }

        [Column("is_wishlisted")]
        public bool? IsWishlisted { get; set; }

        [Column("hours_played")]
        public double? HoursPlayed { get; set; }

        public game game { get; set; }
        public AppUser user { get; set; }
    }
}
