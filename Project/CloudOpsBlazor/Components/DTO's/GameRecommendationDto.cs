namespace CloudOpsBlazor.Components
{
    public class GameRecommendationDto
    {
        public long AppId { get; set; }

        public string Name { get; set; } = null!;

        public string? HeaderImage { get; set; }

        public double CosineSimilarity { get; set; }

        public double CompositeScore { get; set; }

        public double FinalScore { get; set; }
    }
}
