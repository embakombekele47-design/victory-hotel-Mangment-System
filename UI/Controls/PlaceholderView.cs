using VictoryHotelManagementSystem.Security;
using VictoryHotelManagementSystem.UI.Theme;

namespace VictoryHotelManagementSystem.UI.Controls
{
    /// <summary>Temporary page for modules that are built in later phases.</summary>
    public class PlaceholderView : UserControl
    {
        public PlaceholderView(AppModule module, string title, string phase)
        {
            Dock = DockStyle.Fill;
            BackColor = AppColors.LightGray;

            string access = SessionManager.CanEdit(module) ? "Edit (full access)" : "View only";

            var card = new Panel
            {
                BackColor = Color.White,
                Location = new Point(30, 30),
                Size = new Size(560, 190)
            };

            card.Controls.Add(new Label
            {
                Text = title,
                Font = new Font("Segoe UI", 18F, FontStyle.Bold),
                ForeColor = AppColors.Navy,
                AutoSize = true,
                Location = new Point(24, 20)
            });

            card.Controls.Add(new Label
            {
                Text = $"This module will be built in {phase}.",
                ForeColor = AppColors.Text,
                AutoSize = true,
                Location = new Point(26, 70)
            });

            card.Controls.Add(new Label
            {
                Text = $"Your access level: {access}",
                ForeColor = AppColors.Muted,
                AutoSize = true,
                Location = new Point(26, 105)
            });

            Controls.Add(card);
        }
    }
}