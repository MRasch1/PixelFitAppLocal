namespace PixelFit_Local.Models
{
    public class ExerciseSet
    {
        public int Id { get; set; }

        // The selected exercise on a specific training day.
        public int TrainingDayExerciseId { get; set; }

        public TrainingDayExercise TrainingDayExercise { get; set; } = null!;

        // Number of repetitions in the set.
        public int Reps { get; set; }

        // The weight lifted in the set.
        public double Weight { get; set; }

        // Rest between sets, in seconds.
        public int RestBetweenSets { get; set; }
    }
}