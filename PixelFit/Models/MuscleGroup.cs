namespace PixelFit_Local.Models
{
    public class MuscleGroup
    {
        public int Id { get; set; }

        
        public string Name { get; set; } = string.Empty;

        // All exercises belonging to this muscle group.
        public List<Exercise> Exercises { get; set; } = new();
    }
}