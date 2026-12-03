using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using AmiraFitness.Models;
using AmiraFitness.Services;

namespace AmiraFitness.UI
{
    public sealed class StartWorkoutDialog : Form
    {
        private readonly TextBox _name;
        private readonly TextBox _goal;

        public StartWorkoutDialog()
        {
            Theme.Configure(this, "Start a workout", 420, 310);

            Controls.Add(Theme.Title("Start a workout", 24, 18));
            Controls.Add(Theme.Muted("The clock starts when you save your first set.", 24, 62));

            Controls.Add(Theme.Muted("Workout name", 24, 100));
            _name = Theme.Input(24, 122, 372);
            _name.Text = "Workout";
            Controls.Add(_name);

            Controls.Add(Theme.Muted("Goal (optional)", 24, 158));
            _goal = Theme.Input(24, 180, 372);
            Controls.Add(_goal);

            Button start = Theme.Primary("Start workout", 372, 44);
            start.Location = new Point(24, 230);
            start.DialogResult = DialogResult.OK;
            Controls.Add(start);
            AcceptButton = start;
        }

        public string WorkoutName => _name.Text;

        public string Goal => _goal.Text;
    }

    // A set is either timed (Save set starts the timer) or typed (the user enters the duration).
    public sealed class SetDialog : Form
    {
        private readonly AppServices _svc;
        private readonly Guid? _workoutId;
        private readonly ComboBox _exercise;
        private readonly RadioButton _useTimer;
        private readonly RadioButton _enterDuration;
        private readonly Label _repsLabel;
        private readonly NumericUpDown _reps;
        private readonly Label _weightLabel;
        private readonly NumericUpDown _weight;
        private readonly Label _timedNote;
        private readonly Label _minutesLabel;
        private readonly NumericUpDown _minutes;
        private readonly Label _secondsLabel;
        private readonly NumericUpDown _seconds;
        private readonly ComboBox _rating;
        private readonly Button _save;

        public SetDialog(AppServices svc, Guid? workoutId, string heading)
        {
            _svc = svc;
            _workoutId = workoutId;
            Theme.Configure(this, heading, 440, 520);

            Controls.Add(Theme.Title(heading, 24, 18));
            Controls.Add(Theme.Muted(
                workoutId.HasValue ? "Saved to the current workout." : "Saved as its own activity.", 24, 62));

            Controls.Add(Theme.Muted("Exercise", 24, 96));
            _exercise = Theme.DropDown(24, 118, 392);
            foreach (string name in svc.Library.Exercises.Select(x => x.Name).OrderBy(n => n))
                _exercise.Items.Add(name);
            if (_exercise.Items.Count > 0)
                _exercise.SelectedIndex = 0;
            Controls.Add(_exercise);

            _useTimer = Theme.Radio("Use the timer", 24, 152, true);
            _enterDuration = Theme.Radio("Enter duration", 200, 152, false);
            Controls.Add(_useTimer);
            Controls.Add(_enterDuration);

            _repsLabel = Theme.Muted("Reps", 24, 188);
            Controls.Add(_repsLabel);
            _reps = Theme.Number(24, 210, 186);
            _reps.Maximum = Limits.MaxReps;
            Controls.Add(_reps);

            _weightLabel = Theme.Muted("Weight (kg)", 230, 188);
            Controls.Add(_weightLabel);
            _weight = Theme.Number(230, 210, 186);
            _weight.DecimalPlaces = 1;
            _weight.Increment = 0.5m;
            _weight.Maximum = Limits.MaxWeightKg;
            Controls.Add(_weight);

            _timedNote = Theme.Muted("Timed exercise. The timer measures the duration.", 24, 210);
            Controls.Add(_timedNote);

            _minutesLabel = Theme.Muted("Minutes", 24, 254);
            Controls.Add(_minutesLabel);
            _minutes = Theme.Number(24, 276, 186);
            _minutes.Maximum = 1440;
            Controls.Add(_minutes);

            _secondsLabel = Theme.Muted("Seconds", 230, 254);
            Controls.Add(_secondsLabel);
            _seconds = Theme.Number(230, 276, 186);
            _seconds.Maximum = 59;
            Controls.Add(_seconds);

            Controls.Add(Theme.Muted("Difficulty (optional, 1 to 10)", 24, 320));
            _rating = Theme.DropDown(24, 342, 392);
            _rating.Items.Add("Not rated");
            for (int i = 1; i <= 10; i++)
                _rating.Items.Add(i.ToString());
            _rating.SelectedIndex = 0;
            Controls.Add(_rating);

            _save = Theme.Primary("Save set and start timer", 392, 44);
            _save.Location = new Point(24, 396);
            _save.Click += (s, e) => Save();
            Controls.Add(_save);

            Button cancel = Theme.Secondary("Cancel", 392, 36);
            cancel.Location = new Point(24, 450);
            cancel.DialogResult = DialogResult.Cancel;
            Controls.Add(cancel);

            AcceptButton = _save;
            CancelButton = cancel;

            _exercise.SelectedIndexChanged += (s, e) => ApplyChoices();
            _useTimer.CheckedChanged += (s, e) => ApplyChoices();
            _enterDuration.CheckedChanged += (s, e) => ApplyChoices();
            ApplyChoices();
        }

