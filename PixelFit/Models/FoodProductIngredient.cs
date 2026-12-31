namespace PixelFit_Local.Models
{
    public class FoodProductIngredient
    {
        public int Id { get; set; }

        public int FoodProductId { get; set; }

        public FoodProduct FoodProduct { get; set; } = null!;

        public string Name { get; set; } = string.Empty;

        public int Grams { get; set; }
    }
}
