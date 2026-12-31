namespace PixelFit_Local.Models
{
    public class DailyNutritionSummary
    {
        //Det er en del af statistikker som ikke er implementeret endnu.
        public int Id { get; set; }

        // Datoen for registreringen
        public DateTime Date { get; set; }



        // Kalorier
        public int TotalCalories { get; set; }

        public int RemainingCalories { get; set; }




        // Makronæringsstoffer
        public double Protein { get; set; }

        public double Carbs { get; set; }

        public double Fat { get; set; }

        public double Fiber { get; set; }
    }
}