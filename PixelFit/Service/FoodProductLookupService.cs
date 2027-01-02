using System.Globalization;
using System.Net.Http.Headers;
using System.Text.Json;
using PixelFit_Local.Models;

namespace PixelFit.Service
{
    public class FoodProductLookupService
    {
        private readonly HttpClient _httpClient;

        public FoodProductLookupService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<FoodProduct?> FindByBarcodeAsync(string barcode, CancellationToken cancellationToken = default)
        {
            var normalizedBarcode = new string(barcode.Where(char.IsDigit).ToArray());
            if (normalizedBarcode.Length is < 8 or > 14)
            {
                throw new ArgumentException("Enter a valid product barcode.", nameof(barcode));
            }

            using var request = new HttpRequestMessage(
                HttpMethod.Get,
                $"https://world.openfoodfacts.org/api/v2/product/{normalizedBarcode}.json?fields=product_name,product_name_en,brands,nutriments");
            request.Headers.UserAgent.Add(new ProductInfoHeaderValue("PixelFit", "1.0"));

            using var response = await _httpClient.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
            var root = document.RootElement;
            if (!root.TryGetProperty("status", out var status) || status.GetInt32() != 1 ||
                !root.TryGetProperty("product", out var productData))
            {
                return null;
            }

            var name = GetString(productData, "product_name_en");
            if (string.IsNullOrWhiteSpace(name))
            {
                name = GetString(productData, "product_name");
            }

            if (string.IsNullOrWhiteSpace(name) || !productData.TryGetProperty("nutriments", out var nutriments))
            {
                return null;
            }

            var nutrients = ReadAdditionalNutrients(nutriments);
            var fiber = ReadNumber(nutriments, "fiber_100g");
            nutrients.RemoveAll(nutrient => nutrient.Name.Equals("Fiber", StringComparison.OrdinalIgnoreCase));

            return new FoodProduct
            {
                Name = name.Trim(),
                Brand = GetString(productData, "brands").Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? string.Empty,
                CaloriesPer100Grams = (int)Math.Round(ReadCalories(nutriments), MidpointRounding.AwayFromZero),
                KilojoulesPer100Grams = ReadKilojoules(nutriments),
                FatPer100Grams = ReadNumber(nutriments, "fat_100g"),
                CarbsPer100Grams = ReadNumber(nutriments, "carbohydrates_100g"),
                ProteinPer100Grams = ReadNumber(nutriments, "proteins_100g"),
                FiberPer100Grams = fiber,
                AdditionalNutrients = nutrients
            };
        }

        private static List<FoodProductNutrient> ReadAdditionalNutrients(JsonElement nutriments)
        {
            var ignored = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "energy-kcal_100g", "energy-kj_100g", "energy_100g", "fat_100g", "carbohydrates_100g", "proteins_100g", "fiber_100g"
            };
            var nutrients = new List<FoodProductNutrient>();
            foreach (var property in nutriments.EnumerateObject())
            {
                if (!property.Name.EndsWith("_100g", StringComparison.OrdinalIgnoreCase) || ignored.Contains(property.Name) ||
                    !TryReadNumber(property.Value, out var amount) || amount < 0 || !double.IsFinite(amount))
                {
                    continue;
                }

                var key = property.Name[..^5];
                var sourceUnit = GetString(nutriments, $"{key}_unit");
                var displayName = ToDisplayName(key);
                var unit = string.IsNullOrWhiteSpace(sourceUnit) ? GetDefaultUnit(displayName) : sourceUnit;
                amount = NormalizeMicronutrientAmount(displayName, amount, unit, out unit);
                nutrients.Add(new FoodProductNutrient
                {
                    Name = displayName,
                    AmountPer100Grams = amount,
                    Unit = unit
                });
            }

            return nutrients
                .GroupBy(nutrient => nutrient.Name, StringComparer.OrdinalIgnoreCase)
                .Select(group => group.First())
                .OrderBy(nutrient => nutrient.Name)
                .ToList();
        }

        private static double ReadCalories(JsonElement nutriments)
        {
            var calories = ReadNumber(nutriments, "energy-kcal_100g");
            if (calories > 0)
            {
                return calories;
            }

            return ReadKilojoules(nutriments) / 4.184;
        }

