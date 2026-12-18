using System.Drawing.Drawing2D;
using VictoryHotelManagementSystem.UI.Theme;

namespace VictoryHotelManagementSystem.UI.Controls
{
    /// <summary>A simple bar chart drawn with GDI+ (no extra package needed).</summary>
    public class BarChartControl : Control
    {
        private List<(string Label, decimal Value)> _data = new();

        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public string Title { get; set; } = "";

        public BarChartControl()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            BackColor = Color.White;
        }

        public void SetData(IEnumerable<(string Label, decimal Value)> data)
        {
            _data = data.ToList();
            Invalidate();
        }

        private static decimal NiceMax(decimal value)
        {
            double d = (double)value;
            double p = Math.Pow(10, Math.Floor(Math.Log10(d)));
            double n = d / p;
            double r = n <= 1 ? 1 : n <= 2 ? 2 : n <= 5 ? 5 : 10;
            return (decimal)(r * p);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            using var titleFont = new Font("Segoe UI", 11F, FontStyle.Bold);
            using var smallFont = new Font("Segoe UI", 8.5F);
            using var navyBrush = new SolidBrush(AppColors.Navy);
            using var mutedBrush = new SolidBrush(AppColors.Muted);
            using var barBrush = new SolidBrush(AppColors.Gold);
            using var gridPen = new Pen(AppColors.LightGray, 1);
            using var rightFmt = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center };
            using var centerFmt = new StringFormat { Alignment = StringAlignment.Center };
            using var middleFmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

            g.DrawString(Title, titleFont, navyBrush, 14, 10);

            var area = new Rectangle(70, 50, Math.Max(0, Width - 90), Math.Max(0, Height - 90));
            if (area.Width < 60 || area.Height < 60) return;

            bool noData = _data.Count == 0 || _data.All(d => d.Value <= 0);
            decimal niceMax = noData ? 100m : NiceMax(_data.Max(d => d.Value));

            for (int i = 0; i <= 4; i++)
            {
                float y = area.Bottom - area.Height * i / 4f;
                g.DrawLine(gridPen, area.Left, y, area.Right, y);
                decimal v = niceMax * i / 4m;
                g.DrawString(v.ToString("N0"), smallFont, mutedBrush, new RectangleF(0, y - 10, 64, 20), rightFmt);
            }

            if (noData)
            {
                g.DrawString("No payments in the last 7 days", smallFont, mutedBrush, area, middleFmt);
                return;
            }

            float step = area.Width / (float)_data.Count;
            float barW = step * 0.5f;

            for (int i = 0; i < _data.Count; i++)
            {
                var (label, value) = _data[i];
                float h = (float)(value / niceMax) * area.Height;
                float x = area.Left + i * step + (step - barW) / 2f;

                g.FillRectangle(barBrush, x, area.Bottom - h, barW, h);

                if (value > 0)
                    g.DrawString(value.ToString("N0"), smallFont, navyBrush,
                        new RectangleF(area.Left + i * step, area.Bottom - h - 18, step, 16), centerFmt);

                g.DrawString(label, smallFont, mutedBrush,
                    new RectangleF(area.Left + i * step, area.Bottom + 6, step, 18), centerFmt);
            }
        }
    }
}