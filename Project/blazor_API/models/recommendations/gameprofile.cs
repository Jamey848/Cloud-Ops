namespace Recommendation_engine
{
    public class GameProfile
    {
        public long AppID { get; set; }

        public Dictionary<string, double> Features { get; set; } = new();

        public double Magnitude { get; set; }
    }
}
