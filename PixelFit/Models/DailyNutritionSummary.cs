namespace PixelFit_Local.Models
{
    public class DailyNutritionSummary
    {
        // Part of statistics that have not been implemented yet.
        public int Id { get; set; }

        // Date of the entry
        public DateTime Date { get; set; }



        // Calories
        public int TotalCalories { get; set; }

        public int RemainingCalories { get; set; }




        // Macronutrients
        public double Protein { get; set; }

        public double Carbs { get; set; }

        public double Fat { get; set; }

        public double Fiber { get; set; }
    }
}