namespace PixelFit_Local.Models
{
    public class FoodProductNutrient
    {
        public string Name { get; set; } = string.Empty;

        public double AmountPer100Grams { get; set; }

        public string Unit { get; set; } = "g";
    }
}
