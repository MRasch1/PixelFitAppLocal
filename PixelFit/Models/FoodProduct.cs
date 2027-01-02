using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json;

namespace PixelFit_Local.Models
{
    public class FoodProduct
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public string Brand { get; set; } = string.Empty;

        public int CaloriesPer100Grams { get; set; }

        public double? KilojoulesPer100Grams { get; set; }

        public double FatPer100Grams { get; set; }

        public double CarbsPer100Grams { get; set; }

        public double ProteinPer100Grams { get; set; }

        public double? FiberPer100Grams { get; set; }

        public string AdditionalNutrientsJson { get; set; } = "[]";

        [NotMapped]
        public List<FoodProductNutrient> AdditionalNutrients
        {
            get => JsonSerializer.Deserialize<List<FoodProductNutrient>>(AdditionalNutrientsJson) ?? new();
            set => AdditionalNutrientsJson = JsonSerializer.Serialize(value);
        }

        public List<FoodProductIngredient> Ingredients { get; set; } = new();
    }
}
