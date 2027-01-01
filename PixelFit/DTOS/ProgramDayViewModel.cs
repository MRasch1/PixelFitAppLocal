using PixelFit_Local.Models;

namespace PixelFit.DTOS.Training
{
    public class ProgramDayViewModel
    {
        public int Id { get; set; }

        public List<int> TrainingDayIds { get; set; } = new();

        public List<WeekDay> SelectedDays { get; set; } = new();

        public List<WeekDay> OriginalDays { get; set; } = new();

        public bool IsSaving { get; set; }

        public string Message { get; set; } = string.Empty;

        public List<ProgramExerciseViewModel> Exercises { get; set; } = new();
    }
}