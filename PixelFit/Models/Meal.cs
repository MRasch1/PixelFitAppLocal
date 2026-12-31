namespace PixelFit_Local.Models
{
    public class Meal
    {
        public int Id { get; set; }

        public string MealType { get; set; } = string.Empty;

        public DateTime Date { get; set; }

        public List<FoodItem> Items { get; set; } = new();
    }
}