using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PixelFit.Data;
using PixelFit.Service;

namespace PixelFit
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            // Create the MAUI application.
            var builder = MauiApp.CreateBuilder();

            builder
                .UseMauiApp<App>()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                });

            builder.Services.AddMauiBlazorWebView();

            var dbPath = Path.Combine(FileSystem.AppDataDirectory, "pixelfit.db");

            builder.Services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlite($"Data Source={dbPath}"));
            builder.Services.AddScoped<LocalFoodService>();
            builder.Services.AddScoped<LocalTrainingService>();
            builder.Services.AddSingleton<HttpClient>();
            builder.Services.AddScoped<FoodProductLookupService>();

            builder.Services.AddBlazorWebViewDeveloperTools();
#if DEBUG
            //object value = builder.Logging.AddDebug();
#endif

            var app = builder.Build();

            using (var scope = app.Services.CreateScope())
            {
                var database = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                database.Database.EnsureCreated();
                UpgradeLocalDatabase(database);
                LocalTrainingService.EnsureExerciseCatalog(database);
            }

            return app;
        }

        private static void UpgradeLocalDatabase(ApplicationDbContext database)
        {
            var connection = database.Database.GetDbConnection();
            database.Database.OpenConnection();
            try
            {
                database.Database.ExecuteSqlRaw("PRAGMA foreign_keys = OFF;");
                using var transaction = database.Database.BeginTransaction();

                var createScript = database.Database.GenerateCreateScript()
                    .Replace("CREATE TABLE ", "CREATE TABLE IF NOT EXISTS ", StringComparison.OrdinalIgnoreCase)
                    .Replace("CREATE INDEX ", "CREATE INDEX IF NOT EXISTS ", StringComparison.OrdinalIgnoreCase);
                database.Database.ExecuteSqlRaw(createScript);

                RebuildWithoutUserId(database, "Meals", "\"MealType\", \"Date\"", "\"MealType\" TEXT NOT NULL, \"Date\" TEXT NOT NULL");
                EnsureFoodItemGramsColumn(database, connection);
                EnsureFoodItemBrandColumn(database, connection);
                EnsureFoodItemLoggedAtColumn(database, connection);
                EnsureCalorieGoalDateColumns(database, connection);
                EnsureFoodProductNutrientsColumn(database, connection);
                RebuildWithoutUserId(database, "TrainingPrograms", "\"Name\"", "\"Name\" TEXT NOT NULL");
                RebuildWithoutUserId(database, "TrainingHistories", "\"Date\", \"MuscleGroups\", \"TotalWeightLifted\", \"DurationMinutes\"", "\"Date\" TEXT NOT NULL, \"MuscleGroups\" TEXT NOT NULL, \"TotalWeightLifted\" INTEGER NOT NULL, \"DurationMinutes\" INTEGER NOT NULL, \"ProgramName\" TEXT NOT NULL DEFAULT '', \"TrainingDayName\" TEXT NOT NULL DEFAULT '', \"ExerciseSummary\" TEXT NOT NULL DEFAULT ''");
                EnsureTrainingHistoryColumns(database, connection);
                TranslateStoredDataToEnglish(database);
                RebuildWithoutUserId(database, "DailyNutritionSummaries", "\"Date\", \"TotalCalories\", \"RemainingCalories\", \"Protein\", \"Carbs\", \"Fat\", \"Fiber\"", "\"Date\" TEXT NOT NULL, \"TotalCalories\" INTEGER NOT NULL, \"RemainingCalories\" INTEGER NOT NULL, \"Protein\" REAL NOT NULL, \"Carbs\" REAL NOT NULL, \"Fat\" REAL NOT NULL, \"Fiber\" REAL NOT NULL");
                RebuildWithoutUserId(database, "WeightEntries", "\"Date\", \"Weight\"", "\"Date\" TEXT NOT NULL, \"Weight\" REAL NOT NULL");

                if (TableExists(connection, "UserProfiles"))
                {
                    database.Database.ExecuteSqlRaw("INSERT OR IGNORE INTO \"AppSettings\" (\"Id\", \"DailyCalorieGoal\") SELECT 1, \"DailyCalorieGoal\" FROM \"UserProfiles\" ORDER BY \"Id\" LIMIT 1;");
                    database.Database.ExecuteSqlRaw("DROP TABLE \"UserProfiles\";");
                }

                if (TableExists(connection, "Users"))
                {
                    database.Database.ExecuteSqlRaw("DROP TABLE \"Users\";");
                }

                transaction.Commit();
                database.Database.ExecuteSqlRaw("PRAGMA foreign_keys = ON;");
            }
            finally
            {
                database.Database.CloseConnection();
            }
        }

        private static void RebuildWithoutUserId(ApplicationDbContext database, string table, string columns, string definitions)
        {
            var connection = database.Database.GetDbConnection();
            if (!TableHasColumn(connection, table, "UserId"))
            {
                return;
            }

            var quotedColumns = "\"Id\", " + columns;
            var temporaryTable = $"__LocalUpgrade_{table}";
            database.Database.ExecuteSqlRaw($"CREATE TABLE \"{temporaryTable}\" AS SELECT {quotedColumns} FROM \"{table}\";");
            database.Database.ExecuteSqlRaw($"DROP TABLE \"{table}\";");
            database.Database.ExecuteSqlRaw($"CREATE TABLE \"{table}\" (\"Id\" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, {definitions});");
            database.Database.ExecuteSqlRaw($"INSERT INTO \"{table}\" ({quotedColumns}) SELECT {quotedColumns} FROM \"{temporaryTable}\";");
            database.Database.ExecuteSqlRaw($"DROP TABLE \"{temporaryTable}\";");
        }

        private static void EnsureFoodItemGramsColumn(ApplicationDbContext database, System.Data.Common.DbConnection connection)
        {
            if (TableExists(connection, "FoodItems") && !TableHasColumn(connection, "FoodItems", "Grams"))
            {
                database.Database.ExecuteSqlRaw("ALTER TABLE \"FoodItems\" ADD COLUMN \"Grams\" INTEGER NOT NULL DEFAULT 100;");
            }
        }

        private static void EnsureFoodItemBrandColumn(ApplicationDbContext database, System.Data.Common.DbConnection connection)
        {
            if (TableExists(connection, "FoodItems") && !TableHasColumn(connection, "FoodItems", "Brand"))
            {
                database.Database.ExecuteSqlRaw("ALTER TABLE \"FoodItems\" ADD COLUMN \"Brand\" TEXT NOT NULL DEFAULT '';");
            }
        }

        private static void EnsureFoodItemLoggedAtColumn(ApplicationDbContext database, System.Data.Common.DbConnection connection)
        {
            if (TableExists(connection, "FoodItems") && !TableHasColumn(connection, "FoodItems", "LoggedAt"))
            {
                database.Database.ExecuteSqlRaw("ALTER TABLE \"FoodItems\" ADD COLUMN \"LoggedAt\" TEXT NULL;");
            }
        }

        private static void EnsureCalorieGoalDateColumns(ApplicationDbContext database, System.Data.Common.DbConnection connection)
        {
            if (TableExists(connection, "AppSettings") && !TableHasColumn(connection, "AppSettings", "DailyCalorieGoalStartedAt"))
            {
                database.Database.ExecuteSqlRaw("ALTER TABLE \"AppSettings\" ADD COLUMN \"DailyCalorieGoalStartedAt\" TEXT NULL;");
            }

            if (TableExists(connection, "CalorieGoalHistories") && !TableHasColumn(connection, "CalorieGoalHistories", "StartedAt"))
            {
                database.Database.ExecuteSqlRaw("ALTER TABLE \"CalorieGoalHistories\" ADD COLUMN \"StartedAt\" TEXT NULL;");
            }
        }

        private static void EnsureFoodProductNutrientsColumn(ApplicationDbContext database, System.Data.Common.DbConnection connection)
        {
            if (TableExists(connection, "FoodProducts") && !TableHasColumn(connection, "FoodProducts", "AdditionalNutrientsJson"))
            {
                database.Database.ExecuteSqlRaw("ALTER TABLE \"FoodProducts\" ADD COLUMN \"AdditionalNutrientsJson\" TEXT NOT NULL DEFAULT '[]';");
            }

            if (TableExists(connection, "FoodProducts") && !TableHasColumn(connection, "FoodProducts", "KilojoulesPer100Grams"))
            {
                database.Database.ExecuteSqlRaw("ALTER TABLE \"FoodProducts\" ADD COLUMN \"KilojoulesPer100Grams\" REAL NULL;");
            }
        }

        private static void EnsureTrainingHistoryColumns(ApplicationDbContext database, System.Data.Common.DbConnection connection)
        {
            if (!TableHasColumn(connection, "TrainingHistories", "ProgramName"))
            {
                database.Database.ExecuteSqlRaw("ALTER TABLE \"TrainingHistories\" ADD COLUMN \"ProgramName\" TEXT NOT NULL DEFAULT ''; ");
            }

            if (!TableHasColumn(connection, "TrainingHistories", "TrainingDayName"))
            {
                database.Database.ExecuteSqlRaw("ALTER TABLE \"TrainingHistories\" ADD COLUMN \"TrainingDayName\" TEXT NOT NULL DEFAULT ''; ");
            }

            if (!TableHasColumn(connection, "TrainingHistories", "ExerciseSummary"))
            {
                database.Database.ExecuteSqlRaw("ALTER TABLE \"TrainingHistories\" ADD COLUMN \"ExerciseSummary\" TEXT NOT NULL DEFAULT ''; ");
            }
        }

        private static void TranslateStoredDataToEnglish(ApplicationDbContext database)
        {
            database.Database.ExecuteSqlRaw("UPDATE Meals SET MealType = CASE MealType WHEN 'Morgenmad' THEN 'Breakfast' WHEN 'Frokost' THEN 'Lunch' WHEN 'Aftensmad' THEN 'Dinner' ELSE MealType END;");
            database.Database.ExecuteSqlRaw("UPDATE MuscleGroups SET Name = CASE Name WHEN 'Bryst' THEN 'Chest' WHEN 'Ryg' THEN 'Back' WHEN 'Skuldre' THEN 'Shoulders' WHEN 'Ben' THEN 'Legs' WHEN 'Mave' THEN 'Abs' WHEN 'Underarme' THEN 'Forearms' WHEN 'Nakke' THEN 'Neck' WHEN 'Lægge' THEN 'Calves' WHEN 'Balder' THEN 'Glutes' ELSE Name END;");
            database.Database.ExecuteSqlRaw("UPDATE TrainingHistories SET TrainingDayName = CASE TrainingDayName WHEN 'Mandag' THEN 'Monday' WHEN 'Tirsdag' THEN 'Tuesday' WHEN 'Onsdag' THEN 'Wednesday' WHEN 'Torsdag' THEN 'Thursday' WHEN 'Fredag' THEN 'Friday' WHEN 'Loerdag' THEN 'Saturday' WHEN 'Lørdag' THEN 'Saturday' WHEN 'Soendag' THEN 'Sunday' WHEN 'Søndag' THEN 'Sunday' ELSE TrainingDayName END;");
            database.Database.ExecuteSqlRaw("UPDATE TrainingHistories SET MuscleGroups = REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(MuscleGroups, 'Bryst', 'Chest'), 'Ryg', 'Back'), 'Skuldre', 'Shoulders'), 'Ben', 'Legs'), 'Mave', 'Abs'), 'Underarme', 'Forearms'), 'Nakke', 'Neck'), 'Lægge', 'Calves'), 'Balder', 'Glutes');");
            database.Database.ExecuteSqlRaw("UPDATE TrainingHistories SET ExerciseSummary = REPLACE(ExerciseSummary, 'Sæt ', 'Set ');");
        }

        private static bool TableExists(System.Data.Common.DbConnection connection, string table)
        {
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT 1 FROM sqlite_master WHERE type = 'table' AND name = $name;";
            var parameter = command.CreateParameter();
            parameter.ParameterName = "$name";
            parameter.Value = table;
            command.Parameters.Add(parameter);
            return command.ExecuteScalar() != null;
        }

        private static bool TableHasColumn(System.Data.Common.DbConnection connection, string table, string column)
        {
            if (!TableExists(connection, table))
            {
                return false;
            }

            using var command = connection.CreateCommand();
            command.CommandText = $"PRAGMA table_info(\"{table}\");";
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                if (string.Equals(reader.GetString(1), column, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
