using System;
using System.Collections.Generic;
using System.Linq;
using AmiraFitness.Data;
using AmiraFitness.Models;

namespace AmiraFitness.Services
{
    public interface IClock
    {
        DateTime Now { get; }
    }

    public sealed class SystemClock : IClock
    {
        public DateTime Now => DateTime.Now;
    }

    public sealed class AppServices
    {
        public AppServices(AppData data, IDataStore store, IClock clock)
        {
            Clock = clock;
            Workouts = new WorkoutService(data, store, clock);
            Activity = new ActivityService(data, store, clock);
            Library = new LibraryService(data, store);
            Reminders = new ReminderService(data, store, clock);
            Progress = new ProgressService(data, clock);
        }

        public IClock Clock { get; }
        public WorkoutService Workouts { get; }
        public ActivityService Activity { get; }
        public LibraryService Library { get; }
        public ReminderService Reminders { get; }
        public ProgressService Progress { get; }
    }

    public sealed class SetResult
    {
        public SetResult(bool isNewPersonalRecord, decimal previousBest)
        {
            IsNewPersonalRecord = isNewPersonalRecord;
            PreviousBest = previousBest;
        }

        public bool IsNewPersonalRecord { get; }
        public decimal PreviousBest { get; }
    }

    public sealed class WorkoutService
    {
        private readonly AppData _data;
        private readonly IDataStore _store;
        private readonly IClock _clock;

        public WorkoutService(AppData data, IDataStore store, IClock clock)
        {
            _data = data;
            _store = store;
            _clock = clock;
        }

        public Workout Active => _data.Workouts.LastOrDefault(w => w.IsActive);

        public Workout Find(Guid id) => _data.Workouts.FirstOrDefault(w => w.Id == id);

        public Workout Start(string name, string goal)
        {
            if (Active != null)
                throw new ValidationException("A workout is already in progress. Finish or cancel it first.");

            var workout = new Workout
            {
                Name = Validation.CleanText(name, Limits.MaxNameLength, "Workout name", "Workout"),
                Goal = Validation.CleanText(goal, Limits.MaxGoalLength, "Goal", string.Empty),
                StartedAt = _clock.Now,
                ActiveSeconds = 0
            };
            _data.Workouts.Add(workout);
            Save();
            return workout;
        }

        // The workout clock: finished set time, plus the running set if it belongs to this workout.
        public TimeSpan ElapsedOf(Workout workout)
        {
            double seconds = workout.ActiveSeconds;
            ActivitySet running = _data.Sets.FirstOrDefault(x => x.IsOpen && x.WorkoutId == workout.Id);
            if (running != null)
                seconds += (_clock.Now - running.StartedAt).TotalSeconds;
            return TimeSpan.FromSeconds(seconds);
        }

        public Workout Finish()
        {
            Workout workout = Active ?? throw new ValidationException("No workout is in progress.");

            if (_data.Sets.Any(x => x.IsOpen && x.WorkoutId == workout.Id))
                throw new ValidationException("Finish the running set before finishing the workout.");

            if (workout.ActiveSeconds <= 0)
                throw new ValidationException("Save and finish at least one set before finishing the workout.");

            workout.EndedAt = _clock.Now;
            Save();
            return workout;
        }

        // Removes the workout and every set recorded in it, including a running set.
        public void Cancel()
        {
            Workout workout = Active ?? throw new ValidationException("No workout is in progress.");
            _data.Sets.RemoveAll(x => x.WorkoutId == workout.Id);
            _data.Workouts.Remove(workout);
            Save();
        }

        private void Save()
        {
            _store.Save(_data);
        }
    }

    public sealed class ActivityService
    {
        private readonly AppData _data;
        private readonly IDataStore _store;
        private readonly IClock _clock;

        public ActivityService(AppData data, IDataStore store, IClock clock)
        {
            _data = data;
            _store = store;
            _clock = clock;
        }

        // The one set that is currently running, if any.
        public ActivitySet OpenSet => _data.Sets.FirstOrDefault(x => x.IsOpen);

