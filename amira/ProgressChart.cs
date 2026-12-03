using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using AmiraFitness.Services;

namespace AmiraFitness.UI
{
    public sealed class ProgressChart : Panel
    {
        public ProgressChart()
        {
            BackColor = Theme.Surface;
            SetStyle(ControlStyles.AllPaintingInWmPaint
                   | ControlStyles.OptimizedDoubleBuffer
                   | ControlStyles.UserPaint
                   | ControlStyles.ResizeRedraw, true);
        }

        public List<ProgressPoint> Points { get; set; } = new List<ProgressPoint>();

        public string Unit { get; set; } = string.Empty;

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Rectangle area = new Rectangle(70, 40, Math.Max(10, Width - 100), Math.Max(10, Height - 80));
            using (Pen gridPen = new Pen(Theme.SurfaceAlt))
                g.DrawRectangle(gridPen, area);

            using (Brush text = new SolidBrush(Theme.TextMuted))
            {
                if (!string.IsNullOrEmpty(Unit))
                    g.DrawString(Unit, Font, new SolidBrush(Theme.TextPrimary), 70, 10);

                if (Points.Count == 0)
                {
                    g.DrawString("No data for this exercise and range yet.", Font, text, 80, 60);
                    return;
                }

                double min = Points.Min(p => p.Value);
                double max = Points.Max(p => p.Value);
                if (max <= min)
                {
                    min = 0;
                    max = Math.Max(1, max);
                }

                PointF[] pts = new PointF[Points.Count];
                for (int i = 0; i < Points.Count; i++)
                {
                    float x = Points.Count == 1
                        ? area.Left + area.Width / 2f
                        : area.Left + i * area.Width / (float)(Points.Count - 1);
                    float y = area.Bottom - (float)((Points[i].Value - min) / (max - min) * area.Height);
                    pts[i] = new PointF(x, y);
                }

                using (Pen linePen = new Pen(Theme.Accent, 2.5F))
                {
                    if (pts.Length > 1)
                        g.DrawLines(linePen, pts);
                }

                using (Brush dot = new SolidBrush(Theme.Accent))
                {
                    foreach (PointF pt in pts)
                        g.FillEllipse(dot, pt.X - 4, pt.Y - 4, 8, 8);
                }

                g.DrawString(max.ToString("0.#"), Font, text, 4, area.Top - 8);
                g.DrawString(min.ToString("0.#"), Font, text, 4, area.Bottom - 8);
                g.DrawString(Points[0].Date.ToString("dd MMM yy"), Font, text, area.Left, area.Bottom + 6);
                g.DrawString(Points[Points.Count - 1].Date.ToString("dd MMM yy"), Font, text,
                    area.Right - 60, area.Bottom + 6);
            }
        }
    }
}
