namespace PixelFit_Local.Models
{
    public class FoodProduct
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public string Brand { get; set; } = string.Empty;

        public int CaloriesPer100Grams { get; set; }

        public double FatPer100Grams { get; set; }

        public double CarbsPer100Grams { get; set; }

        public double ProteinPer100Grams { get; set; }

        public double? FiberPer100Grams { get; set; }

        public List<FoodProductIngredient> Ingredients { get; set; } = new();
    }
}