        // Save set: records the set and starts its timer.
        public SetResult StartSet(string exerciseName, int reps, decimal weightKg, int difficulty, Guid? workoutId)
        {
            if (OpenSet != null)
                throw new ValidationException("A set is already running. Finish it first.");

            Exercise exercise = _data.Exercises.FirstOrDefault(e => e.Name == exerciseName)
                ?? throw new ValidationException("Choose an exercise from the list.");

            Validation.CheckDifficulty(difficulty);

            bool isStrength = exercise.Type == ExerciseType.Strength;
            if (isStrength)
                Validation.CheckStrengthSet(reps, weightKg);

            if (workoutId.HasValue && !_data.Workouts.Any(w => w.Id == workoutId.Value && w.IsActive))
                throw new ValidationException("That workout is no longer in progress.");

            decimal previousBest = BestWeight(exercise.Name);
            bool isRecord = isStrength && previousBest > 0m && weightKg > previousBest;

            _data.Sets.Add(new ActivitySet
            {
                ExerciseName = exercise.Name,
                Reps = isStrength ? reps : 0,
                WeightKg = isStrength ? weightKg : 0m,
                Difficulty = difficulty,
                StartedAt = _clock.Now,
                EndedAt = null,
                WorkoutId = workoutId
            });
            _store.Save(_data);

            return new SetResult(isRecord, previousBest);
        }

        // Enter duration: records a finished set with a typed duration. The timer is not used.
        public SetResult AddManualSet(string exerciseName, int reps, decimal weightKg, int durationSeconds,
                                      int difficulty, Guid? workoutId)
        {
            if (OpenSet != null)
                throw new ValidationException("A set is already running. Finish it first.");

            Exercise exercise = _data.Exercises.FirstOrDefault(e => e.Name == exerciseName)
                ?? throw new ValidationException("Choose an exercise from the list.");

            Validation.CheckDifficulty(difficulty);
            Validation.CheckSetDuration(durationSeconds);

            bool isStrength = exercise.Type == ExerciseType.Strength;
            if (isStrength)
                Validation.CheckStrengthSet(reps, weightKg);

            if (workoutId.HasValue && !_data.Workouts.Any(w => w.Id == workoutId.Value && w.IsActive))
                throw new ValidationException("That workout is no longer in progress.");

            decimal previousBest = BestWeight(exercise.Name);
            bool isRecord = isStrength && previousBest > 0m && weightKg > previousBest;

            DateTime now = _clock.Now;
            _data.Sets.Add(new ActivitySet
            {
                ExerciseName = exercise.Name,
                Reps = isStrength ? reps : 0,
                WeightKg = isStrength ? weightKg : 0m,
                Difficulty = difficulty,
                StartedAt = now.AddSeconds(-durationSeconds),
                EndedAt = now,
                DurationSeconds = durationSeconds,
                WorkoutId = workoutId
            });

            if (workoutId.HasValue)
            {
                Workout workout = _data.Workouts.First(w => w.Id == workoutId.Value);
                workout.ActiveSeconds += durationSeconds;
            }

            _store.Save(_data);
            return new SetResult(isRecord, previousBest);
        }

        // Finish set: stops the timer, stores the duration, and adds it to the workout clock.
        public int FinishSet()
        {
            ActivitySet set = OpenSet ?? throw new ValidationException("No set is running.");

            DateTime now = _clock.Now;
            int seconds = Math.Max(1, (int)Math.Round((now - set.StartedAt).TotalSeconds));
            Validation.CheckSetDuration(seconds);

            set.EndedAt = now;
            set.DurationSeconds = seconds;

            if (set.WorkoutId.HasValue)
            {
                Workout workout = _data.Workouts.FirstOrDefault(w => w.Id == set.WorkoutId.Value);
                if (workout != null)
                    workout.ActiveSeconds += seconds;
            }

            _store.Save(_data);
            return seconds;
        }

        // Discards the running set without recording it.
        public void CancelOpenSet()
        {
            ActivitySet set = OpenSet ?? throw new ValidationException("No set is running.");
            _data.Sets.Remove(set);
            _store.Save(_data);
        }

