namespace PixelFit_Local.Models
{
    public class TrainingProgram
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        // Træningsdage som hører til programmet
        public List<TrainingDay> Days { get; set; } = new();
    }
}