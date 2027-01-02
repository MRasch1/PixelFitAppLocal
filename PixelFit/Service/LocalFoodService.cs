using Microsoft.EntityFrameworkCore;
using PixelFit.Data;
using PixelFit.DTOS.Food;
using PixelFit_Local.Models;

namespace PixelFit.Service
{
    /// <summary>
    /// Service for handling local storage of food/meal data using EF Core with SQLite.
    /// This wraps the existing models and provides CRUD operations that work locally.
    /// </summary>
    public class LocalFoodService
    {
        private readonly ApplicationDbContext _context;

        public LocalFoodService(ApplicationDbContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Gets locally stored meals, paginated.
        /// </summary>
        public async Task<List<Meal>> GetMealsAsync(int page = 1, int pageSize = 20)
        {
            return await _context.Meals
                .OrderByDescending(m => m.Date)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
        }

        /// <summary>
        /// Gets all food items for a specific meal.
        /// </summary>
        public async Task<List<FoodItem>> GetFoodItemsAsync(int mealId)
        {
            return await _context.FoodItems
                .Where(fi => fi.MealId == mealId)
                .ToListAsync();
        }

        public async Task<List<FoodLogEntry>> GetFoodLogEntriesAsync(DateTime startDate, DateTime endDate, DateTime? goalStartedAt = null, DateTime? goalEndedAt = null)
        {
            var meals = await _context.Meals
                .AsNoTracking()
                .Include(meal => meal.Items)
                .Where(meal => meal.Date >= startDate.Date && meal.Date < endDate.Date.AddDays(1))
                .ToListAsync();

            var entries = meals.SelectMany(meal => meal.Items.Select(item => new FoodLogEntry
            {
                Id = item.Id,
                Name = item.Name,
                Brand = item.Brand,
                MealType = meal.MealType,
                EntryDate = item.LoggedAt?.Date ?? meal.Date.Date,
                Grams = item.Grams,
                Calories = item.Calories,
                LoggedAt = item.LoggedAt ?? (meal.Date.TimeOfDay == TimeSpan.Zero ? null : meal.Date)
            }));

            return entries.Where(entry =>
                (!goalStartedAt.HasValue || (entry.LoggedAt.HasValue
                    ? entry.LoggedAt.Value >= goalStartedAt.Value
                    : entry.EntryDate.Date >= goalStartedAt.Value.Date)) &&
                (!goalEndedAt.HasValue || (entry.LoggedAt.HasValue
                    ? entry.LoggedAt.Value < goalEndedAt.Value
                    : entry.EntryDate.Date <= goalEndedAt.Value.Date)))
                .ToList();
        }

        public async Task<List<FoodProduct>> GetFoodProductsAsync()
        {
            return await _context.FoodProducts
                .AsNoTracking()
                .Include(product => product.Ingredients)
                .OrderBy(product => product.Name)
                .ThenBy(product => product.Brand)
                .ToListAsync();
        }

        public async Task<bool> DeleteFoodProductAsync(int productId)
        {
            var product = await _context.FoodProducts
                .Include(item => item.Ingredients)
                .FirstOrDefaultAsync(item => item.Id == productId);
            if (product is null)
            {
                return false;
            }

            _context.FoodProducts.Remove(product);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<FoodProduct> AddFoodProductAsync(FoodProduct product)
        {
            ValidateFoodProduct(product);
            product.Name = product.Name.Trim();
            product.Brand = product.Brand.Trim();
            product.AdditionalNutrients = product.AdditionalNutrients.Select(nutrient => new FoodProductNutrient
            {
                Name = nutrient.Name.Trim(),
                AmountPer100Grams = nutrient.AmountPer100Grams,
                Unit = nutrient.Unit.Trim()
            }).ToList();
            foreach (var ingredient in product.Ingredients)
            {
                ingredient.Name = ingredient.Name.Trim();
            }

            _context.FoodProducts.Add(product);
            await _context.SaveChangesAsync();
            return product;
        }

        public async Task AddFoodProductToMealAsync(string mealType, int productId, int grams)
        {
            if (grams <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(grams), "The quantity must be greater than zero grams.");
            }

            var product = await _context.FoodProducts
                .AsNoTracking()
                .FirstOrDefaultAsync(item => item.Id == productId);
            if (product == null)
            {
                throw new InvalidOperationException("The selected product was not found.");
            }

            var scale = grams / 100.0;
            await AddMealAsync(mealType, new CreateFoodItemRequest
            {
                Name = product.Name,
                Brand = product.Brand,
                Grams = grams,
                Calories = (int)Math.Round(product.CaloriesPer100Grams * scale, MidpointRounding.AwayFromZero),
                Fat = product.FatPer100Grams * scale,
                Carbs = product.CarbsPer100Grams * scale,
                Protein = product.ProteinPer100Grams * scale,
                Fiber = (product.FiberPer100Grams ?? 0) * scale
            });
        }

        private static void ValidateFoodProduct(FoodProduct product)
        {
            ArgumentNullException.ThrowIfNull(product);
            if (string.IsNullOrWhiteSpace(product.Name))
            {
                throw new ArgumentException("Enter a product name.", nameof(product));
            }

            if (product.CaloriesPer100Grams < 0 || !double.IsFinite(product.FatPer100Grams) || product.FatPer100Grams < 0 ||
                !double.IsFinite(product.CarbsPer100Grams) || product.CarbsPer100Grams < 0 ||
                !double.IsFinite(product.ProteinPer100Grams) || product.ProteinPer100Grams < 0 ||
                (product.FiberPer100Grams.HasValue && (!double.IsFinite(product.FiberPer100Grams.Value) || product.FiberPer100Grams.Value < 0)))
            {
                throw new ArgumentOutOfRangeException(nameof(product), "Nutrition values cannot be negative or invalid.");
            }

            if (product.AdditionalNutrients.Any(nutrient => string.IsNullOrWhiteSpace(nutrient.Name) ||
                !double.IsFinite(nutrient.AmountPer100Grams) || nutrient.AmountPer100Grams < 0 || string.IsNullOrWhiteSpace(nutrient.Unit)))
            {
                throw new ArgumentException("Each additional nutrient must have a name, a valid amount, and a unit.", nameof(product));
            }

            if (product.Ingredients.Any(ingredient => string.IsNullOrWhiteSpace(ingredient.Name) || ingredient.Grams <= 0))
            {
                throw new ArgumentException("Each ingredient must have a name and a quantity greater than zero grams.", nameof(product));
            }
        }

        /// <summary>
        /// Creates a new meal with its food items.
        /// </summary>
        public async Task AddMealAsync(string mealType, CreateFoodItemRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Name))
            {
                throw new ArgumentException("Enter a food item name.", nameof(request));
            }

