namespace PixelFit.DTOS.Food
{
    public class FoodItemResponse
    {
        public int Id { get; set; }

        public string Name { get; set; } =
            string.Empty;

        public string Brand { get; set; } =
            string.Empty;

        public int Grams { get; set; } = 100;

        public int Calories { get; set; }

        public double Protein { get; set; }

        public double Carbs { get; set; }

        public double Fat { get; set; }

        public double Fiber { get; set; }
    }
}