        public TimeSpan ElapsedOfOpenSet()
        {
            ActivitySet set = OpenSet;
            return set == null ? TimeSpan.Zero : _clock.Now - set.StartedAt;
        }

        public IReadOnlyList<ActivitySet> SetsOf(Guid workoutId)
        {
            return _data.Sets
                .Where(x => x.WorkoutId == workoutId)
                .OrderBy(x => x.StartedAt)
                .ToList();
        }

        public decimal BestWeight(string exerciseName)
        {
            return _data.Sets
                .Where(x => !x.IsOpen && x.ExerciseName == exerciseName)
                .Select(x => x.WeightKg)
                .DefaultIfEmpty(0m)
                .Max();
        }
    }

    public sealed class LibraryService
    {
        private readonly AppData _data;
        private readonly IDataStore _store;

        public LibraryService(AppData data, IDataStore store)
        {
            _data = data;
            _store = store;
        }

        public IReadOnlyList<Exercise> Exercises => _data.Exercises;

        public Exercise Find(string name)
        {
            return _data.Exercises.FirstOrDefault(e => e.Name == name);
        }

        public Exercise AddCustom(string name, ExerciseType type)
        {
            string clean = Validation.CheckExerciseName(name, _data.Exercises);
            var exercise = new Exercise { Name = clean, Type = type, IsCustom = true };
            _data.Exercises.Add(exercise);
            _store.Save(_data);
            return exercise;
        }

        public void DeleteCustom(string name)
        {
            Exercise exercise = Find(name) ?? throw new ValidationException("Select an exercise to delete.");
            if (!exercise.IsCustom)
                throw new ValidationException("Preset exercises cannot be deleted.");

            _data.Exercises.Remove(exercise);
            _store.Save(_data);
        }
    }

    public sealed class ReminderService
    {
        private readonly AppData _data;
        private readonly IDataStore _store;
        private readonly IClock _clock;

        public ReminderService(AppData data, IDataStore store, IClock clock)
        {
            _data = data;
            _store = store;
            _clock = clock;
        }

        public IReadOnlyList<Reminder> All => _data.Reminders;

        public Reminder Add(int hour, int minute, string message)
        {
            if (hour < 0 || hour > 23 || minute < 0 || minute > 59)
                throw new ValidationException("Choose a valid time for the reminder.");

            var reminder = new Reminder
            {
                MinuteOfDay = hour * 60 + minute,
                Message = Validation.CleanText(message, Limits.MaxReminderLength, "Reminder message", "Time to train!")
            };
            _data.Reminders.Add(reminder);
            _store.Save(_data);
            return reminder;
        }

        public void Delete(Reminder reminder)
        {
            _data.Reminders.Remove(reminder);
            _store.Save(_data);
        }

        // Called on a timer. Returns reminders due this minute that have not fired today.
        public IReadOnlyList<Reminder> TakeDue()
        {
            DateTime now = _clock.Now;
            int minuteNow = now.Hour * 60 + now.Minute;
            var due = new List<Reminder>();

            foreach (Reminder reminder in _data.Reminders)
            {
                if (reminder.MinuteOfDay == minuteNow && reminder.LastShownOn?.Date != now.Date)
                {
                    reminder.LastShownOn = now.Date;
                    due.Add(reminder);
                }
            }

            if (due.Count > 0)
                _store.Save(_data);

            return due;
        }
    }

    public enum ProgressRange
    {
        Last7Days = 0,
        Last30Days = 1,
        Last90Days = 2,
        LastYear = 3,
        AllTime = 4
    }

    public enum ProgressMetric
    {
        MaxWeight = 0,
        TotalVolume = 1,
        TotalRepetitions = 2,
        TotalDuration = 3
    }

    public enum HistoryKind
    {
        Workout,
        QuickLog
    }

    public sealed class HistoryItem
    {
        public HistoryKind Kind { get; set; }
        public string Title { get; set; } = string.Empty;
        public DateTime Date { get; set; }
        public double Minutes { get; set; }
        public int SetCount { get; set; }
        public decimal Volume { get; set; }
        public Guid? WorkoutId { get; set; }
    }

