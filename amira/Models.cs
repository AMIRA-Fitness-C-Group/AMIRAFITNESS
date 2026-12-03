using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace AmiraFitness.Models
{
    public enum ExerciseType
    {
        Strength = 0,   // reps and weight
        Timed = 1       // duration measured by the timer
    }

    public sealed class Exercise
    {
        public string Name { get; set; } = string.Empty;
        public ExerciseType Type { get; set; } = ExerciseType.Strength;
        public bool IsCustom { get; set; }
    }

    // A set starts when Save set is pressed and ends when it is finished.
    // WorkoutId is null for a quick log made outside a workout.
    public sealed class ActivitySet
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string ExerciseName { get; set; } = string.Empty;
        public int Reps { get; set; }
        public decimal WeightKg { get; set; }
        public int Difficulty { get; set; }              // 0 = not rated, otherwise 1 to 10
        public DateTime StartedAt { get; set; }
        public DateTime? EndedAt { get; set; }           // null while the set is running
        public int DurationSeconds { get; set; }         // set once the set is finished
        public Guid? WorkoutId { get; set; }

        [JsonIgnore]
        public bool IsOpen => EndedAt == null;

        [JsonIgnore]
        public decimal Volume => Reps * WeightKg;
    }

    // A workout is a container. Its clock is the total of its finished set durations.
    public sealed class Workout
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string Name { get; set; } = "Workout";
        public string Goal { get; set; } = string.Empty;
        public DateTime StartedAt { get; set; }
        public DateTime? EndedAt { get; set; }
        public double ActiveSeconds { get; set; }        // total of finished set durations

        [JsonIgnore]
        public bool IsActive => EndedAt == null;
    }

    public sealed class Reminder
    {
        public string Message { get; set; } = string.Empty;
        public int MinuteOfDay { get; set; }             // 0 to 1439
        public DateTime? LastShownOn { get; set; }

        [JsonIgnore]
        public string TimeText => TimeSpan.FromMinutes(MinuteOfDay).ToString(@"hh\:mm");

        public override string ToString() => $"Daily at {TimeText}: {Message}";
    }

    public sealed class AppData
    {
        public int SchemaVersion { get; set; } = 4;
        public List<Exercise> Exercises { get; set; } = new List<Exercise>();
        public List<Workout> Workouts { get; set; } = new List<Workout>();
        public List<ActivitySet> Sets { get; set; } = new List<ActivitySet>();
        public List<Reminder> Reminders { get; set; } = new List<Reminder>();

        public static AppData CreateDefault()
        {
            var data = new AppData();
            data.Exercises.AddRange(new[]
            {
                Preset("Bench Press", ExerciseType.Strength),
                Preset("Squat", ExerciseType.Strength),
                Preset("Deadlift", ExerciseType.Strength),
                Preset("Overhead Press", ExerciseType.Strength),
                Preset("Pull-up", ExerciseType.Strength),
                Preset("Push-up", ExerciseType.Strength),
                Preset("Plank", ExerciseType.Timed),
                Preset("Running", ExerciseType.Timed),
                Preset("Cycling", ExerciseType.Timed),
                Preset("Yoga", ExerciseType.Timed)
            });
            return data;
        }

        private static Exercise Preset(string name, ExerciseType type) =>
            new Exercise { Name = name, Type = type, IsCustom = false };
    }
}