            if (request.Grams <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(request), "The quantity must be greater than zero grams.");
            }

            if (request.Calories < 0 || request.Protein < 0 || request.Carbs < 0 || request.Fat < 0 || request.Fiber < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(request), "Calories and nutrients cannot be negative.");
            }

            var today = DateTime.Today;
            var meal = await _context.Meals
                .FirstOrDefaultAsync(m => m.MealType == mealType
                    && m.Date.Date == today);

            if (meal == null)
            {
                meal = new Meal
                {
                    MealType = mealType,
                    Date = today
                };
                _context.Meals.Add(meal);
                await _context.SaveChangesAsync();
            }

            _context.FoodItems.Add(new FoodItem
            {
                MealId = meal.Id,
                Name = request.Name.Trim(),
                Brand = request.Brand.Trim(),
                Grams = request.Grams,
                LoggedAt = DateTime.Now,
                Calories = request.Calories,
                Protein = request.Protein,
                Carbs = request.Carbs,
                Fat = request.Fat,
                Fiber = request.Fiber
            });

            await _context.SaveChangesAsync();
        }

        public async Task<Meal> CreateMealAsync(Meal meal, List<FoodItem> items)
        {
            _context.Meals.Add(meal);
            
            // Add all food items to the context
            foreach (var item in items)
            {
                _context.FoodItems.Add(item);
            }

            await _context.SaveChangesAsync();
            return meal;
        }

        /// <summary>
        /// Updates an existing meal and its food items.
        /// </summary>
        public async Task<Meal> UpdateMealAsync(Meal meal, List<FoodItem> items)
        {
            // Find the existing meal by ID
            var existingMeal = await _context.Meals.FindAsync(meal.Id);
            
            if (existingMeal != null)
            {
                // Update the main meal properties
                existingMeal.MealType = meal.MealType;
                existingMeal.Date = meal.Date;

                // Handle food items - either update existing or add new ones
                var existingItems = _context.FoodItems.Where(fi => fi.MealId == meal.Id).ToList();
                
                foreach (var item in items)
                {
                    var matchingItem = existingItems.FirstOrDefault(i => i.Name == item.Name);
                    
                    if (matchingItem != null)
                    {
                        // Update the existing item
                        matchingItem.Grams = item.Grams;
                        matchingItem.Calories = item.Calories;
                        matchingItem.Protein = item.Protein;
                        matchingItem.Carbs = item.Carbs;
                        matchingItem.Fat = item.Fat;
                        matchingItem.Fiber = item.Fiber;
                    }
                    else
                    {
                        // Add a new food item
                        _context.FoodItems.Add(item);
                    }
                }

                await _context.SaveChangesAsync();
                return existingMeal;
            }

            return meal;
        }

        /// <summary>
        /// Deletes a meal and all its associated food items.
        /// </summary>
        public async Task DeleteMealAsync(int mealId)
        {
            var meal = await _context.Meals.FindAsync(mealId);
            if (meal != null)
            {
                // Remove the meal
                _context.Meals.Remove(meal);

                // Remove all associated food items
                var foodItems = _context.FoodItems.Where(fi => fi.MealId == meal.Id).ToList();
                foreach (var item in foodItems)
                {
                    _context.FoodItems.Remove(item);
                }

                await _context.SaveChangesAsync();
            }
        }

        /// <summary>
        /// Gets the total calories for a specific date.
        /// </summary>
        public async Task<int> GetTotalCaloriesAsync(DateTime date)
        {
            var meals = await _context.Meals
                .Where(m => m.Date.Date == date.Date)
                .ToListAsync();

            int totalCalories = 0;
            foreach (var meal in meals)
            {
                var items = await GetFoodItemsAsync(meal.Id);
                foreach (var item in items)
                {
                    totalCalories += item.Calories;
                }
            }

            return totalCalories;
        }

        /// <summary>
        /// Gets all unique meal types available.
        /// </summary>
        public async Task<List<string>> GetMealTypesAsync()
        {
            var meals = await _context.Meals.ToListAsync();
            return meals.Select(m => m.MealType).Distinct().ToList();
        }

        /// <summary>
        /// Gets the most recent locally stored meal.
        /// </summary>
        public async Task<Meal?> GetLatestMealAsync()
        {
            var meal = await _context.Meals
                .OrderByDescending(m => m.Date)
                .FirstOrDefaultAsync();

            if (meal != null)
            {
                // Load the associated food items
                var items = await GetFoodItemsAsync(meal.Id);
                meal.Items = items;
            }

            return meal;
        }

        /// <summary>
        /// Gets all meals for a specific date range.
        /// </summary>
        public async Task<List<Meal>> GetMealsByDateRangeAsync(DateTime startDate, DateTime endDate)
        {
            var meals = await _context.Meals
                .Where(m => m.Date >= startDate && m.Date <= endDate)
                .OrderByDescending(m => m.Date)
                .ToListAsync();

            // Load food items for each meal
            foreach (var meal in meals)
            {
                var items = await GetFoodItemsAsync(meal.Id);
                meal.Items = items;
            }

            return meals;
        }

        /// <summary>
        /// Gets all food items across all meals.
        /// </summary>
        public async Task<List<FoodItem>> GetAllFoodItemsAsync()
        {
            var items = await _context.FoodItems.ToListAsync();
            
            // Load the parent meal for each item
            foreach (var item in items)
            {
                var meal = await _context.Meals.FindAsync(item.MealId);
                if (meal != null)
                {
                    item.Meal = meal;
                }
            }

            return items;
        }

        /// <summary>
        /// Gets the number of locally stored meals.
        /// </summary>
        public async Task<int> GetMealCountAsync()
        {
            return await _context.Meals.CountAsync();
        }

        public async Task<DailyNutritionResponse> GetTodayNutritionAsync()
        {
            var meals = await _context.Meals
                .AsNoTracking()
                .Include(meal => meal.Items)
                .Where(meal => meal.Date.Date == DateTime.Today)
                .OrderBy(meal => meal.Id)
                .ToListAsync();
            var goal = await GetDailyCalorieGoalAsync();
            var goalStartedAt = await GetDailyCalorieGoalStartedAtAsync();
            if (goalStartedAt.HasValue)
            {
                foreach (var meal in meals)
                {
                    meal.Items = meal.Items.Where(item => item.LoggedAt.HasValue
                        ? item.LoggedAt.Value >= goalStartedAt.Value
                        : meal.Date.Date >= goalStartedAt.Value.Date).ToList();
                }
            }

            var foodItems = meals.SelectMany(meal => meal.Items).ToList();
            var totalCalories = foodItems.Sum(item => item.Calories);

            return new DailyNutritionResponse
            {
                Date = DateTime.Today,
                DailyCalorieGoal = goal,
                TotalCalories = totalCalories,
                RemainingCalories = goal - totalCalories,
                Protein = foodItems.Sum(item => item.Protein),
                Carbs = foodItems.Sum(item => item.Carbs),
                Fat = foodItems.Sum(item => item.Fat),
                Fiber = foodItems.Sum(item => item.Fiber),
                Meals = meals.Select(meal => new MealResponse
                {
                    Id = meal.Id,
                    MealType = meal.MealType,
                    Date = meal.Date,
                    Items = meal.Items.Select(item => new FoodItemResponse
                    {
                        Id = item.Id,
                        Name = item.Name,
                        Brand = item.Brand,
                        Grams = item.Grams,
                        Calories = item.Calories,
                        Protein = item.Protein,
                        Carbs = item.Carbs,
                        Fat = item.Fat,
                        Fiber = item.Fiber
                    }).ToList()
                }).ToList()
            };
        }

        public async Task SaveDailyCalorieGoalAsync(int calorieGoal, bool archiveCurrentGoal)
        {
            if (calorieGoal <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(calorieGoal), "The calorie goal must be greater than zero.");
            }

            var settings = await _context.AppSettings.FirstOrDefaultAsync();
            if (settings == null)
            {
                settings = new AppSettings();
                _context.AppSettings.Add(settings);
            }
            else if (settings.DailyCalorieGoal > 0)
            {
                if (!archiveCurrentGoal)
                {
                    throw new InvalidOperationException("Confirm that you want to replace the current calorie goal before saving.");
                }

                var replacedAt = DateTime.Now;
                _context.CalorieGoalHistories.Add(new CalorieGoalHistory
                {
                    DailyCalorieGoal = settings.DailyCalorieGoal,
                    StartedAt = settings.DailyCalorieGoalStartedAt,
                    ArchivedAt = replacedAt
                });
                settings.DailyCalorieGoalStartedAt = replacedAt;
            }
            else
            {
                settings.DailyCalorieGoalStartedAt = DateTime.Now;
            }

            settings.DailyCalorieGoal = calorieGoal;
            await _context.SaveChangesAsync();
        }

        public async Task<int?> GetSavedDailyCalorieGoalAsync()
        {
            var settings = await _context.AppSettings.AsNoTracking().FirstOrDefaultAsync();
            return settings?.DailyCalorieGoal > 0 ? settings.DailyCalorieGoal : null;
        }

        public async Task<int> GetDailyCalorieGoalAsync()
        {
            return await GetSavedDailyCalorieGoalAsync() ?? 2000;
        }

        public async Task<DateTime?> GetDailyCalorieGoalStartedAtAsync()
        {
            var settings = await _context.AppSettings.AsNoTracking().FirstOrDefaultAsync();
            return settings?.DailyCalorieGoalStartedAt;
        }

        public async Task<List<CalorieGoalHistory>> GetCalorieGoalHistoryAsync()
        {
            return await _context.CalorieGoalHistories
                .AsNoTracking()
                .OrderByDescending(item => item.ArchivedAt)
                .ToListAsync();
        }

        public async Task<bool> DeleteCalorieGoalHistoryAsync(int historyId)
        {
            var history = await _context.CalorieGoalHistories.FindAsync(historyId);
            if (history == null)
            {
                return false;
            }

            _context.CalorieGoalHistories.Remove(history);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> DeleteFoodItemAsync(int foodItemId)
        {
            var item = await _context.FoodItems.FindAsync(foodItemId);
            if (item == null)
            {
                return false;
            }

            var mealId = item.MealId;
            _context.FoodItems.Remove(item);
            await _context.SaveChangesAsync();

            if (!await _context.FoodItems.AnyAsync(food => food.MealId == mealId))
            {
                var meal = await _context.Meals.FindAsync(mealId);
                if (meal != null)
                {
                    _context.Meals.Remove(meal);
                    await _context.SaveChangesAsync();
                }
            }

            return true;
        }

    }
}