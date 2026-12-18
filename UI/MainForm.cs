using VictoryHotelManagementSystem.BusinessLogic;
using VictoryHotelManagementSystem.Security;
using VictoryHotelManagementSystem.UI.Controls;
using VictoryHotelManagementSystem.UI.Theme;

namespace VictoryHotelManagementSystem.UI
{
    /// <summary>The main window: sidebar + top bar + content area.</summary>
    public class MainForm : Form
    {
        private static readonly (AppModule Module, string Title, string Phase)[] MenuItems =
        {
            (AppModule.Dashboard,    "Dashboard",       ""),
            (AppModule.Rooms,        "Rooms",           "Phase 6"),
            (AppModule.Guests,       "Guests",          "Phase 6"),
            (AppModule.Reservations, "Reservations",    "Phase 6"),
            (AppModule.CheckIn,      "Check-In",        "Phase 6"),
            (AppModule.CheckOut,     "Check-Out",       "Phase 6"),
            (AppModule.Billing,      "Billing",         "Phase 6"),
            (AppModule.Payments,     "Payments",        "Phase 6"),
            (AppModule.Employees,    "Employees",       "Phase 6"),
            (AppModule.Users,        "User Management", "Phase 6"),
            (AppModule.Reports,      "Reports",         "Phase 7"),
            (AppModule.Settings,     "Settings",        "Phase 9"),
        };

        private readonly Panel _content = new();
        private readonly Label _lblTitle = new();
        private readonly Dictionary<AppModule, Button> _menuButtons = new();

        public MainForm()
        {
            BuildUi();
            ShowModule(AppModule.Dashboard);
        }

        private void BuildUi()
        {
            Text = "Victory Hotel Management System";

            // Never let the minimum size be bigger than the user's screen
            Rectangle wa = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1024, 768);
            MinimumSize = new Size(Math.Min(900, wa.Width), Math.Min(600, wa.Height));

            FormBorderStyle = FormBorderStyle.Sizable;
            ControlBox = true;
            MaximizeBox = true;
            MinimizeBox = true;
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 10F);
            BackColor = AppColors.LightGray;

            // Fill the desktop after the form is shown
            Shown += (s, e) =>
            {
                Bounds = Screen.FromControl(this).WorkingArea;
                WindowState = FormWindowState.Maximized;
            };

            var user = SessionManager.CurrentUser!;

            // ---------- content area ----------
            _content.Dock = DockStyle.Fill;
            _content.BackColor = AppColors.LightGray;

            // ---------- top bar ----------
            var top = new Panel { Dock = DockStyle.Top, Height = 64, BackColor = Color.White };

            top.Controls.Add(new Panel { Dock = DockStyle.Bottom, Height = 3, BackColor = AppColors.Gold });

            _lblTitle.Font = new Font("Segoe UI", 15F, FontStyle.Bold);
            _lblTitle.ForeColor = AppColors.Navy;
            _lblTitle.AutoSize = true;
            _lblTitle.Location = new Point(24, 16);
            top.Controls.Add(_lblTitle);

