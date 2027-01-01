namespace PixelFit_Local.Models
{
    public class TrainingProgram
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        // Training days included in the program.
        public List<TrainingDay> Days { get; set; } = new();
    }
}