        public SetResult Result { get; private set; }

        public string ExerciseName { get; private set; }

        // True when Save set started the timer, so the set still needs to be finished.
        public bool TimerStarted { get; private set; }

        private void ApplyChoices()
        {
            Exercise exercise = _svc.Library.Find(_exercise.Text);
            bool timedExercise = exercise != null && exercise.Type == ExerciseType.Timed;
            bool typedDuration = _enterDuration.Checked;

            // Reps and weight apply to strength exercises only.
            _repsLabel.Visible = _reps.Visible = !timedExercise;
            _weightLabel.Visible = _weight.Visible = !timedExercise;

            // Duration is typed, or timed, but not both.
            _minutesLabel.Visible = _minutes.Visible = typedDuration;
            _secondsLabel.Visible = _seconds.Visible = typedDuration;
            _timedNote.Visible = timedExercise && !typedDuration;

            _save.Text = typedDuration ? "Save set" : "Save set and start timer";
        }

        private void Save()
        {
            try
            {
                string name = _exercise.Text;
                int rating = _rating.SelectedIndex;   // index equals the rating value, 0 = not rated

                if (_enterDuration.Checked)
                {
                    int seconds = (int)_minutes.Value * 60 + (int)_seconds.Value;
                    Result = _svc.Activity.AddManualSet(
                        name, (int)_reps.Value, _weight.Value, seconds, rating, _workoutId);
                    TimerStarted = false;
                }
                else
                {
                    Result = _svc.Activity.StartSet(
                        name, (int)_reps.Value, _weight.Value, rating, _workoutId);
                    TimerStarted = true;
                }

                ExerciseName = name;
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (ValidationException ex)
            {
                MessageBox.Show(this, ex.Message, "Amira Fitness", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }

    // Shown after a quick log starts the timer, so the set can be finished. Closing the window
    // leaves the set running, and the home screen shows it with a Finish button.
    public sealed class ActiveSetDialog : Form
    {
        private readonly AppServices _svc;
        private readonly Label _clock;
        private readonly System.Windows.Forms.Timer _timer = new System.Windows.Forms.Timer { Interval = 1000 };

        public ActiveSetDialog(AppServices svc)
        {
            _svc = svc;
            ActivitySet running = svc.Activity.OpenSet;
            Theme.Configure(this, "Set running", 440, 300);

            Controls.Add(Theme.Caption("SET RUNNING", 24, 18));
            Controls.Add(Theme.Title(running == null ? "No set running" : running.ExerciseName, 24, 36));

            _clock = new Label
            {
                Text = "00:00:00",
                Font = Theme.ClockFont,
                ForeColor = Theme.TextPrimary,
                AutoSize = true,
                Location = new Point(24, 90)
            };
            Controls.Add(_clock);

            Button finish = Theme.Primary("Finish set", 392, 46);
            finish.Location = new Point(24, 196);
            finish.Click += (s, e) => Finish();
            Controls.Add(finish);

            Button cancelSet = Theme.Destructive("Cancel set (do not record)", 392, 34);
            cancelSet.Location = new Point(24, 250);
            cancelSet.Click += (s, e) => CancelSet();
            Controls.Add(cancelSet);

            _timer.Tick += (s, e) => UpdateClock();
            FormClosed += (s, e) => _timer.Stop();
            _timer.Start();
            UpdateClock();
        }

        private void UpdateClock()
        {
            TimeSpan elapsed = _svc.Activity.ElapsedOfOpenSet();
            _clock.Text = $"{(int)elapsed.TotalHours:00}:{elapsed.Minutes:00}:{elapsed.Seconds:00}";
        }

        private void Finish()
        {
            try
            {
                _svc.Activity.FinishSet();
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (ValidationException ex)
            {
                MessageBox.Show(this, ex.Message, "Amira Fitness", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void CancelSet()
        {
            if (MessageBox.Show(this, "Discard this set? It will not be recorded.", "Cancel set",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            _svc.Activity.CancelOpenSet();
            DialogResult = DialogResult.Cancel;
            Close();
        }
    }

    public sealed class WorkoutSummaryDialog : Form
    {
        public WorkoutSummaryDialog(AppServices svc, Workout workout)
        {
            Theme.Configure(this, "Workout summary", 560, 520);

            Controls.Add(Theme.Caption("WORKOUT SUMMARY", 24, 18));
            Controls.Add(Theme.Title(workout.Name, 24, 36));

            string details = workout.StartedAt.ToString("dddd dd MMM yyyy, HH:mm");
            if (!string.IsNullOrEmpty(workout.Goal))
                details += "   |   Goal: " + workout.Goal;
            Controls.Add(Theme.Muted(details, 24, 84));

            List<ActivitySet> sets = svc.Activity.SetsOf(workout.Id).Where(x => !x.IsOpen).ToList();
            decimal volume = sets.Sum(x => x.Volume);

            AddStat("Active time", $"{(int)(workout.ActiveSeconds / 60)} min", 24, 120);
            AddStat("Sets", sets.Count.ToString(), 200, 120);
            AddStat("Volume", $"{volume:0.#} kg", 376, 120);

            Controls.Add(Theme.Heading("By exercise", 24, 214));
            DataGridView grid = Theme.NewGrid();
            grid.Location = new Point(24, 246);
            grid.Size = new Size(512, 220);
            grid.Columns.Add("Exercise", "Exercise");
            grid.Columns.Add("Sets", "Sets");
            grid.Columns.Add("Best", "Best");
            grid.Columns.Add("Volume", "Volume");

            foreach (var group in sets.GroupBy(x => x.ExerciseName))
            {
                Exercise exercise = svc.Library.Find(group.Key);
                bool timed = exercise != null && exercise.Type == ExerciseType.Timed;

                string best;
                if (timed)
                    best = $"{group.Sum(x => x.DurationSeconds)} s total";
                else if (group.Max(x => x.WeightKg) > 0)
                    best = $"{group.Max(x => x.WeightKg):0.#} kg";
                else
                    best = $"{group.Max(x => x.Reps)} reps";

                grid.Rows.Add(group.Key, group.Count(), best, $"{group.Sum(x => x.Volume):0.#} kg");
            }
            Controls.Add(grid);

            Button close = Theme.Primary("Close", 512, 40);
            close.Location = new Point(24, 474);
            close.DialogResult = DialogResult.OK;
            Controls.Add(close);
            AcceptButton = close;
        }

        private void AddStat(string caption, string value, int x, int y)
        {
            Panel card = Theme.Card(x, y, 160, 74);
            card.Controls.Add(Theme.Muted(caption, 14, 10));
            card.Controls.Add(Theme.Heading(value, 14, 32));
            Controls.Add(card);
        }
    }
}
