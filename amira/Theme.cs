using System;
using System.Drawing;
using System.Windows.Forms;

namespace AmiraFitness.UI
{
    public static class Theme
    {
        public static readonly Color Background = Color.FromArgb(18, 18, 20);
        public static readonly Color Surface = Color.FromArgb(30, 30, 34);
        public static readonly Color SurfaceAlt = Color.FromArgb(44, 44, 50);
        public static readonly Color TextPrimary = Color.FromArgb(240, 240, 242);
        public static readonly Color TextMuted = Color.FromArgb(150, 150, 160);
        public static readonly Color Accent = Color.FromArgb(0, 200, 140);
        public static readonly Color AccentText = Color.FromArgb(12, 12, 14);
        public static readonly Color Warning = Color.FromArgb(240, 180, 60);
        public static readonly Color Danger = Color.FromArgb(230, 90, 90);

        public static readonly Font TitleFont = new Font("Segoe UI Semibold", 20F);
        public static readonly Font HeadingFont = new Font("Segoe UI Semibold", 12F);
        public static readonly Font BodyFont = new Font("Segoe UI", 10F);
        public static readonly Font ButtonFont = new Font("Segoe UI Semibold", 10F);
        public static readonly Font CaptionFont = new Font("Segoe UI Semibold", 8.5F);
        public static readonly Font ClockFont = new Font("Segoe UI Semibold", 44F);

        public static Label Title(string text, int x, int y) => MakeLabel(text, TitleFont, TextPrimary, x, y);
        public static Label Heading(string text, int x, int y) => MakeLabel(text, HeadingFont, TextPrimary, x, y);
        public static Label Body(string text, int x, int y) => MakeLabel(text, BodyFont, TextPrimary, x, y);
        public static Label Muted(string text, int x, int y) => MakeLabel(text, BodyFont, TextMuted, x, y);
        public static Label Caption(string text, int x, int y) => MakeLabel(text, CaptionFont, Accent, x, y);

        public static Button Primary(string text, int width, int height) =>
            MakeButton(text, Accent, AccentText, width, height);

        public static Button Secondary(string text, int width, int height) =>
            MakeButton(text, SurfaceAlt, TextPrimary, width, height);

        public static Button Destructive(string text, int width, int height) =>
            MakeButton(text, Surface, Danger, width, height);

        public static Button Nav(string text, int y)
        {
            var button = new Button
            {
                Text = "   " + text,
                Location = new Point(12, y),
                Size = new Size(166, 38),
                FlatStyle = FlatStyle.Flat,
                BackColor = Surface,
                ForeColor = TextPrimary,
                Font = ButtonFont,
                TextAlign = ContentAlignment.MiddleLeft,
                Cursor = Cursors.Hand
            };
            button.FlatAppearance.BorderSize = 0;
            return button;
        }

        public static RadioButton Radio(string text, int x, int y, bool isChecked) =>
            new RadioButton
            {
                Text = text,
                Location = new Point(x, y),
                AutoSize = true,
                Checked = isChecked,
                ForeColor = TextPrimary,
                BackColor = Background,
                Font = BodyFont
            };

        public static Panel Card(int x, int y, int width, int height) =>
            new Panel { Location = new Point(x, y), Size = new Size(width, height), BackColor = Surface };

        public static TextBox Input(int x, int y, int width) =>
            new TextBox
            {
                Location = new Point(x, y),
                Width = width,
                BackColor = SurfaceAlt,
                ForeColor = TextPrimary,
                BorderStyle = BorderStyle.FixedSingle,
                Font = BodyFont
            };

        public static ComboBox DropDown(int x, int y, int width) =>
            new ComboBox
            {
                Location = new Point(x, y),
                Width = width,
                DropDownStyle = ComboBoxStyle.DropDownList,
                FlatStyle = FlatStyle.Flat,
                BackColor = SurfaceAlt,
                ForeColor = TextPrimary,
                Font = BodyFont
            };

        public static NumericUpDown Number(int x, int y, int width) =>
            new NumericUpDown
            {
                Location = new Point(x, y),
                Width = width,
                BackColor = SurfaceAlt,
                ForeColor = TextPrimary,
                BorderStyle = BorderStyle.FixedSingle,
                Font = BodyFont
            };

        public static DateTimePicker TimeBox(int x, int y, int width) =>
            new DateTimePicker
            {
                Location = new Point(x, y),
                Width = width,
                Format = DateTimePickerFormat.Time,
                ShowUpDown = true,
                Font = BodyFont
            };

        public static DataGridView NewGrid()
        {
            var grid = new DataGridView
            {
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                MultiSelect = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                RowHeadersVisible = false,
                BackgroundColor = Surface,
                BorderStyle = BorderStyle.None,
                GridColor = SurfaceAlt,
                EnableHeadersVisualStyles = false,
                CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
                Font = BodyFont
            };

            grid.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = SurfaceAlt,
                ForeColor = TextMuted,
                Font = CaptionFont,
                SelectionBackColor = SurfaceAlt,
                SelectionForeColor = TextMuted
            };
            grid.DefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Surface,
                ForeColor = TextPrimary,
                SelectionBackColor = Color.FromArgb(0, 90, 70),
                SelectionForeColor = TextPrimary,
                Padding = new Padding(8, 0, 0, 0)
            };
            grid.RowTemplate.Height = 32;
            return grid;
        }

        public static void Configure(Form form, string title, int width, int height)
        {
            form.Text = title;
            form.ClientSize = new Size(width, height);
            form.FormBorderStyle = FormBorderStyle.FixedDialog;
            form.MaximizeBox = false;
            form.MinimizeBox = false;
            form.StartPosition = FormStartPosition.CenterParent;
            form.BackColor = Background;
            form.ForeColor = TextPrimary;
            form.Font = BodyFont;
        }

        private static Label MakeLabel(string text, Font font, Color color, int x, int y) =>
            new Label
            {
                Text = text,
                Font = font,
                ForeColor = color,
                AutoSize = true,
                Location = new Point(x, y)
            };

        private static Button MakeButton(string text, Color back, Color fore, int width, int height)
        {
            var button = new Button
            {
                Text = text,
                Size = new Size(width, height),
                FlatStyle = FlatStyle.Flat,
                BackColor = back,
                ForeColor = fore,
                Font = ButtonFont,
                Cursor = Cursors.Hand
            };
            button.FlatAppearance.BorderSize = 0;
            return button;
        }
    }
}
