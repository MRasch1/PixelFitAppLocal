namespace PixelFit_Local.Models
{
    public class TrainingHistory
    {
        public int Id { get; set; }

        public DateTime Date { get; set; }

        public string MuscleGroups { get; set; } = string.Empty;
        public string ProgramName { get; set; } = string.Empty;
        public string TrainingDayName { get; set; } = string.Empty;
        public string ExerciseSummary { get; set; } = string.Empty;
        public int TotalWeightLifted { get; set; }
        public int DurationMinutes { get; set; }
    }
}
