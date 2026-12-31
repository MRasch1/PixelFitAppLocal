# PixelFit - Project Handoff Summary

## 1. Project Overview

PixelFit is a Danish fitness and nutrition Android application built with:

- .NET 8
- .NET MAUI
- MAUI Blazor Hybrid
- Razor components
- REST API communication using `HttpClient`
- Android secure storage for authentication
- A remote backend hosted at `https://pixelwebsiteapi.duckdns.org/`

The application is primarily in Danish. It allows users to:

- Register and log in
- View the current day's workout
- Create and manage training programs
- Assign exercises to training days
- Configure repetitions, weight, and rest periods
- Run a workout session
- Calculate and save calorie goals
- Record meals and food items
- View calories and macronutrients
- Log out

The project currently targets Android only:

- Target framework: `net8.0-android`
- Minimum Android API: 24
- Application ID: `com.companyname.pixelfit`
- Visual Studio solution contains one project

Main project file: `PixelFit/PixelFit.csproj`

## 2. Architecture

```text
Android MAUI application
		|
		| MAUI Blazor WebView
		v
Razor Components
		|
		| HttpClient + JWT Bearer token
		v
PixelFit REST API
https://pixelwebsiteapi.duckdns.org/
```

### Application startup

1. `MainApplication` creates the MAUI application.
2. `MauiProgram` registers MAUI, Blazor WebView, `HttpClient`, and `AuthService`.
3. `App` creates `MainPage`.
4. `MainPage` hosts the Blazor router.
5. `Routes.razor` selects the matching Razor page.
6. Pages render inside the shared `MainLayout`.

Relevant files:

- `PixelFit/MauiProgram.cs`
- `PixelFit/Platforms/Android/MainApplication.cs`
- `PixelFit/MainPage.xaml`
- `PixelFit/Components/Routes.razor`
- `PixelFit/Components/Layout/MainLayout.razor`

The layout wraps pages in:

```razor
<div class="pixel-app">
	@Body
</div>
```

The custom `NavMenu` exists but is not used by the application layout.

## 3. Authentication

### Registration

Endpoint:

```text
POST api/Users/register
```

Request fields:

```text
Email
Password
```

Registration validation in the UI:

- All fields must be completed
- Password must contain at least six characters
- Password and repeated password must match
- Success displays a popup and redirects to login

Implementation:

- `PixelFit/Service/AuthService.cs`
- `PixelFit/Components/Pages/OpretBruger.razor`

### Login

Endpoint:

```text
POST api/Auth/login
```

Request fields:

```text
Email
Password
```

The response contains a JWT:

```text
Token
```

After login:

- The token is stored in MAUI Secure Storage
- Storage key: `auth_token`
- The user is navigated to `/my-profil`

Implementation: `PixelFit/Components/Pages/LoginPage.razor`

### Authenticated API requests

After login, pages retrieve `auth_token` and set:

```text
Authorization: Bearer <token>
```

The header is assigned to the shared `HttpClient` before API calls.

When no token exists, protected pages generally redirect to `/login`.

Logout removes `auth_token` and navigates to `/login`.

There is no centralized authentication state or global authentication handler.

## 4. Routes and Screens

| Route | Purpose |
|---|---|
| `/` and `/login` | Login |
| `/opret-bruger` | Register |
| `/my-profil` | Main dashboard |
| `/traeningsprogrammer` | Training program list |
| `/opret-traeningsprogram` | Create a training program |
| `/training-program/{Id}` | Training program details |
| `/training-day/{Id}` | Training day details |
| `/training-day/{TrainingDayId}/muscle-group/{MuscleGroupId}` | Exercise selection |
| `/training-day-exercise/{Id}` | Configure exercise sets |
| `/workout/{TrainingDayId}` | Workout session |
| `/kalorier` | Calorie goal calculator |
| `/kost` | Daily nutrition overview |
| `/kost/tilfoej/{MealType}` | Add food to a meal |
| `/forgot-password` | UI link exists, but no route is implemented |
| `/vaegt` | Linked from profile, but no route is implemented |
| `/statistik` | Linked from profile, but no route is implemented |

## 5. Profile Dashboard

