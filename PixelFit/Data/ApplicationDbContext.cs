using Microsoft.EntityFrameworkCore;
using PixelFit_Local.Models;

namespace PixelFit.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<TrainingProgram> TrainingPrograms => Set<TrainingProgram>();
        public DbSet<DailyNutritionSummary> DailyNutritionSummaries => Set<DailyNutritionSummary>();
        public DbSet<Exercise> Exercises => Set<Exercise>();
        public DbSet<ExerciseSet> ExerciseSets => Set<ExerciseSet>();
        public DbSet<FoodItem> FoodItems => Set<FoodItem>();
        public DbSet<FoodProduct> FoodProducts => Set<FoodProduct>();
        public DbSet<FoodProductIngredient> FoodProductIngredients => Set<FoodProductIngredient>();
        public DbSet<Meal> Meals => Set<Meal>();
        public DbSet<MuscleGroup> MuscleGroups => Set<MuscleGroup>();
        public DbSet<TrainingDay> TrainingDays => Set<TrainingDay>();
        public DbSet<TrainingDayExercise> TrainingDayExercises => Set<TrainingDayExercise>();
        public DbSet<TrainingHistory> TrainingHistories => Set<TrainingHistory>();
        public DbSet<WeightEntry> WeightEntries => Set<WeightEntry>();
        public DbSet<AppSettings> AppSettings => Set<AppSettings>();
        public DbSet<CalorieGoalHistory> CalorieGoalHistories => Set<CalorieGoalHistory>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // FoodItem - belongs to a Meal
            modelBuilder.Entity<FoodItem>()
                .HasOne(fi => fi.Meal)
                .WithMany(m => m.Items)
                .HasForeignKey(fi => fi.MealId);

            modelBuilder.Entity<FoodProductIngredient>()
                .HasOne(ingredient => ingredient.FoodProduct)
                .WithMany(product => product.Ingredients)
                .HasForeignKey(ingredient => ingredient.FoodProductId)
                .OnDelete(DeleteBehavior.Cascade);

            // MuscleGroup - has many Exercises
            modelBuilder.Entity<MuscleGroup>()
                .HasMany(mg => mg.Exercises)
                .WithOne(e => e.MuscleGroup)
                .HasForeignKey(e => e.MuscleGroupId);

            // TrainingDay - belongs to a TrainingProgram and has Weekday enum
            modelBuilder.Entity<TrainingDay>()
                .HasOne(td => td.Program)
                .WithMany(program => program.Days)
                .HasForeignKey(td => td.TrainingProgramId);

            // TrainingDayExercise - links TrainingDay to Exercise
            modelBuilder.Entity<TrainingDayExercise>()
                .HasOne(tde => tde.TrainingDay)
                .WithMany(day => day.Exercises)
                .HasForeignKey(tde => tde.TrainingDayId);

            modelBuilder.Entity<TrainingDayExercise>()
                .HasOne(tde => tde.Exercise)
                .WithMany()
                .HasForeignKey(tde => tde.ExerciseId);

            // ExerciseSet - belongs to a TrainingDayExercise
            modelBuilder.Entity<ExerciseSet>()
                .HasOne(es => es.TrainingDayExercise)
                .WithMany(trainingDayExercise => trainingDayExercise.Sets)
                .HasForeignKey(es => es.TrainingDayExerciseId);

            modelBuilder.Entity<CalorieGoalHistory>()
                .Property(history => history.StartedAt)
                .IsRequired(false);
        }
    }
}