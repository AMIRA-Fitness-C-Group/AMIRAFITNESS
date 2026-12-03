using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using AmiraFitness.Models;
using AmiraFitness.Services;

namespace AmiraFitness.UI
{
    public sealed class MainForm : Form
    {
        private readonly AppServices _svc;
        private readonly string _startupNotice;
        private readonly System.Windows.Forms.Timer _clockTimer = new System.Windows.Forms.Timer { Interval = 1000 };
        private readonly System.Windows.Forms.Timer _reminderTimer = new System.Windows.Forms.Timer { Interval = 10000 };
        private readonly Panel _nav = new Panel { Dock = DockStyle.Left, Width = 190, BackColor = Theme.Surface };
        private readonly Panel _content = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Background, Padding = new Padding(28) };

        // Controls updated while a particular screen is showing.
        private Label _clockLabel;
        private Label _statusLabel;
        private Button _finishSetButton;
        private ProgressChart _chart;
        private ComboBox _cmbExercise;
        private ComboBox _cmbRange;
        private ComboBox _cmbMetric;
        private Label _lblWeek;
        private Label _lblMonth;

        public MainForm(AppServices services, string startupNotice)
        {
            _svc = services;
            _startupNotice = startupNotice;

            Text = "Amira Fitness";
            ClientSize = new Size(1000, 700);
            MinimumSize = new Size(960, 640);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Theme.Background;
            ForeColor = Theme.TextPrimary;
            Font = Theme.BodyFont;

            Controls.Add(_content);
            Controls.Add(_nav);
            BuildNav();

            _clockTimer.Tick += (s, e) => UpdateClock();
            _reminderTimer.Tick += (s, e) => CheckReminders();
            Shown += (s, e) => OnShown();
            FormClosed += (s, e) =>
            {
                _clockTimer.Stop();
                _reminderTimer.Stop();
            };

            ShowHome();
        }