Route:

```text
/my-profil
```

The dashboard loads:

- Today's training by matching the current weekday to a training day
- Today's calorie goal
- Today's total calories
- Remaining calories
- Protein
- Carbs
- Fat
- Fibre
- Estimated workout duration

The estimated workout duration is calculated as:

- 45 seconds per set
- Sum of configured rest periods between sets
- 60 seconds between exercises
- Final result rounded up to minutes

The screen provides navigation to:

- Training programs
- Calorie calculator
- Nutrition
- Weight, currently not implemented
- Statistics, currently not implemented
- Logout

Implementation: `PixelFit/Components/Pages/MyProfilSite.razor`

## 6. Training Domain Model

Training data is organized hierarchically:

```text
TrainingProgram
  +-- TrainingDay
		+-- TrainingDayExercise
			  +-- ExerciseSet
```

### TrainingProgram

Fields:

```text
Id
Name
```

### TrainingDay

Fields:

```text
Id
TrainingProgramId
DayName
```

Supported day names include:

- Mandag
- Tirsdag
- Onsdag
- Torsdag
- Fredag
- Loerdag
- Soendag

The API/dashboard uses `Loerdag` and `Soendag` internally, while the UI converts these to `Lørdag` and `Søndag`.

### TrainingDayExercise

Fields:

```text
Id
TrainingDayId
ExerciseId
ExerciseName
ImageUrl
RestBetweenExercises
Order
```

### ExerciseSet

Fields:

```text
Id
TrainingDayExerciseId
Reps
Weight
RestBetweenSets
```

### Exercise

Fields:

```text
Id
Name
MuscleGroupId
MuscleGroupName
ImageUrl
```

DTO directory: `PixelFit/DTOS/Training`

## 7. Training Program Features

### Program list

Endpoint:

```text
GET api/TrainingPrograms
```

Displays:

- Program name
- Empty state if no programs exist
- Create program button
- Links to program details

Implementation: `PixelFit/Components/Pages/TrainingPrograms.razor`

### Create program

User enters:

- Program name
- One or more weekday selections

API calls:

```text
POST api/TrainingPrograms
POST api/TrainingDays
```

After success, the app opens the new program details page.

Implementation: `PixelFit/Components/Pages/CreateTrainingProgram.razor`

### Program details

Loads:

- Program name
- Days belonging to the program
- Exercises belonging to each day
- Sets belonging to each exercise

Also supports:

- Opening a training day
- Deleting the complete training program

Delete endpoint:

```text
DELETE api/TrainingPrograms/{Id}
```

Implementation: `PixelFit/Components/Pages/TrainingProgramDetails.razor`

## 8. Training Day and Exercise Management

A training day page loads:

- Day name
- Exercises assigned to the day
- Available muscle groups
- Links for configuring each assigned exercise
- Links for browsing exercises by muscle group

Endpoints:

```text
GET api/TrainingDayExercises/day/{TrainingDayId}
GET api/MuscleGroups
```

Implementation: `PixelFit/Components/Pages/TrainingDayDetails.razor`

### Exercise selection

A muscle-group page lists:

- Muscle group name
- Exercises in that muscle group
- Which exercises are already assigned to the day

Endpoints:

```text
GET api/MuscleGroups
GET api/Exercises/muscle-group/{MuscleGroupId}
GET api/TrainingDayExercises/day/{TrainingDayId}
POST api/TrainingDayExercises
DELETE api/TrainingDayExercises/{Id}
```

New exercises receive:

- `RestBetweenExercises = 120` seconds
- Automatically calculated order
- The current training-day ID
- The selected exercise ID

Implementation: `PixelFit/Components/Pages/MuscleGroupExercises.razor`

## 9. Exercise Set Configuration

Route:

```text
/training-day-exercise/{Id}
```

The ID represents a `TrainingDayExercise`, not a base exercise.

The page loads:

- Exercise name
- Exercise image
- Existing sets
- Associated training day

Users can:

- Add sets
- Delete persisted sets
- Edit reps
- Edit weight
- Increase or decrease rest in 15-second increments
- Clamp rest to 0-3600 seconds
- Save new sets
- Update existing sets

