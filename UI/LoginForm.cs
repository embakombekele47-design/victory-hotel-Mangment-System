using Microsoft.Data.SqlClient;
using VictoryHotelManagementSystem.BusinessLogic;
using VictoryHotelManagementSystem.Security;
using VictoryHotelManagementSystem.UI.Theme;

namespace VictoryHotelManagementSystem.UI
{
    public class LoginForm : Form
    {
        private const int CardWidth = 800;
        private const int CardHeight = 480;

        private readonly AuthService _auth = new();
        private readonly Panel card = new();
        private readonly TextBox txtUsername = new();
        private readonly TextBox txtPassword = new();
        private readonly CheckBox chkShow = new();
        private readonly Button btnLogin = new();
        private readonly Label lblError = new();

        public LoginForm()
        {
            BuildUi();
        }

        private void BuildUi()
        {
            Text = "Victory Hotel - Login";
            ClientSize = new Size(900, 560);
            MinimumSize = new Size(840, 560);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.Sizable;
            MaximizeBox = true;
            MinimizeBox = true;
            BackColor = AppColors.LightGray;
            Font = new Font("Segoe UI", 10F);

            // ----- the card (always centered) -----
            card.Size = new Size(CardWidth, CardHeight);
            card.BackColor = Color.White;

            // ----- right side (form) -----
            var right = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };

            right.Controls.Add(new Label
            {
                Text = "Welcome back",
                Font = new Font("Segoe UI", 22F, FontStyle.Bold),
                ForeColor = AppColors.Navy,
                AutoSize = true,
                Location = new Point(60, 70)
            });
            right.Controls.Add(new Label
            {
                Text = "Sign in to continue",
                ForeColor = AppColors.Muted,
                AutoSize = true,
                Location = new Point(63, 122)
            });

            right.Controls.Add(new Label { Text = "Username", ForeColor = AppColors.Text, AutoSize = true, Location = new Point(60, 168) });
            txtUsername.Location = new Point(60, 192);
            txtUsername.Width = 350;
            txtUsername.MaxLength = 50;
            right.Controls.Add(txtUsername);

            right.Controls.Add(new Label { Text = "Password", ForeColor = AppColors.Text, AutoSize = true, Location = new Point(60, 238) });
            txtPassword.Location = new Point(60, 262);
            txtPassword.Width = 350;
            txtPassword.MaxLength = 100;
            txtPassword.UseSystemPasswordChar = true;
            right.Controls.Add(txtPassword);

            chkShow.Text = "Show password";
            chkShow.AutoSize = true;
            chkShow.ForeColor = AppColors.Muted;
            chkShow.Location = new Point(60, 298);
            chkShow.CheckedChanged += (s, e) => txtPassword.UseSystemPasswordChar = !chkShow.Checked;
            right.Controls.Add(chkShow);

            lblError.ForeColor = AppColors.Danger;
            lblError.Location = new Point(60, 328);
            lblError.Size = new Size(350, 40);
            right.Controls.Add(lblError);

            btnLogin.Text = "LOG IN";
            btnLogin.Location = new Point(60, 378);
            btnLogin.Size = new Size(350, 44);
            btnLogin.FlatStyle = FlatStyle.Flat;
            btnLogin.FlatAppearance.BorderSize = 0;
            btnLogin.BackColor = AppColors.Gold;
            btnLogin.ForeColor = AppColors.Navy;
            btnLogin.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            btnLogin.Cursor = Cursors.Hand;
            btnLogin.Click += BtnLogin_Click;
            right.Controls.Add(btnLogin);

            // ----- left side (branding) -----
            var left = new Panel { Dock = DockStyle.Left, Width = 330, BackColor = AppColors.Navy };
            left.Controls.Add(new Label
            {
                Text = "VICTORY HOTEL",
                Font = new Font("Georgia", 22F, FontStyle.Bold),
                ForeColor = AppColors.Gold,
                AutoSize = true,
                Location = new Point(30, 170)
            });
            left.Controls.Add(new Label
            {
                Text = "Hossana, Ethiopia",
                Font = new Font("Segoe UI", 11F),
                ForeColor = Color.White,
                AutoSize = true,
                Location = new Point(33, 222)
            });
            left.Controls.Add(new Label
            {
                Text = "Hotel Management System",
                Font = new Font("Segoe UI", 10F),
                ForeColor = Color.FromArgb(180, 190, 205),
                AutoSize = true,
                Location = new Point(33, 252)
            });

            // Fill panel first, then the docked-left panel
            card.Controls.Add(right);
            card.Controls.Add(left);
            Controls.Add(card);

            // Keep the card centered when the window is resized or maximized
            Resize += (s, e) => CenterCard();
            Shown += (s, e) => CenterCard();
            CenterCard();

            AcceptButton = btnLogin;     // Enter key = Log in
        }

        private void CenterCard()
        {
            int x = Math.Max(0, (ClientSize.Width - CardWidth) / 2);
            int y = Math.Max(0, (ClientSize.Height - CardHeight) / 2);
            card.Location = new Point(x, y);
        }

        private async void BtnLogin_Click(object? sender, EventArgs e)
        {
            lblError.Text = "";
            string username = txtUsername.Text.Trim();
            string password = txtPassword.Text;

            if (username.Length == 0 || password.Length == 0)
            {
                lblError.Text = "Please enter username and password.";
                return;
            }

            SetBusy(true);
            try
            {
                // Hashing is slow on purpose, so run it off the UI thread
                LoginResult result = await Task.Run(() => _auth.Login(username, password));

                if (result.Success)
                {
                    SessionManager.Start(result.User!);
                    DialogResult = DialogResult.OK;      // closes the form
                    return;
                }

                lblError.Text = result.Message;
                txtPassword.Clear();
                txtPassword.Focus();
            }
            catch (SqlException)
            {
                lblError.Text = "Cannot reach the database. Please contact the administrator.";
            }
            catch (Exception)
            {
                lblError.Text = "An unexpected error occurred. Please try again.";
            }
            finally
            {
                if (!IsDisposed) SetBusy(false);
            }
        }

        private void SetBusy(bool busy)
        {
            btnLogin.Enabled = !busy;
            txtUsername.Enabled = !busy;
            txtPassword.Enabled = !busy;
            btnLogin.Text = busy ? "PLEASE WAIT..." : "LOG IN";
            UseWaitCursor = busy;
        }
    }
}