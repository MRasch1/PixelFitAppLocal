using Microsoft.EntityFrameworkCore;
using PixelFit.Data;
using PixelFit.DTOS.Training;
using PixelFit_Local.Models;

namespace PixelFit.Service;

public sealed class LocalTrainingService
{
    private readonly ApplicationDbContext _context;

    public LocalTrainingService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<TrainingHistory>> GetRecentWorkoutsAsync(int count = 20)
    {
        return await _context.TrainingHistories
            .OrderByDescending(workout => workout.Date)
            .Take(count)
            .ToListAsync();
    }

    public async Task<List<TrainingProgram>> GetTrainingProgramsAsync()
    {
        return await _context.TrainingPrograms
            .Include(program => program.Days)
            .OrderBy(program => program.Name)
            .ToListAsync();
    }

    public async Task<TrainingProgram?> GetTrainingProgramAsync(int programId)
    {
        return await _context.TrainingPrograms
            .AsNoTracking()
            .Include(program => program.Days)
                .ThenInclude(day => day.Exercises)
                    .ThenInclude(exercise => exercise.Exercise)
            .Include(program => program.Days)
                .ThenInclude(day => day.Exercises)
                    .ThenInclude(exercise => exercise.Sets)
            .FirstOrDefaultAsync(program => program.Id == programId);
    }

    public async Task<TrainingDay?> GetTrainingDayAsync(int trainingDayId)
    {
        return await _context.TrainingDays
            .AsNoTracking()
            .Include(day => day.Program)
            .FirstOrDefaultAsync(day => day.Id == trainingDayId);
    }

    public async Task<bool> UpdateTrainingDaysAsync(IEnumerable<int> trainingDayIds, IEnumerable<WeekDay> selectedDays)
    {
        var requestedIds = trainingDayIds.Distinct().ToList();
        if (requestedIds.Count == 0)
        {
            throw new ArgumentException("At least one workout must be selected.", nameof(trainingDayIds));
        }

        var requestedDays = selectedDays.Distinct().Order().ToList();
        if (requestedDays.Count == 0)
        {
            throw new ArgumentException("Select at least one training day.", nameof(selectedDays));
        }

        if (requestedDays.Any(day => !Enum.IsDefined(day)))
        {
            throw new ArgumentOutOfRangeException(nameof(selectedDays));
        }

        var trainingDays = await _context.TrainingDays
            .Where(day => requestedIds.Contains(day.Id))
            .Include(day => day.Exercises)
                .ThenInclude(exercise => exercise.Sets)
            .ToListAsync();
        if (trainingDays.Count != requestedIds.Count)
        {
            return false;
        }

        var trainingDay = trainingDays[0];
        if (trainingDays.Any(day => day.TrainingProgramId != trainingDay.TrainingProgramId))
        {
            throw new InvalidOperationException("All selected workout days must belong to the same program.");
        }

        var alreadyScheduledDays = await _context.TrainingDays
            .Where(day => day.TrainingProgramId == trainingDay.TrainingProgramId && !requestedIds.Contains(day.Id))
            .Select(day => day.DayName)
            .ToListAsync();
        if (requestedDays.Any(alreadyScheduledDays.Contains))
        {
            throw new InvalidOperationException("This program already has a workout scheduled for one of those days.");
        }

        await using var transaction = await _context.Database.BeginTransactionAsync();
        var retainedDays = new List<TrainingDay>();
        foreach (var requestedDay in requestedDays)
        {
            var existingDay = trainingDays.FirstOrDefault(day => day.DayName == requestedDay && !retainedDays.Contains(day));
            if (existingDay == null)
            {
                existingDay = new TrainingDay
                {
                    TrainingProgramId = trainingDay.TrainingProgramId,
                    DayName = requestedDay,
                    Exercises = trainingDay.Exercises.Select(exercise => new TrainingDayExercise
                    {
                        ExerciseId = exercise.ExerciseId,
                        RestBetweenExercises = exercise.RestBetweenExercises,
                        Order = exercise.Order,
                        Sets = exercise.Sets.Select(set => new ExerciseSet
                        {
                            Reps = set.Reps,
                            Weight = set.Weight,
                            RestBetweenSets = set.RestBetweenSets
                        }).ToList()
                    }).ToList()
                };
                _context.TrainingDays.Add(existingDay);
            }
            else
            {
                existingDay.DayName = requestedDay;
                retainedDays.Add(existingDay);
            }
        }

        var removedDays = trainingDays.Except(retainedDays).ToList();
        if (removedDays.Count > 0)
        {
            _context.TrainingDays.RemoveRange(removedDays);
        }

        await _context.SaveChangesAsync();
        await transaction.CommitAsync();
        return true;
    }

