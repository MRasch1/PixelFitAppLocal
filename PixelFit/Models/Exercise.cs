namespace PixelFit_Local.Models
{
    public class Exercise
    {
        public int Id { get; set; }

       
        public string Name { get; set; } = string.Empty;

        // The muscle group this exercise belongs to.
        public int MuscleGroupId { get; set; }

        public MuscleGroup MuscleGroup { get; set; } = null!;

        // Path to the image displayed in the app.
        public string ImageUrl { get; set; } = string.Empty;
    }
}