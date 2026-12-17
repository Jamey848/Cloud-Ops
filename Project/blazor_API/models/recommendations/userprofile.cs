namespace Recommendation_engine
{
    public class UserProfile
    {
        public string UserID { get; set; } = string.Empty;

        // Features the user tends to enjoy
        public Dictionary<string, double> PositiveFeatures { get; set; } = new();

        // Features the user tends to avoid
        public Dictionary<string, double> NegativeFeatures { get; set; } = new();
    }
}
