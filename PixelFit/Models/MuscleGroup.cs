namespace PixelFit_Local.Models
{
    public class MuscleGroup
    {
        public int Id { get; set; }

        
        public string Name { get; set; } = string.Empty;

        // Alle øvelser som hører til muskelgruppen
        public List<Exercise> Exercises { get; set; } = new();
    }
}