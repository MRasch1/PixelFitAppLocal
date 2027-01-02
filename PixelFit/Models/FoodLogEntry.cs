namespace PixelFit_Local.Models
{
    public class FoodLogEntry
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public string Brand { get; set; } = string.Empty;

        public string MealType { get; set; } = string.Empty;

        public DateTime EntryDate { get; set; }

        public int Grams { get; set; }

        public int Calories { get; set; }

        public DateTime? LoggedAt { get; set; }
    }
}