    public async Task<TrainingDay?> GetTodaysTrainingDayAsync()
    {
        var today = DateTime.Today.DayOfWeek switch
        {
            DayOfWeek.Monday => WeekDay.Monday,
            DayOfWeek.Tuesday => WeekDay.Tuesday,
            DayOfWeek.Wednesday => WeekDay.Wednesday,
            DayOfWeek.Thursday => WeekDay.Thursday,
            DayOfWeek.Friday => WeekDay.Friday,
            DayOfWeek.Saturday => WeekDay.Saturday,
            DayOfWeek.Sunday => WeekDay.Sunday,
            _ => throw new InvalidOperationException("Today's weekday could not be determined.")
        };

        return await _context.TrainingDays
            .AsNoTracking()
            .Include(day => day.Program)
            .Where(day => day.DayName == today)
            .OrderBy(day => day.TrainingProgramId)
            .ThenBy(day => day.Id)
            .FirstOrDefaultAsync();
    }

    public async Task<List<TrainingDayExerciseResponse>> GetTrainingDayExercisesAsync(int trainingDayId)
    {
        var exercises = await _context.TrainingDayExercises
            .AsNoTracking()
            .Where(item => item.TrainingDayId == trainingDayId)
            .Include(item => item.Exercise)
            .OrderBy(item => item.Order)
            .ToListAsync();

        return exercises.Select(item => new TrainingDayExerciseResponse
        {
            Id = item.Id,
            TrainingDayId = item.TrainingDayId,
            ExerciseId = item.ExerciseId,
            ExerciseName = item.Exercise.Name,
            ImageUrl = item.Exercise.ImageUrl,
            RestBetweenExercises = item.RestBetweenExercises,
            Order = item.Order
        }).ToList();
    }

    public async Task<List<MuscleGroupResponse>> GetMuscleGroupsAsync()
    {
        return await _context.MuscleGroups
            .AsNoTracking()
            .OrderBy(group => group.Name)
            .Select(group => new MuscleGroupResponse
            {
                Id = group.Id,
                Name = group.Name
            })
            .ToListAsync();
    }

    public async Task<List<ExerciseResponse>> GetExercisesByMuscleGroupAsync(int muscleGroupId)
    {
        return await _context.Exercises
            .AsNoTracking()
            .Where(exercise => exercise.MuscleGroupId == muscleGroupId)
            .Include(exercise => exercise.MuscleGroup)
            .OrderBy(exercise => exercise.Name)
            .Select(exercise => new ExerciseResponse
            {
                Id = exercise.Id,
                Name = exercise.Name,
                MuscleGroupId = exercise.MuscleGroupId,
                MuscleGroupName = exercise.MuscleGroup.Name,
                ImageUrl = exercise.ImageUrl
            })
            .ToListAsync();
    }

    public async Task<int> AddExerciseToDayAsync(int trainingDayId, int exerciseId, int restBetweenExercises = 120)
    {
        if (restBetweenExercises < 0 || restBetweenExercises > 3600)
        {
            throw new ArgumentOutOfRangeException(nameof(restBetweenExercises));
        }

        if (!await _context.TrainingDays.AnyAsync(day => day.Id == trainingDayId))
        {
            throw new InvalidOperationException("The training day was not found.");
        }

        if (!await _context.Exercises.AnyAsync(exercise => exercise.Id == exerciseId))
        {
            throw new InvalidOperationException("The exercise was not found.");
        }

        var existing = await _context.TrainingDayExercises
            .FirstOrDefaultAsync(item => item.TrainingDayId == trainingDayId && item.ExerciseId == exerciseId);
        if (existing != null)
        {
            return existing.Id;
        }

        var nextOrder = await _context.TrainingDayExercises
            .Where(item => item.TrainingDayId == trainingDayId)
            .Select(item => (int?)item.Order)
            .MaxAsync() ?? 0;

        var trainingDayExercise = new TrainingDayExercise
        {
            TrainingDayId = trainingDayId,
            ExerciseId = exerciseId,
            RestBetweenExercises = restBetweenExercises,
            Order = nextOrder + 1
        };

        _context.TrainingDayExercises.Add(trainingDayExercise);
        await _context.SaveChangesAsync();
        return trainingDayExercise.Id;
    }