            var userBox = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Padding = new Padding(0, 0, 16, 0)
            };

            var lblUser = new Label
            {
                Text = user.FullName + Environment.NewLine + user.Role,
                AutoSize = true,
                TextAlign = ContentAlignment.MiddleRight,
                ForeColor = AppColors.Text,
                Margin = new Padding(0, 10, 14, 0)
            };

            var btnPwd = new Button
            {
                Text = "CHANGE PASSWORD",
                Size = new Size(150, 36),
                Margin = new Padding(0, 12, 10, 0),
                FlatStyle = FlatStyle.Flat,
                BackColor = AppColors.Gold,
                ForeColor = AppColors.Navy,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnPwd.FlatAppearance.BorderSize = 0;
            btnPwd.Click += (s, e) => ChangeMyPassword();

            var btnMin = new Button
            {
                Text = "—",
                Size = new Size(40, 36),
                Margin = new Padding(0, 12, 6, 0),
                FlatStyle = FlatStyle.Flat,
                BackColor = AppColors.LightGray,
                ForeColor = AppColors.Navy,
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnMin.FlatAppearance.BorderSize = 0;
            btnMin.Click += (s, e) => WindowState = FormWindowState.Minimized;

            var btnMax = new Button
            {
                Text = "☐",
                Size = new Size(40, 36),
                Margin = new Padding(0, 12, 10, 0),
                FlatStyle = FlatStyle.Flat,
                BackColor = AppColors.LightGray,
                ForeColor = AppColors.Navy,
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnMax.FlatAppearance.BorderSize = 0;
            btnMax.Click += (s, e) =>
                WindowState = WindowState == FormWindowState.Maximized
                    ? FormWindowState.Normal
                    : FormWindowState.Maximized;

            var btnLogout = new Button
            {
                Text = "LOG OUT",
                Size = new Size(100, 36),
                Margin = new Padding(0, 12, 0, 0),
                FlatStyle = FlatStyle.Flat,
                BackColor = AppColors.Navy,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnLogout.FlatAppearance.BorderSize = 0;
            btnLogout.Click += (s, e) => Logout();

            userBox.Controls.Add(lblUser);
            userBox.Controls.Add(btnPwd);
            userBox.Controls.Add(btnMin);
            userBox.Controls.Add(btnMax);
            userBox.Controls.Add(btnLogout);
            top.Controls.Add(userBox);

            // ---------- sidebar ----------
            var side = new Panel { Dock = DockStyle.Left, Width = 230, BackColor = AppColors.Navy };

            var menu = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                BackColor = AppColors.Navy,
                Padding = new Padding(0, 8, 0, 0)
            };

            foreach (var (module, title, _) in MenuItems)
            {
                if (!SessionManager.CanView(module)) continue;   // hide modules the role cannot open

                var btn = new Button
                {
                    Text = "   " + title,
                    Size = new Size(230, 48),
                    Margin = Padding.Empty,
                    FlatStyle = FlatStyle.Flat,
                    TextAlign = ContentAlignment.MiddleLeft,
                    BackColor = AppColors.Navy,
                    ForeColor = Color.White,
                    Font = new Font("Segoe UI", 10.5F),
                    Cursor = Cursors.Hand
                };
                btn.FlatAppearance.BorderSize = 0;
                btn.FlatAppearance.MouseOverBackColor = AppColors.NavyLight;
                btn.Click += (s, e) => ShowModule(module);

                _menuButtons[module] = btn;
                menu.Controls.Add(btn);
            }

            var brand = new Panel { Dock = DockStyle.Top, Height = 84, BackColor = AppColors.Navy };
            brand.Controls.Add(new Label
            {
                Text = "VICTORY HOTEL",
                Font = new Font("Georgia", 15F, FontStyle.Bold),
                ForeColor = AppColors.Gold,
                AutoSize = true,
                Location = new Point(20, 20)
            });
            brand.Controls.Add(new Label
            {
                Text = "Management System",
                ForeColor = Color.FromArgb(180, 190, 205),
                AutoSize = true,
                Location = new Point(22, 52)
            });

            side.Controls.Add(menu);    // fill first
            side.Controls.Add(brand);   // then the top part

            // Order matters: content (Fill) first, then top bar, then sidebar
            Controls.Add(_content);
            Controls.Add(top);
            Controls.Add(side);
        }

        private void ShowModule(AppModule module)
        {
            if (!SessionManager.CanView(module))
            {
                MessageBox.Show("You do not have permission to open this module.",
                    "Access denied", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            foreach (var pair in _menuButtons)
            {
                bool active = pair.Key == module;
                pair.Value.BackColor = active ? AppColors.NavyLight : AppColors.Navy;
                pair.Value.ForeColor = active ? AppColors.Gold : Color.White;
            }

            var item = MenuItems.First(m => m.Module == module);
            _lblTitle.Text = item.Title;

            foreach (Control old in _content.Controls.Cast<Control>().ToList())
            {
                _content.Controls.Remove(old);
                old.Dispose();
            }

            Control view = module switch
            {
                AppModule.Dashboard => new DashboardView(),
                AppModule.Rooms => new RoomsView(),
                AppModule.Guests => new GuestsView(),
                AppModule.Reservations => new ReservationsView(),
                AppModule.CheckIn => new StayView(StayMode.CheckIn),
                AppModule.CheckOut => new StayView(StayMode.CheckOut),
                AppModule.Billing => new BillingView(BillingMode.Billing),
                AppModule.Payments => new BillingView(BillingMode.Payments),
                AppModule.Employees => new EmployeesView(),
                AppModule.Users => new UsersView(),
                AppModule.Reports => new ReportsView(),
                AppModule.Settings => new SettingsView(),
                _ => new PlaceholderView(module, item.Title, item.Phase)
            };

            view.Dock = DockStyle.Fill;
            _content.Controls.Add(view);
        }

        private void ChangeMyPassword()
        {
            var service = new UserService();
            string username = SessionManager.CurrentUser!.Username;

            using var dlg = new PasswordForm(
                "Change my password",
                $"Account: {username}",
                askCurrent: true, allowGenerate: false,
                save: (current, newPwd) => Task.Run(() => service.ChangeOwnPassword(current, newPwd)));

            if (dlg.ShowDialog(this) == DialogResult.OK)
                MessageBox.Show(dlg.ResultMessage, "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void Logout()
        {
            if (MessageBox.Show("Do you want to log out?", "Log out",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            SessionManager.Logout();   // Program.cs then shows the login form again
            Close();
        }
    }
}