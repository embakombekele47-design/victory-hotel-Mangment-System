using VictoryHotelManagementSystem.UI.Theme;

namespace VictoryHotelManagementSystem.UI.Controls
{
    /// <summary>A white card with a colored strip, a title and a big number.</summary>
    public class SummaryCard : Panel
    {
        private readonly Label _title = new();
        private readonly Label _value = new();
        private readonly Color _accent;

        public SummaryCard(string title, Color accent)
        {
            _accent = accent;
            DoubleBuffered = true;
            BackColor = Color.White;
            Margin = new Padding(0, 0, 14, 14);

            _title.Text = title;
            _title.AutoSize = false;
            _title.Location = new Point(18, 12);
            _title.Size = new Size(190, 22);
            _title.ForeColor = AppColors.Muted;
            _title.Font = new Font("Segoe UI", 9.5F);

            _value.Text = "-";
            _value.AutoSize = false;
            _value.Location = new Point(18, 38);
            _value.Size = new Size(190, 40);
            _value.ForeColor = AppColors.Navy;
            _value.Font = new Font("Segoe UI", 18F, FontStyle.Bold);

            Controls.Add(_title);
            Controls.Add(_value);
        }

        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public string Value
        {
            get => _value.Text;
            set => _value.Text = value;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using var brush = new SolidBrush(_accent);
            e.Graphics.FillRectangle(brush, 0, 0, 6, Height);
        }
    }
}