    public async Task<bool> RemoveExerciseFromDayAsync(int trainingDayExerciseId)
    {
        var item = await _context.TrainingDayExercises
            .Include(exercise => exercise.Sets)
            .FirstOrDefaultAsync(exercise => exercise.Id == trainingDayExerciseId);
        if (item == null)
        {
            return false;
        }

        _context.TrainingDayExercises.Remove(item);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<TrainingDayExerciseResponse?> GetTrainingDayExerciseAsync(int trainingDayExerciseId)
    {
        var item = await _context.TrainingDayExercises
            .AsNoTracking()
            .Include(exercise => exercise.Exercise)
            .FirstOrDefaultAsync(exercise => exercise.Id == trainingDayExerciseId);

        return item == null
            ? null
            : new TrainingDayExerciseResponse
            {
                Id = item.Id,
                TrainingDayId = item.TrainingDayId,
                ExerciseId = item.ExerciseId,
                ExerciseName = item.Exercise.Name,
                ImageUrl = item.Exercise.ImageUrl,
                RestBetweenExercises = item.RestBetweenExercises,
                Order = item.Order
            };
    }

    public async Task<List<ExerciseSetResponse>> GetExerciseSetsAsync(int trainingDayExerciseId)
    {
        return await _context.ExerciseSets
            .AsNoTracking()
            .Where(set => set.TrainingDayExerciseId == trainingDayExerciseId)
            .OrderBy(set => set.Id)
            .Select(set => new ExerciseSetResponse
            {
                Id = set.Id,
                TrainingDayExerciseId = set.TrainingDayExerciseId,
                Reps = set.Reps,
                Weight = set.Weight,
                RestBetweenSets = set.RestBetweenSets
            })
            .ToListAsync();
    }

    public async Task<List<WorkoutExercise>> GetWorkoutExercisesAsync(int trainingDayId)
    {
        var exercises = await _context.TrainingDayExercises
            .AsNoTracking()
            .Where(item => item.TrainingDayId == trainingDayId)
            .Include(item => item.Exercise)
            .Include(item => item.Sets)
            .OrderBy(item => item.Order)
            .ToListAsync();

        return exercises.Select(item => new WorkoutExercise
        {
            TrainingDayExerciseId = item.Id,
            ExerciseId = item.ExerciseId,
            ExerciseName = item.Exercise.Name,
            ImageUrl = item.Exercise.ImageUrl,
            Order = item.Order,
            Sets = item.Sets.OrderBy(set => set.Id).Select(set => new ExerciseSetResponse
            {
                Id = set.Id,
                TrainingDayExerciseId = set.TrainingDayExerciseId,
                Reps = set.Reps,
                Weight = set.Weight,
                RestBetweenSets = set.RestBetweenSets
            }).ToList()
        }).ToList();
    }

    public async Task<bool> DeleteTrainingProgramAsync(int programId)
    {
        var program = await _context.TrainingPrograms.FindAsync(programId);
        if (program == null)
        {
            return false;
        }

        _context.TrainingPrograms.Remove(program);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteExerciseSetAsync(int setId)
    {
        var set = await _context.ExerciseSets.FindAsync(setId);
        if (set == null)
        {
            return false;
        }

        _context.ExerciseSets.Remove(set);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<List<ExerciseSetResponse>> SaveExerciseSetsAsync(int trainingDayExerciseId, IEnumerable<EditableExerciseSet> sets)
    {
        var requestedSets = sets.ToList();
        if (requestedSets.Count == 0)
        {
            throw new ArgumentException("Add at least one set.", nameof(sets));
        }

        if (requestedSets.Any(set => set.Reps < 1 || set.Reps > 100 ||
            !double.IsFinite(set.Weight) || set.Weight < 0 || set.Weight > 1000 ||
            set.RestBetweenSets < 0 || set.RestBetweenSets > 3600))
        {
            throw new ArgumentOutOfRangeException(nameof(sets), "Check reps, weight, and rest.");
        }

        if (!await _context.TrainingDayExercises.AnyAsync(item => item.Id == trainingDayExerciseId))
        {
            throw new InvalidOperationException("The exercise was not found.");
        }

        var existingSets = await _context.ExerciseSets
            .Where(set => set.TrainingDayExerciseId == trainingDayExerciseId)
            .ToDictionaryAsync(set => set.Id);

        if (requestedSets.Any(set => set.Id > 0 && !existingSets.ContainsKey(set.Id)))
        {
            throw new InvalidOperationException("A set does not belong to this exercise.");
        }

        foreach (var requestedSet in requestedSets)
        {
            if (requestedSet.Id == 0)
            {
                _context.ExerciseSets.Add(new ExerciseSet
                {
                    TrainingDayExerciseId = trainingDayExerciseId,
                    Reps = requestedSet.Reps,
                    Weight = requestedSet.Weight,
                    RestBetweenSets = requestedSet.RestBetweenSets
                });
                continue;
            }

            var existingSet = existingSets[requestedSet.Id];
            existingSet.Reps = requestedSet.Reps;
            existingSet.Weight = requestedSet.Weight;
            existingSet.RestBetweenSets = requestedSet.RestBetweenSets;
        }

        await _context.SaveChangesAsync();
        return await GetExerciseSetsAsync(trainingDayExerciseId);
    }

    public static void EnsureExerciseCatalog(ApplicationDbContext context)
    {
        var muscleGroupNames = new[]
        {
            "Chest",
            "Back",
            "Shoulders",
            "Biceps",
            "Triceps",
            "Legs",
            "Abs",
            "Forearms",
            "Neck",
            "Calves",
            "Glutes"
        };
        var catalog = new (string MuscleGroup, string Name, string ImageUrl)[]
        {
            ("Chest", "Bench Press", "images/exercises/BenchPress.webp"),
            ("Legs", "Leg Extension", "images/exercises/legEx.jpg")
        };

        var groups = context.MuscleGroups.ToList();
        foreach (var name in muscleGroupNames)
        {
            if (groups.All(group => !string.Equals(group.Name, name, StringComparison.OrdinalIgnoreCase)))
            {
                var group = new MuscleGroup { Name = name };
                context.MuscleGroups.Add(group);
                groups.Add(group);
            }
        }

        context.SaveChanges();

        var existingExerciseNames = context.Exercises
            .Select(exercise => exercise.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var item in catalog)
        {
            if (existingExerciseNames.Contains(item.Name))
            {
                continue;
            }

            var group = groups.First(group => string.Equals(group.Name, item.MuscleGroup, StringComparison.OrdinalIgnoreCase));
            context.Exercises.Add(new Exercise
            {
                Name = item.Name,
                MuscleGroupId = group.Id,
                ImageUrl = item.ImageUrl
            });
        }

        context.SaveChanges();
    }

    public static string GetDisplayDayName(WeekDay day) => day.ToString();

    public async Task CreateTrainingProgramAsync(string name, IEnumerable<string> selectedDays)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Enter a name for the training program.", nameof(name));
        }

        var dayNames = selectedDays.Distinct().ToList();
        if (dayNames.Count == 0)
        {
            throw new ArgumentException("Select at least one training day.", nameof(selectedDays));
        }

        var days = new List<TrainingDay>();
        foreach (var dayName in dayNames)
        {
            if (!Enum.TryParse<WeekDay>(dayName, out var day) || !Enum.IsDefined(typeof(WeekDay), day))
            {
                throw new ArgumentException($"Invalid training day: {dayName}", nameof(selectedDays));
            }

            days.Add(new TrainingDay { DayName = day });
        }

        await using var transaction = await _context.Database.BeginTransactionAsync();
        var program = new TrainingProgram { Name = name.Trim() };
        _context.TrainingPrograms.Add(program);
        await _context.SaveChangesAsync();

        foreach (var day in days)
        {
            day.TrainingProgramId = program.Id;
        }

        _context.TrainingDays.AddRange(days);
        await _context.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    public async Task RecordCompletedWorkoutAsync(int trainingDayId, int durationMinutes)
    {
        if (durationMinutes <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(durationMinutes), "Duration must be greater than zero.");
        }

        var day = await _context.TrainingDays
            .AsNoTracking()
            .Include(trainingDay => trainingDay.Program)
            .Include(trainingDay => trainingDay.Exercises)
                .ThenInclude(trainingDayExercise => trainingDayExercise.Exercise)
                    .ThenInclude(exercise => exercise.MuscleGroup)
            .Include(trainingDay => trainingDay.Exercises)
                .ThenInclude(trainingDayExercise => trainingDayExercise.Sets)
            .FirstOrDefaultAsync(trainingDay => trainingDay.Id == trainingDayId);

        if (day == null)
        {
            throw new InvalidOperationException("The training day was not found.");
        }

        var exercises = day.Exercises.OrderBy(item => item.Order).ToList();
        var exerciseSummary = string.Join(Environment.NewLine, exercises.Select(exercise =>
        {
            var sets = exercise.Sets
                .OrderBy(set => set.Id)
                .Select((set, index) => $"Set {index + 1}: {set.Reps} reps × {set.Weight:0.##} kg")
                .ToList();
            return sets.Count == 0
                ? exercise.Exercise.Name
                : $"{exercise.Exercise.Name}: {string.Join(", ", sets)}";
        }));

        var totalWeightLifted = exercises
            .SelectMany(exercise => exercise.Sets)
            .Sum(set => set.Reps * set.Weight);

        _context.TrainingHistories.Add(new TrainingHistory
        {
            Date = DateTime.Now,
            MuscleGroups = string.Join(", ", exercises
                .Select(exercise => exercise.Exercise.MuscleGroup.Name)
                .Distinct()),
            ProgramName = day.Program.Name,
            TrainingDayName = GetDisplayDayName(day.DayName),
            ExerciseSummary = exerciseSummary,
            DurationMinutes = durationMinutes,
            TotalWeightLifted = (int)Math.Ceiling(totalWeightLifted)
        });

        await _context.SaveChangesAsync();
    }

}