Validation limits:

- Reps: 1-100
- Weight: 0-1000
- Rest: 0-3600 seconds
- At least one set must exist

API operations:

```text
GET api/ExerciseSets/exercise/{TrainingDayExerciseId}
POST api/ExerciseSets
PUT api/ExerciseSets/{SetId}
DELETE api/ExerciseSets/{SetId}
```

Implementation: `PixelFit/Components/Pages/ExerciseSetup.razor`

## 10. Workout Session

Route:

```text
/workout/{TrainingDayId}
```

The workout page:

- Finds the selected training day
- Loads ordered exercises
- Loads sets for every exercise
- Tracks the current exercise
- Tracks the current set
- Shows set completion progress
- Shows exercise progress
- Has a 180 ms button delay for a smoother interaction
- Shows completion when the last set of the last exercise is reached

Set display includes:

- Reps
- Weight
- Rest period
- Set number
- Set dot state for completed, active, or upcoming sets

The page does not appear to persist completed-set or completed-workout records. It is a local guided workout state.

Implementation: `PixelFit/Components/Pages/WorkoutSession.razor`

## 11. Calorie Calculator

Route:

```text
/kalorier
```

User inputs:

- Gender
- Age
- Height
- Weight
- Activity level

Activity levels:

```text
1.200
1.375
1.550
1.725
1.900
```

BMR formula:

### Male

```text
(10 x weight) + (6.25 x height) - (5 x age) + 5
```

### Female

```text
(10 x weight) + (6.25 x height) - (5 x age) - 161
```

Maintenance calories:

```text
BMR x activity level
```

Available goals:

- Maintenance: maintenance calories
- Weight loss: maintenance minus 500, minimum 1200
- Muscle gain: maintenance plus 200
- Bulk: maintenance plus 400

The selected goal is saved using:

```text
PUT api/UserProfile/me
```

The saved payload contains:

- Gender
- Age
- Height
- Weight
- ActivityLevel
- BMR
- TDEE
- DailyCalorieGoal

Implementation: `PixelFit/Components/Pages/Calories.razor`

## 12. Nutrition and Food Tracking

### Daily nutrition

Route:

```text
/kost
```

Endpoint:

```text
GET api/Nutrition/today
```

Response fields:

```text
Date
DailyCalorieGoal
TotalCalories
RemainingCalories
Protein
Carbs
Fat
Fiber
Meals
```

The UI categorizes food into:

- Morgenmad
- Frokost
- Aftensmad
- Snack

Features:

- Progress bar for consumed calories
- Calories remaining
- Total macro display
- Food grouped by meal type
- Total calories per meal type
- Delete individual food items

Delete endpoint:

```text
DELETE api/Nutrition/food/{FoodItemId}
```

Implementation: `PixelFit/Components/Pages/Kost.razor`

### Add food

Route:

```text
/kost/tilfoej/{MealType}
```

User enters:

- Name
- Portion size in grams
- Calories for the entered portion
- Protein
- Carbs
- Fat
- Fibre

Validation:

- Name is required
- Calorie value cannot be negative
- Macronutrients cannot be negative
- Saves only after valid input

API endpoint:

```text
POST api/Nutrition/meals
```

Request fields:

```text
MealType
Date
Items
```

Implementation: `PixelFit/Components/Pages/AddFood.razor`

## 13. DTO Summary

Authentication DTOs:

- `LoginRequest`
- `LoginResponse`
- `RegisterRequest`
- `UserProfileResponse`

Food DTOs:

- `CreateFoodItemRequest`
- `CreateMealRequest`
- `DailyNutritionResponse`
- `FoodItemResponse`
- `MealResponse`

Training DTOs:

- `EditableExerciseSet`
- `ExerciseResponse`
- `ExerciseSetResponse`
- `MuscleGroupResponse`
- `TrainingDayExerciseResponse`
- `TrainingDayResponse`
- `TrainingProgramResponse`
- `WorkoutExercise`
- `ProgramDayViewModel`
- `ProgramExerciseViewModel`

DTO locations:

- `PixelFit/DTOS/Auth`
- `PixelFit/DTOS/Food`
- `PixelFit/DTOS/Training`