    public sealed class ProgressPoint
    {
        public DateTime Date { get; set; }
        public double Value { get; set; }
    }

    public sealed class PeriodSummary
    {
        public int Sessions { get; set; }
        public double Minutes { get; set; }
        public decimal Volume { get; set; }
    }

    // Read-only queries for History and Progress. Only finished sets are counted.
    public sealed class ProgressService
    {
        private readonly AppData _data;
        private readonly IClock _clock;

        public ProgressService(AppData data, IClock clock)
        {
            _data = data;
            _clock = clock;
        }

        public IReadOnlyList<HistoryItem> History()
        {
            var items = new List<HistoryItem>();

            foreach (Workout workout in _data.Workouts.Where(x => !x.IsActive))
            {
                List<ActivitySet> sets = _data.Sets.Where(x => x.WorkoutId == workout.Id && !x.IsOpen).ToList();
                items.Add(new HistoryItem
                {
                    Kind = HistoryKind.Workout,
                    Title = workout.Name,
                    Date = workout.StartedAt,
                    Minutes = workout.ActiveSeconds / 60.0,
                    SetCount = sets.Count,
                    Volume = sets.Sum(x => x.Volume),
                    WorkoutId = workout.Id
                });
            }

            foreach (ActivitySet set in _data.Sets.Where(x => x.WorkoutId == null && !x.IsOpen))
            {
                items.Add(new HistoryItem
                {
                    Kind = HistoryKind.QuickLog,
                    Title = set.ExerciseName,
                    Date = set.StartedAt,
                    Minutes = set.DurationSeconds / 60.0,
                    SetCount = 1,
                    Volume = set.Volume
                });
            }

            return items.OrderByDescending(x => x.Date).ToList();
        }

        public IReadOnlyList<HistoryItem> Recent(int count)
        {
            return History().Take(count).ToList();
        }

        // One point per day that has finished sets for the exercise.
        public List<ProgressPoint> Series(string exerciseName, ProgressRange range, ProgressMetric metric)
        {
            DateTime? cutoff = CutoffFor(range);
            var points = new List<ProgressPoint>();

            var sets = _data.Sets.Where(x =>
                !x.IsOpen && x.ExerciseName == exerciseName && (!cutoff.HasValue || x.StartedAt >= cutoff.Value));

            foreach (var day in sets.GroupBy(x => x.StartedAt.Date).OrderBy(g => g.Key))
            {
                List<ActivitySet> daySets = day.ToList();
                double value;
                switch (metric)
                {
                    case ProgressMetric.MaxWeight:
                        value = (double)daySets.Max(x => x.WeightKg);
                        break;
                    case ProgressMetric.TotalVolume:
                        value = (double)daySets.Sum(x => x.Volume);
                        break;
                    case ProgressMetric.TotalRepetitions:
                        value = daySets.Sum(x => x.Reps);
                        break;
                    default:
                        value = daySets.Sum(x => x.DurationSeconds) / 60.0;
                        break;
                }
                points.Add(new ProgressPoint { Date = day.Key, Value = value });
            }

            return points;
        }

        public PeriodSummary Summarize(int days)
        {
            DateTime since = _clock.Now.AddDays(-days);
            List<Workout> finished = _data.Workouts
                .Where(x => !x.IsActive && x.StartedAt >= since)
                .ToList();

            return new PeriodSummary
            {
                Sessions = finished.Count,
                Minutes = finished.Sum(x => x.ActiveSeconds) / 60.0,
                Volume = _data.Sets.Where(x => !x.IsOpen && x.StartedAt >= since).Sum(x => x.Volume)
            };
        }

        private DateTime? CutoffFor(ProgressRange range)
        {
            DateTime now = _clock.Now;
            switch (range)
            {
                case ProgressRange.Last7Days: return now.AddDays(-7);
                case ProgressRange.Last30Days: return now.AddDays(-30);
                case ProgressRange.Last90Days: return now.AddDays(-90);
                case ProgressRange.LastYear: return now.AddYears(-1);
                default: return null;
            }
        }
    }
}
