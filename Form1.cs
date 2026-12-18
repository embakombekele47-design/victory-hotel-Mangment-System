using VictoryHotelManagementSystem.Security;
using VictoryHotelManagementSystem.UI.Theme;

namespace VictoryHotelManagementSystem
{
    public partial class Form1 : Form
    {
        public Form1()
        {
            InitializeComponent();
            BuildTemporaryScreen();
        }

        private void BuildTemporaryScreen()
        {
            var user = SessionManager.CurrentUser!;

            Text = "Victory Hotel - Main (temporary)";
            WindowState = FormWindowState.Maximized;
            BackColor = AppColors.LightGray;
            Font = new Font("Segoe UI", 11F);

            var title = new Label
            {
                Text = $"Welcome, {user.FullName}",
                Font = new Font("Segoe UI", 20F, FontStyle.Bold),
                ForeColor = AppColors.Navy,
                AutoSize = true,
                Location = new Point(40, 30)
            };

            var role = new Label
            {
                Text = $"Role: {user.Role}     Username: {user.Username}",
                ForeColor = AppColors.Muted,
                AutoSize = true,
                Location = new Point(44, 80)
            };

            var lines = new List<string> { "Your access (from PermissionMap):", "" };
            foreach (AppModule m in Enum.GetValues<AppModule>())
                lines.Add($"{m,-14} {PermissionMap.GetAccess(user.Role, m)}");

            var access = new Label
            {
                Text = string.Join(Environment.NewLine, lines),
                Font = new Font("Consolas", 11F),
                ForeColor = AppColors.Text,
                AutoSize = true,
                Location = new Point(44, 130)
            };

            var btnLogout = new Button
            {
                Text = "LOG OUT",
                Size = new Size(160, 42),
                Location = new Point(44, 480),
                FlatStyle = FlatStyle.Flat,
                BackColor = AppColors.Gold,
                ForeColor = AppColors.Navy,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold)
            };
            btnLogout.FlatAppearance.BorderSize = 0;
            btnLogout.Click += (s, e) =>
            {
                SessionManager.Logout();   // Program.cs then shows the login again
                Close();
            };

            Controls.AddRange(new Control[] { title, role, access, btnLogout });
        }
    }
}