## 14. API Endpoint Inventory

Authentication:

```text
POST api/Users/register
POST api/Auth/login
```

Nutrition:

```text
GET api/Nutrition/today
POST api/Nutrition/meals
DELETE api/Nutrition/food/{FoodItemId}
```

User profile:

```text
GET api/UserProfile/me
PUT api/UserProfile/me
```

Training programs:

```text
GET api/TrainingPrograms
POST api/TrainingPrograms
DELETE api/TrainingPrograms/{Id}
```

Training days:

```text
POST api/TrainingDays
GET api/TrainingDays/program/{TrainingProgramId}
```

Muscle groups and exercises:

```text
GET api/MuscleGroups
GET api/Exercises/muscle-group/{MuscleGroupId}
```

Training-day exercises:

```text
GET api/TrainingDayExercises/day/{TrainingDayId}
POST api/TrainingDayExercises
DELETE api/TrainingDayExercises/{Id}
```

Sets:

```text
GET api/ExerciseSets/exercise/{TrainingDayExerciseId}
POST api/ExerciseSets
PUT api/ExerciseSets/{SetId}
DELETE api/ExerciseSets/{SetId}
```

## 15. UI and Styling

Most pages have a corresponding scoped CSS file:

```text
Components/Pages/<PageName>.razor
Components/Pages/<PageName>.razor.css
```

Styling includes:

- Full-page background images
- Dark overlays
- Card-based layouts
- Custom buttons
- Loading indicators
- Page-leaving animations
- Mobile-oriented widths and spacing
- PixelFit branding

Global CSS: `PixelFit/wwwroot/css/app.css`

Bootstrap is also referenced in `PixelFit/wwwroot/index.html`.

Assets include:

- PixelFit logo
- Food/nutrition images
- Workout backgrounds
- Training program backgrounds
- Exercise images
- Splash and application icon SVGs
- Open Sans font
- Android resources

## 16. Android Configuration

The manifest allows:

- Internet access
- Network state access
- Cleartext HTTP traffic
- Application backup
- Custom app/splash icon

Manifest: `PixelFit/Platforms/Android/AndroidManifest.xml`

The API uses HTTPS, so Android cleartext support is mostly permissive configuration.

`MainActivity`:

- Uses MAUI's splash theme
- Handles orientation and screen configuration changes
- Sets the status bar color to black

Implementation: `PixelFit/Platforms/Android/MainActivity.cs`

## 17. State and Persistence

Persistent state is currently limited to:

- `auth_token` in MAUI Secure Storage
- Data stored in the remote REST API

No local database, SQLite, cache layer, or global client-side application state exists.

Page state is recreated in Razor component fields on navigation and initialization.

Repeated API calls are used to assemble nested training data.

## 18. Known Incomplete or Stubbed Areas

- `/forgot-password` has a UI link but no implemented route
- `/vaegt` has a profile button but no implemented route
- `/statistik` has a profile button but no implemented route
- No test project or test files are present
- The custom `NavMenu` still contains template links for `counter` and `weather`, but those routes do not exist
- No global authentication redirect or interceptor exists
- Each page performs manual token retrieval and Bearer-header setup
- Weight and statistics functionality are not represented in this repository
- Workout completion does not appear to call an API or persist completion history
- There is no backend source in this repository; only the MAUI client and API contracts are included

## 19. Important Cross-File Conventions

When modifying the project, preserve these conventions:

- Razor components are in `PixelFit/Components/Pages`
- DTOs are under `PixelFit/DTOS`
- API calls are performed directly inside Razor components
- JWT handling is manual rather than centralized
- Navigation is managed through `NavigationManager`
- User-visible text is primarily Danish
- `<PageName>.razor.css` generally belongs to the matching Razor page
- Async operations use `SecureStorage.Default.GetAsync("auth_token")`
- Missing authentication normally redirects to `/login`
- API errors are commonly logged to the console and presented as Danish status messages
- Culture is globally set to invariant in `MauiProgram`
- UI names and internal API names for Saturday and Sunday can differ: `Loerdag`/`Lørdag` and `Soendag`/`Søndag`