        private static double ReadKilojoules(JsonElement nutriments)
        {
            var kilojoules = ReadNumber(nutriments, "energy-kj_100g");
            return kilojoules > 0
                ? kilojoules
                : ReadNumber(nutriments, "energy_100g");
        }

        private static double ReadNumber(JsonElement element, string propertyName)
        {
            return element.TryGetProperty(propertyName, out var value) && TryReadNumber(value, out var number)
                ? number
                : 0;
        }

        private static bool TryReadNumber(JsonElement value, out double number)
        {
            number = 0;
            if (value.ValueKind == JsonValueKind.Number)
            {
                return value.TryGetDouble(out number);
            }

            return value.ValueKind == JsonValueKind.String &&
                double.TryParse(value.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out number);
        }

        private static string GetString(JsonElement element, string propertyName)
        {
            return element.TryGetProperty(propertyName, out var value) && value.ValueKind == JsonValueKind.String
                ? value.GetString() ?? string.Empty
                : string.Empty;
        }

        private static string ToDisplayName(string key)
        {
            var displayName = string.Join(' ', key.Split('-', StringSplitOptions.RemoveEmptyEntries)
                .Select(part => char.ToUpperInvariant(part[0]) + part[1..]));

            return displayName.ToLowerInvariant() switch
            {
                "saturated fat" or "saturates" => "Saturated Fat",
                "sugars" or "sugar" => "Sugars",
                "niacin" or "vitamin pp" or "nicotinic acid" => "Niacin (Vitamin B3)",
                "vitamin b6" => "Vitamin B6",
                "riboflavin" or "vitamin b2" => "Riboflavin (Vitamin B2)",
                "thiamin" or "vitamin b1" => "Thiamin (Vitamin B1)",
                "folates" or "folic acid" or "vitamin b9" => "Folic Acid (Vitamin B9)",
                "vitamin d" => "Vitamin D",
                "vitamin b12" => "Vitamin B12",
                _ => displayName
            };
        }

        private static string GetDefaultUnit(string nutrientName)
        {
            return nutrientName switch
            {
                "Niacin (Vitamin B3)" or "Iron" or "Vitamin B6" or "Riboflavin (Vitamin B2)" or "Thiamin (Vitamin B1)" => "mg",
                "Folic Acid (Vitamin B9)" or "Vitamin D" or "Vitamin B12" => "µg",
                _ => "g"
            };
        }

        private static double NormalizeMicronutrientAmount(string name, double amount, string sourceUnit, out string displayUnit)
        {
            displayUnit = name switch
            {
                "Niacin (Vitamin B3)" or "Iron" or "Vitamin B6" or "Riboflavin (Vitamin B2)" or "Thiamin (Vitamin B1)" => "mg",
                "Folic Acid (Vitamin B9)" or "Vitamin D" or "Vitamin B12" => "µg",
                _ => sourceUnit
            };

            var source = NormalizeUnit(sourceUnit);
            var target = NormalizeUnit(displayUnit);
            if (source == target)
            {
                return amount;
            }

            if (source == "g" && target == "mg")
            {
                return amount * 1000;
            }

            if (source == "g" && target == "µg")
            {
                return amount * 1_000_000;
            }

            if (source == "mg" && target == "µg")
            {
                return amount * 1000;
            }

            if (source == "µg" && target == "mg")
            {
                return amount / 1000;
            }

            if (source == "mg" && target == "g")
            {
                return amount / 1000;
            }

            if (source == "µg" && target == "g")
            {
                return amount / 1_000_000;
            }

            displayUnit = sourceUnit;
            return amount;
        }

        private static string NormalizeUnit(string unit)
        {
            var normalized = unit.Trim().ToLowerInvariant().Replace('μ', 'µ');
            return normalized switch
            {
                "ug" or "mcg" => "µg",
                "milligram" or "milligrams" => "mg",
                "microgram" or "micrograms" => "µg",
                "gram" or "grams" => "g",
                _ => normalized
            };
        }
    }
}
