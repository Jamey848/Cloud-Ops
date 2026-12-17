namespace Recommendation_engine.DTO
{
    public class UpdatePreference
    {
        public long AppID { get; set; }
        public string UserID { get; set; }
        public bool? IsLiked { get; set; }
        public bool? IsDisliked { get; set; }
        public bool? IsFavorite { get; set; }
        public bool? IsRefunded { get; set; }
        public bool? IsReviewed { get; set; }
        public bool? IsHidden { get; set; }
        public bool? IsWishlisted { get; set; }

        public double? HoursPlayed { get; set; }
    }
}
