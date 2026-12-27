namespace CloudOpsBlazor.Components
{
    public class Game_price // price entity.
    {
        public double? InitialPrice { get; set; }

        public double? FinalPrice { get; set; }

        public long? Discount { get; set; }

        public DateTimeOffset? UpdatedAt { get; set; }
    }
}