        private void OnShown()
        {
            _clockTimer.Start();
            _reminderTimer.Start();

            if (!string.IsNullOrEmpty(_startupNotice))
            {
                MessageBox.Show(this, _startupNotice, "Amira Fitness",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        // ---------- Navigation and view switching ----------

        private void BuildNav()
        {
            _nav.Controls.Add(new Label
            {
                Text = "AMIRA\r\nFITNESS",
                ForeColor = Theme.Accent,
                Font = Theme.HeadingFont,
                AutoSize = true,
                Location = new Point(20, 24)
            });

            AddNavButton("Home", 92, ShowHome);
            AddNavButton("History", 136, ShowHistory);
            AddNavButton("Progress", 180, ShowProgress);
            AddNavButton("Exercises", 224, ShowExercises);
            AddNavButton("Reminders", 268, ShowReminders);
        }

        private void AddNavButton(string text, int y, Action show)
        {
            Button button = Theme.Nav(text, y);
            button.Click += (s, e) => RunSafely(show);
            _nav.Controls.Add(button);
        }

        private void ShowView(Func<Panel> build)
        {
            _clockLabel = null;
            _statusLabel = null;
            _finishSetButton = null;
            _chart = null;
            _cmbExercise = null;
            _cmbRange = null;
            _cmbMetric = null;
            _lblWeek = null;
            _lblMonth = null;

            Panel view = build();
            view.Dock = DockStyle.Fill;

            _content.SuspendLayout();
            _content.Controls.Clear();
            _content.Controls.Add(view);
            _content.ResumeLayout();
        }

        private void ShowHome() => ShowView(BuildHome);
        private void ShowHistory() => ShowView(BuildHistory);
        private void ShowProgress() => ShowView(BuildProgress);
        private void ShowExercises() => ShowView(BuildExercises);
        private void ShowReminders() => ShowView(BuildReminders);

        private void ShowActive()
        {
            if (_svc.Workouts.Active == null)
            {
                ShowHome();
                return;
            }
            ShowView(BuildActive);
        }

        // ---------- Home dashboard ----------

        private Panel BuildHome()
        {
            var page = new Panel { BackColor = Theme.Background };
            AddTitle(page, "Home dashboard", "AMIRA FITNESS");

            Panel hero = Theme.Card(0, 84, 706, 170);
            page.Controls.Add(hero);
            hero.Controls.Add(Theme.Heading("Ready to move?", 24, 18));
            hero.Controls.Add(Theme.Muted("Your fitness journey, one set at a time.", 24, 56));

            Workout active = _svc.Workouts.Active;
            if (active != null)
            {
                hero.Controls.Add(Theme.Muted("Workout in progress: " + active.Name, 24, 90));
                Button resume = Theme.Primary("Resume workout", 200, 40);
                resume.Location = new Point(24, 116);
                resume.Click += (s, e) => RunSafely(ShowActive);
                hero.Controls.Add(resume);
            }
            else
            {
                Button start = Theme.Primary("Start a workout", 658, 46);
                start.Location = new Point(24, 100);
                start.Click += (s, e) => RunSafely(StartWorkout);
                hero.Controls.Add(start);
            }

            ActivitySet quickSet = _svc.Activity.OpenSet;
            bool quickRunning = quickSet != null && quickSet.WorkoutId == null;

            Panel logCard = Theme.Card(0, 276, 343, 120);
            page.Controls.Add(logCard);
            if (quickRunning)
            {
                logCard.Controls.Add(Theme.Heading("Set running: " + quickSet.ExerciseName, 18, 14));
                logCard.Controls.Add(Theme.Muted("Finish it when you are done.", 18, 44));
                Button finish = Theme.Primary("Finish set", 140, 32);
                finish.Location = new Point(18, 74);
                finish.Click += (s, e) => RunSafely(FinishRunningSet);
                logCard.Controls.Add(finish);
            }
            else
            {
                logCard.Controls.Add(Theme.Heading("Log a set", 18, 14));
                logCard.Controls.Add(Theme.Muted("Record an exercise without starting a workout", 18, 44));
                Button quick = Theme.Secondary("Quick log", 140, 32);
                quick.Location = new Point(18, 74);
                quick.Click += (s, e) => RunSafely(QuickLog);
                logCard.Controls.Add(quick);
            }

            Panel historyCard = Theme.Card(363, 276, 343, 120);
            page.Controls.Add(historyCard);
            historyCard.Controls.Add(Theme.Heading("History", 18, 14));
            historyCard.Controls.Add(Theme.Muted("Review past workouts and logs", 18, 44));
            Button history = Theme.Secondary("Open history", 140, 32);
            history.Location = new Point(18, 74);
            history.Click += (s, e) => RunSafely(ShowHistory);
            historyCard.Controls.Add(history);

            page.Controls.Add(Theme.Heading("Recent activity", 0, 420));
            Panel list = Theme.Card(0, 452, 706, 184);
            page.Controls.Add(list);

            List<HistoryItem> recent = _svc.Progress.Recent(5).ToList();
            if (recent.Count == 0)
                list.Controls.Add(Theme.Muted("No activity yet. Start a workout or log a set.", 20, 20));

            for (int i = 0; i < recent.Count; i++)
            {
                HistoryItem item = recent[i];
                int y = 12 + i * 34;
                string title = item.Kind == HistoryKind.Workout ? item.Title : item.Title + "  (quick log)";
                list.Controls.Add(Theme.Body(title, 20, y));
                list.Controls.Add(Theme.Muted(Describe(item), 20, y + 16));
            }

            return page;
        }

        private static string Describe(HistoryItem item)
        {
            return item.Kind == HistoryKind.Workout
                ? $"{item.Date:dd MMM HH:mm}  |  {item.Minutes:0.0} min active  |  {item.SetCount} sets"
                : $"{item.Date:dd MMM HH:mm}  |  {item.Minutes:0.0} min  |  {item.Volume:0.#} kg";
        }

        // ---------- Workout flow ----------

        private void StartWorkout()
        {
            using (var dialog = new StartWorkoutDialog())
            {
                if (dialog.ShowDialog(this) != DialogResult.OK)
                    return;
                _svc.Workouts.Start(dialog.WorkoutName, dialog.Goal);
            }
            ShowActive();
        }

        private Panel BuildActive()
        {
            Workout w = _svc.Workouts.Active;
            ActivitySet running = _svc.Activity.OpenSet;
            bool setRunning = running != null && running.WorkoutId == w.Id;

            var page = new Panel { BackColor = Theme.Background };
            page.Controls.Add(Theme.Caption("ACTIVE WORKOUT", 0, 0));
            page.Controls.Add(Theme.Title(w.Name, 0, 18));

            _statusLabel = Theme.Body(
                setRunning ? "Set running: " + running.ExerciseName : "Waiting for a set. The clock runs while a set is running.",
                330, 30);
            _statusLabel.ForeColor = setRunning ? Theme.Accent : Theme.TextMuted;
            page.Controls.Add(_statusLabel);

            _clockLabel = new Label
            {
                Text = FormatElapsed(_svc.Workouts.ElapsedOf(w)),
                Font = Theme.ClockFont,
                ForeColor = Theme.TextPrimary,
                AutoSize = true,
                Location = new Point(0, 70)
            };
            page.Controls.Add(_clockLabel);

            if (!string.IsNullOrEmpty(w.Goal))
                page.Controls.Add(Theme.Muted("Goal: " + w.Goal, 0, 150));

            Button finishWorkout = Theme.Primary("Finish workout", 170, 38);
            finishWorkout.Location = new Point(0, 186);
            finishWorkout.Click += (s, e) => RunSafely(FinishWorkout);
            page.Controls.Add(finishWorkout);

            Button cancelWorkout = Theme.Destructive("Cancel workout", 150, 38);
            cancelWorkout.Location = new Point(180, 186);
            cancelWorkout.Click += (s, e) => RunSafely(CancelWorkout);
            page.Controls.Add(cancelWorkout);

            page.Controls.Add(Theme.Heading("Logged sets", 0, 244));

            DataGridView grid = Theme.NewGrid();
            grid.Location = new Point(0, 276);
            grid.Size = new Size(706, 220);
            grid.Columns.Add("Exercise", "Exercise");
            grid.Columns.Add("Set", "Set");
            grid.Columns.Add("Reps", "Reps");
            grid.Columns.Add("Weight", "Weight (kg)");
            grid.Columns.Add("Duration", "Duration (s)");
            grid.Columns.Add("Rating", "Difficulty");
            FillSetsGrid(grid, w.Id);
            page.Controls.Add(grid);

            if (setRunning)
            {
                _finishSetButton = Theme.Primary("Finish set   " + FormatElapsed(_svc.Activity.ElapsedOfOpenSet()), 540, 52);
                _finishSetButton.Location = new Point(0, 508);
                _finishSetButton.Font = Theme.HeadingFont;
                _finishSetButton.Click += (s, e) => RunSafely(FinishRunningSet);
                page.Controls.Add(_finishSetButton);

                Button cancelSet = Theme.Destructive("Cancel set", 154, 52);
                cancelSet.Location = new Point(552, 508);
                cancelSet.Click += (s, e) => RunSafely(CancelRunningSet);
                page.Controls.Add(cancelSet);
            }
            else
            {
                Button add = Theme.Primary("+  Save set", 706, 52);
                add.Location = new Point(0, 508);
                add.Font = Theme.HeadingFont;
                add.Click += (s, e) => RunSafely(AddSetToWorkout);
                page.Controls.Add(add);
            }

            return page;
        }

        private void FillSetsGrid(DataGridView grid, Guid workoutId)
        {
            grid.Rows.Clear();
            var counts = new Dictionary<string, int>();

            foreach (ActivitySet set in _svc.Activity.SetsOf(workoutId))
            {
                counts[set.ExerciseName] = counts.TryGetValue(set.ExerciseName, out int n) ? n + 1 : 1;

                Exercise exercise = _svc.Library.Find(set.ExerciseName);
                bool timed = exercise != null && exercise.Type == ExerciseType.Timed;

                grid.Rows.Add(
                    set.ExerciseName,
                    counts[set.ExerciseName],
                    timed ? "-" : set.Reps.ToString(),
                    timed ? "-" : set.WeightKg.ToString("0.#"),
                    set.IsOpen ? "running" : set.DurationSeconds.ToString(),
                    set.Difficulty == 0 ? "-" : set.Difficulty.ToString());
            }
        }

        private void AddSetToWorkout()
        {
            Workout w = _svc.Workouts.Active ?? throw new ValidationException("Start a workout first.");
            LogSet(w.Id, "Save set");
        }

        private void QuickLog()
        {
            LogSet(null, "Quick log");
        }

        // Save set starts the timer. Quick logs stay on the running-set dialog until finished.
        private void LogSet(Guid? workoutId, string heading)
        {
            SetResult result = null;
            string exerciseName = null;
            bool timerStarted = false;

            using (var dialog = new SetDialog(_svc, workoutId, heading))
            {
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    result = dialog.Result;
                    exerciseName = dialog.ExerciseName;
                    timerStarted = dialog.TimerStarted;
                }
            }

            if (result == null)
                return;

            if (workoutId.HasValue)
            {
                ShowActive();
            }
            else
            {
                if (timerStarted)
                {
                    using (var running = new ActiveSetDialog(_svc))
                    {
                        running.ShowDialog(this);
                    }
                }
                ShowHome();
            }

            // Shown after the timer step, so the message box does not count as set time.
            if (result.IsNewPersonalRecord)
            {
                MessageBox.Show(this,
                    $"New personal record for {exerciseName}. It beats your previous best of {result.PreviousBest:0.#} kg.",
                    "Personal record", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void FinishRunningSet()
        {
            _svc.Activity.FinishSet();
            ShowActive();
        }

        private void CancelRunningSet()
        {
            if (MessageBox.Show(this, "Discard this set? It will not be recorded.", "Cancel set",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            _svc.Activity.CancelOpenSet();
            ShowActive();
        }

        private void FinishWorkout()
        {
            Workout finished = _svc.Workouts.Finish();
            using (var summary = new WorkoutSummaryDialog(_svc, finished))
            {
                summary.ShowDialog(this);
            }
            ShowHome();
        }

        private void CancelWorkout()
        {
            DialogResult answer = MessageBox.Show(this,
                "Cancel this workout? Its sets will be deleted and cannot be recovered.",
                "Cancel workout", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (answer != DialogResult.Yes)
                return;

            _svc.Workouts.Cancel();
            ShowHome();
        }

        // ---------- History ----------

        private Panel BuildHistory()
        {
            var page = new Panel { BackColor = Theme.Background };
            AddTitle(page, "History", "Finished workouts and quick logs. Double-click a workout to see its summary.");

            DataGridView grid = Theme.NewGrid();
            grid.Location = new Point(0, 90);
            grid.Size = new Size(706, 540);
            grid.Columns.Add("Date", "Date");
            grid.Columns.Add("Type", "Type");
            grid.Columns.Add("Name", "Name");
            grid.Columns.Add("Duration", "Active time");
            grid.Columns.Add("Sets", "Sets");
            grid.Columns.Add("Volume", "Volume");

            foreach (HistoryItem item in _svc.Progress.History())
            {
                int row = grid.Rows.Add(
                    item.Date.ToString("dd MMM yyyy HH:mm"),
                    item.Kind == HistoryKind.Workout ? "Workout" : "Quick log",
                    item.Title,
                    $"{item.Minutes:0.0} min",
                    item.SetCount,
                    $"{item.Volume:0.#} kg");
                grid.Rows[row].Tag = item;
            }

            grid.CellDoubleClick += (s, e) =>
            {
                if (e.RowIndex < 0)
                    return;
                var clicked = grid.Rows[e.RowIndex].Tag as HistoryItem;
                if (clicked == null || !clicked.WorkoutId.HasValue)
                    return;
                Workout workout = _svc.Workouts.Find(clicked.WorkoutId.Value);
                if (workout == null)
                    return;
                using (var summary = new WorkoutSummaryDialog(_svc, workout))
                {
                    summary.ShowDialog(this);
                }
            };

            page.Controls.Add(grid);
            return page;
        }

        // ---------- Progress ----------

        private Panel BuildProgress()
        {
            var page = new Panel { BackColor = Theme.Background };
            AddTitle(page, "Progress", "How your exercises change over time.");

            page.Controls.Add(Theme.Muted("Exercise", 0, 84));
            page.Controls.Add(Theme.Muted("Range", 256, 84));
            page.Controls.Add(Theme.Muted("Metric", 422, 84));

            _cmbExercise = Theme.DropDown(0, 104, 240);
            _cmbRange = Theme.DropDown(256, 104, 150);
            _cmbMetric = Theme.DropDown(422, 104, 200);
            page.Controls.Add(_cmbExercise);
            page.Controls.Add(_cmbRange);
            page.Controls.Add(_cmbMetric);

            _cmbRange.Items.AddRange(new object[] { "Last 7 days", "Last 30 days", "Last 90 days", "Last year", "All time" });
            _cmbRange.SelectedIndex = 1;
            _cmbMetric.Items.AddRange(new object[] { "Max weight (kg)", "Total volume (kg)", "Total repetitions", "Total duration (min)" });
            _cmbMetric.SelectedIndex = 0;

            foreach (string name in _svc.Library.Exercises.Select(x => x.Name).OrderBy(n => n))
                _cmbExercise.Items.Add(name);
            if (_cmbExercise.Items.Count > 0)
                _cmbExercise.SelectedIndex = 0;

            _chart = new ProgressChart { Location = new Point(0, 144), Size = new Size(706, 290) };
            page.Controls.Add(_chart);

            AddSummaryCard(page, 0, 452, "Last 7 days", out _lblWeek);
            AddSummaryCard(page, 363, 452, "Last 30 days", out _lblMonth);

            _cmbExercise.SelectedIndexChanged += (s, e) => RefreshProgressView();
            _cmbRange.SelectedIndexChanged += (s, e) => RefreshProgressView();
            _cmbMetric.SelectedIndexChanged += (s, e) => RefreshProgressView();

            RefreshProgressView();
            return page;
        }

        private static void AddSummaryCard(Panel page, int x, int y, string title, out Label body)
        {
            Panel card = Theme.Card(x, y, 343, 130);
            card.Controls.Add(Theme.Heading(title, 18, 14));
            body = Theme.Body(string.Empty, 18, 46);
            card.Controls.Add(body);
            page.Controls.Add(card);
        }

        private void RefreshProgressView()
        {
            if (_chart == null || _cmbExercise == null)
                return;

            string name = _cmbExercise.Text;
            var range = (ProgressRange)Math.Max(0, _cmbRange.SelectedIndex);
            var metric = (ProgressMetric)Math.Max(0, _cmbMetric.SelectedIndex);

            _chart.Points = string.IsNullOrEmpty(name)
                ? new List<ProgressPoint>()
                : _svc.Progress.Series(name, range, metric);
            _chart.Unit = UnitFor(metric);
            _chart.Invalidate();

            _lblWeek.Text = SummaryText(_svc.Progress.Summarize(7));
            _lblMonth.Text = SummaryText(_svc.Progress.Summarize(30));
        }

        private static string SummaryText(PeriodSummary summary)
        {
            return $"Sessions: {summary.Sessions}\r\n"
                 + $"Active time: {summary.Minutes:0} min\r\n"
                 + $"Total volume: {summary.Volume:0.#} kg";
        }

        private static string UnitFor(ProgressMetric metric)
        {
            switch (metric)
            {
                case ProgressMetric.MaxWeight: return "Max weight (kg)";
                case ProgressMetric.TotalVolume: return "Total volume (kg)";
                case ProgressMetric.TotalRepetitions: return "Total repetitions";
                default: return "Total duration (min)";
            }
        }

        // ---------- Exercises ----------

        private Panel BuildExercises()
        {
            var page = new Panel { BackColor = Theme.Background };
            AddTitle(page, "Exercises", "Preset exercises come built in. Add your own, or remove custom ones.");

            DataGridView grid = Theme.NewGrid();
            grid.Location = new Point(0, 90);
            grid.Size = new Size(420, 540);
            grid.Columns.Add("Name", "Name");
            grid.Columns.Add("Type", "Type");
            grid.Columns.Add("Source", "Source");
            foreach (Exercise exercise in _svc.Library.Exercises.OrderBy(x => x.Name))
            {
                grid.Rows.Add(
                    exercise.Name,
                    exercise.Type == ExerciseType.Strength ? "Strength" : "Timed",
                    exercise.IsCustom ? "Custom" : "Preset");
            }
            page.Controls.Add(grid);

            Panel card = Theme.Card(444, 90, 262, 280);
            page.Controls.Add(card);
            card.Controls.Add(Theme.Heading("Add custom exercise", 16, 14));
            card.Controls.Add(Theme.Muted("Name", 16, 52));

            TextBox nameBox = Theme.Input(16, 72, 230);
            card.Controls.Add(nameBox);

            card.Controls.Add(Theme.Muted("Type", 16, 110));
            ComboBox typeBox = Theme.DropDown(16, 130, 230);
            typeBox.Items.Add("Strength (reps and weight)");
            typeBox.Items.Add("Timed (duration)");
            typeBox.SelectedIndex = 0;
            card.Controls.Add(typeBox);

            Button add = Theme.Primary("Add exercise", 230, 36);
            add.Location = new Point(16, 176);
            add.Click += (s, e) => RunSafely(() =>
            {
                _svc.Library.AddCustom(nameBox.Text, (ExerciseType)typeBox.SelectedIndex);
                ShowExercises();
            });
            card.Controls.Add(add);

            Button delete = Theme.Destructive("Delete selected custom", 230, 36);
            delete.Location = new Point(16, 226);
            delete.Click += (s, e) => RunSafely(() => DeleteSelectedCustom(grid));
            card.Controls.Add(delete);

            return page;
        }

        private void DeleteSelectedCustom(DataGridView grid)
        {
            string selected = grid.CurrentRow == null ? null : grid.CurrentRow.Cells[0].Value as string;
            if (string.IsNullOrEmpty(selected))
                throw new ValidationException("Select an exercise in the list first.");

            _svc.Library.DeleteCustom(selected);
            ShowExercises();
        }

        // ---------- Reminders ----------

        private Panel BuildReminders()
        {
            var page = new Panel { BackColor = Theme.Background };
            AddTitle(page, "Reminders", "Reminders appear while Amira Fitness is open. Each one shows once per day.");

            Panel card = Theme.Card(0, 90, 706, 110);
            page.Controls.Add(card);

            card.Controls.Add(Theme.Muted("Time", 16, 14));
            DateTimePicker time = Theme.TimeBox(16, 36, 120);
            card.Controls.Add(time);

            card.Controls.Add(Theme.Muted("Message", 152, 14));
            TextBox message = Theme.Input(152, 36, 400);
            card.Controls.Add(message);

            Button add = Theme.Primary("Add reminder", 130, 32);
            add.Location = new Point(566, 36);
            card.Controls.Add(add);

            page.Controls.Add(Theme.Heading("Scheduled", 0, 226));

            var list = new ListBox
            {
                Location = new Point(0, 262),
                Size = new Size(706, 290),
                BackColor = Theme.SurfaceAlt,
                ForeColor = Theme.TextPrimary,
                BorderStyle = BorderStyle.None,
                Font = Theme.BodyFont
            };
            foreach (Reminder reminder in _svc.Reminders.All)
                list.Items.Add(reminder);
            page.Controls.Add(list);

            add.Click += (s, e) => RunSafely(() =>
            {
                _svc.Reminders.Add(time.Value.Hour, time.Value.Minute, message.Text);
                ShowReminders();
            });

            Button delete = Theme.Destructive("Delete selected", 180, 34);
            delete.Location = new Point(0, 566);
            delete.Click += (s, e) => RunSafely(() =>
            {
                Reminder selected = list.SelectedItem as Reminder
                    ?? throw new ValidationException("Select a reminder first.");
                _svc.Reminders.Delete(selected);
                ShowReminders();
            });
            page.Controls.Add(delete);

            return page;
        }

        // ---------- Timers and shared helpers ----------

        private void UpdateClock()
        {
            if (_clockLabel == null)
                return;

            Workout w = _svc.Workouts.Active;
            if (w == null)
            {
                ShowHome();
                return;
            }

            _clockLabel.Text = FormatElapsed(_svc.Workouts.ElapsedOf(w));
            if (_finishSetButton != null && _svc.Activity.OpenSet != null)
                _finishSetButton.Text = "Finish set   " + FormatElapsed(_svc.Activity.ElapsedOfOpenSet());
        }

        private void CheckReminders()
        {
            foreach (Reminder reminder in _svc.Reminders.TakeDue())
            {
                MessageBox.Show(this, reminder.Message,
                    $"Amira Fitness reminder ({reminder.TimeText})",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private static string FormatElapsed(TimeSpan elapsed)
        {
            return $"{(int)elapsed.TotalHours:00}:{elapsed.Minutes:00}:{elapsed.Seconds:00}";
        }

        private static void AddTitle(Panel page, string title, string subtitle)
        {
            page.Controls.Add(Theme.Title(title, 0, 0));
            page.Controls.Add(Theme.Muted(subtitle, 0, 46));
        }

        // Shows business rule failures as messages instead of crashing.
        private void RunSafely(Action action)
        {
            try
            {
                action();
            }
            catch (ValidationException ex)
            {
                MessageBox.Show(this, ex.Message, "Amira Fitness", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (IOException)
            {
                MessageBox.Show(this, "Your data could not be saved to disk. Check that the folder is writable.",
                    "Amira Fitness", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
