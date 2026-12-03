using System;
using System.Collections.Generic;
using System.Linq;
using AmiraFitness.Models;

namespace AmiraFitness.Services
{
    public sealed class ValidationException : Exception
    {
        public ValidationException(string message) : base(message)
        {
        }
    }

    public static class Limits
    {
        public const int MaxReps = 1000;
        public const decimal MaxWeightKg = 1000m;
        public const int MaxSetSeconds = 86400;
        public const int MaxNameLength = 100;
        public const int MaxGoalLength = 100;
        public const int MaxReminderLength = 100;
    }

    public static class Validation
    {
        public static void CheckStrengthSet(int reps, decimal weightKg)
        {
            if (reps < 0 || reps > Limits.MaxReps)
                throw new ValidationException($"Reps must be a whole number from 0 to {Limits.MaxReps}.");

            if (weightKg < 0 || weightKg > Limits.MaxWeightKg)
                throw new ValidationException($"Weight must be from 0 to {Limits.MaxWeightKg} kg.");

            decimal halfSteps = weightKg * 2m;
            if (halfSteps != decimal.Truncate(halfSteps))
                throw new ValidationException("Weight must be in steps of 0.5 kg.");

            if (reps == 0 && weightKg == 0m)
                throw new ValidationException("Enter reps or weight for this set.");
        }

        public static void CheckDifficulty(int rating)
        {
            if (rating < 0 || rating > 10)
                throw new ValidationException("Difficulty must be from 1 to 10, or left as not rated.");
        }

        public static void CheckSetDuration(int seconds)
        {
            if (seconds < 1 || seconds > Limits.MaxSetSeconds)
                throw new ValidationException("A set must last between 1 second and 24 hours.");
        }

        public static string CheckExerciseName(string name, IEnumerable<Exercise> existing)
        {
            string clean = (name ?? string.Empty).Trim();

            if (clean.Length < 1 || clean.Length > Limits.MaxNameLength)
                throw new ValidationException($"Exercise name must be 1 to {Limits.MaxNameLength} characters.");

            if (existing.Any(e => string.Equals(e.Name, clean, StringComparison.OrdinalIgnoreCase)))
                throw new ValidationException($"\"{clean}\" is already in your exercise library.");

            return clean;
        }

        public static string CleanText(string text, int maxLength, string fieldName, string defaultValue)
        {
            string clean = (text ?? string.Empty).Trim();
            if (clean.Length == 0)
                return defaultValue;
            if (clean.Length > maxLength)
                throw new ValidationException($"{fieldName} must be {maxLength} characters or fewer.");
            return clean;
        }
    }
}
