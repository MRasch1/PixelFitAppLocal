namespace PixelFit_Local.Models
{
    // Represents an exercise selected by the user
    // for a specific training day.
    public class TrainingDayExercise
    {
        public int Id { get; set; }


        // The training day this exercise belongs to.
        public int TrainingDayId { get; set; }

        public TrainingDay TrainingDay { get; set; } = null!;


        // The selected exercise from the exercise library.
        public int ExerciseId { get; set; }

        public Exercise Exercise { get; set; } = null!;


        // Rest after this exercise and before the next one starts.
        public int RestBetweenExercises { get; set; }


        // Determines the order of the exercises.
        // For example, 1 = Bench Press, 2 = Cable Flyes.
        public int Order { get; set; }


        // Sets selected by the user for this exercise.
        public List<ExerciseSet> Sets { get; set; } = new();
    }
}