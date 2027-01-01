namespace PixelFit_Local.Models
{
    public class TrainingDay
    {
        public int Id { get; set; }

        // The training program this day belongs to.
        public int TrainingProgramId { get; set; }

        public TrainingProgram Program { get; set; } = null!;

        // The selected weekday.
        public WeekDay DayName { get; set; }

        // Exercises selected by the user for this training day.
        public List<TrainingDayExercise> Exercises { get; set; } = new();
    }
}