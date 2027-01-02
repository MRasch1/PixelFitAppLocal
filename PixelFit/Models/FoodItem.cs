namespace PixelFit_Local.Models
{
    public class FoodItem
    {
        public int Id { get; set; }

        public int MealId { get; set; }

        public Meal Meal { get; set; } = null!;

        public string Name { get; set; } = string.Empty;

        public string Brand { get; set; } = string.Empty;

        public int Grams { get; set; } = 100;

        public DateTime? LoggedAt { get; set; }

        public int Calories { get; set; }

        public double Protein { get; set; }

        public double Carbs { get; set; }

        public double Fat { get; set; }

        public double Fiber { get; set; }
    }
}