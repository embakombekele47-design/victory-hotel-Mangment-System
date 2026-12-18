using System.Drawing.Drawing2D;
using VictoryHotelManagementSystem.UI.Theme;

namespace VictoryHotelManagementSystem.UI.Controls
{
    /// <summary>A donut chart with a legend, drawn with GDI+.</summary>
    public class DonutChartControl : Control
    {
        private List<(string Label, int Value, Color Color)> _data = new();

        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public string Title { get; set; } = "";

        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public string CenterCaption { get; set; } = "Total";

        public DonutChartControl()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            BackColor = Color.White;
        }

        public void SetData(IEnumerable<(string Label, int Value, Color Color)> data)
        {
            _data = data.ToList();
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            using var titleFont = new Font("Segoe UI", 11F, FontStyle.Bold);
            using var bigFont = new Font("Segoe UI", 20F, FontStyle.Bold);
            using var smallFont = new Font("Segoe UI", 9F);
            using var legendFont = new Font("Segoe UI", 10F);
            using var navyBrush = new SolidBrush(AppColors.Navy);
            using var mutedBrush = new SolidBrush(AppColors.Muted);
            using var middleFmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

            g.DrawString(Title, titleFont, navyBrush, 14, 10);

            int size = Math.Min(Height - 70, Width / 2 - 20);
            if (size < 80) return;

            var rect = new Rectangle(24, 52, size, size);
            float penWidth = size * 0.16f;
            var arcRect = new RectangleF(rect.X + penWidth / 2, rect.Y + penWidth / 2, size - penWidth, size - penWidth);

            int total = _data.Sum(d => d.Value);

            if (total == 0)
            {
                using var emptyPen = new Pen(AppColors.LightGray, penWidth);
                g.DrawEllipse(emptyPen, arcRect);
            }
            else
            {
                float start = -90f;
                foreach (var item in _data)
                {
                    if (item.Value <= 0) continue;
                    float sweep = 360f * item.Value / total;
                    using var pen = new Pen(item.Color, penWidth);
                    g.DrawArc(pen, arcRect, start, sweep);
                    start += sweep;
                }
            }

            // Center text
            g.DrawString(total.ToString(), bigFont, navyBrush,
                new RectangleF(rect.X, rect.Y + size / 2f - 24, size, 30), middleFmt);
            g.DrawString(CenterCaption, smallFont, mutedBrush,
                new RectangleF(rect.X, rect.Y + size / 2f + 6, size, 20), middleFmt);

            // Legend
            float lx = rect.Right + 28;
            float ly = rect.Y + 14;
            foreach (var item in _data)
            {
                using var brush = new SolidBrush(item.Color);
                g.FillRectangle(brush, lx, ly + 3, 14, 14);
                g.DrawString($"{item.Label}: {item.Value}", legendFont, navyBrush, lx + 22, ly);
                ly += 30;
            }
        }
    }
}