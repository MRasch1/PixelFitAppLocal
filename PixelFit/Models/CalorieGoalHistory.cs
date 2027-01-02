namespace PixelFit_Local.Models
{
    public class CalorieGoalHistory
    {
        public int Id { get; set; }

        public int DailyCalorieGoal { get; set; }

        public DateTime? StartedAt { get; set; }

        public DateTime ArchivedAt { get; set; }
    }
}
