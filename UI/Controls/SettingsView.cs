using VictoryHotelManagementSystem.BusinessLogic;
using VictoryHotelManagementSystem.Security;
using VictoryHotelManagementSystem.UI.Theme;

namespace VictoryHotelManagementSystem.UI.Controls
{
    public class SettingsView : UserControl
    {
        private readonly SettingsService _settings = new();
        private readonly BackupService _backup = new();

        private readonly TextBox _txtName = new();
        private readonly TextBox _txtAddress = new();
        private readonly TextBox _txtCurrency = new();
        private readonly NumericUpDown _numTax = new();
        private readonly TextBox _txtPath = new();
        private readonly Label _lblInfo = new();
        private readonly Label _lblBackup = new();
        private readonly Button _btnSave;
        private readonly Button _btnBrowse;
        private readonly Button _btnBackup;
        private readonly Button _btnRestore;

        public SettingsView()
        {
            Dock = DockStyle.Fill;
            BackColor = AppColors.LightGray;

            _btnSave = MakeButton("SAVE SETTINGS", AppColors.Gold, AppColors.Navy, 180);
            _btnBrowse = MakeButton("BROWSE", AppColors.Navy, Color.White, 90);
            _btnBackup = MakeButton("BACKUP NOW", Color.FromArgb(22, 163, 74), Color.White, 180);
            _btnRestore = MakeButton("RESTORE FROM FILE...", Color.FromArgb(185, 28, 28), Color.White, 220);

            BuildUi();
            Load += async (s, e) => await LoadAsync();
        }

        private static Button MakeButton(string text, Color back, Color fore, int width)
        {
            var b = new Button
            {
                Text = text,
                Size = new Size(width, 38),
                FlatStyle = FlatStyle.Flat,
                BackColor = back,
                ForeColor = fore,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            b.FlatAppearance.BorderSize = 0;
            return b;
        }

        private static Panel Card(int y, int height, string title)
        {
            var p = new Panel { Location = new Point(0, y), Size = new Size(700, height), BackColor = Color.White };
            p.Controls.Add(new Label
            {
                Text = title,
                Font = new Font("Segoe UI", 13F, FontStyle.Bold),
                ForeColor = AppColors.Navy,
                AutoSize = true,
                Location = new Point(20, 14)
            });
            return p;
        }

        private static void AddLabel(Panel p, string text, int x, int y) =>
            p.Controls.Add(new Label { Text = text, ForeColor = AppColors.Text, AutoSize = true, Location = new Point(x, y) });

        private void BuildUi()
        {
            var root = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                Padding = new Padding(24, 16, 24, 16),
                BackColor = AppColors.LightGray
            };

            // ---------------- hotel information ----------------
            Panel c1 = Card(0, 388, "Hotel information");

            AddLabel(c1, "Hotel name *", 20, 54);
            _txtName.Location = new Point(20, 78); _txtName.Width = 660; _txtName.MaxLength = 100;
            c1.Controls.Add(_txtName);

            AddLabel(c1, "Address", 20, 114);
            _txtAddress.Location = new Point(20, 138); _txtAddress.Width = 660; _txtAddress.MaxLength = 200;
            c1.Controls.Add(_txtAddress);

            AddLabel(c1, "Currency (3 letters) *", 20, 174);
            _txtCurrency.Location = new Point(20, 198); _txtCurrency.Width = 200; _txtCurrency.MaxLength = 3;
            c1.Controls.Add(_txtCurrency);

            AddLabel(c1, "Tax / VAT rate (%) *", 250, 174);
            _numTax.Location = new Point(250, 198); _numTax.Width = 200;
            _numTax.DecimalPlaces = 2; _numTax.Minimum = 0; _numTax.Maximum = 100;
            c1.Controls.Add(_numTax);

            c1.Controls.Add(new Label
            {
                Text = "0 means no tax. The standard VAT in Ethiopia is 15%. The rate is applied to room and service charges.",
                ForeColor = AppColors.Muted,
                Location = new Point(20, 238),
                Size = new Size(660, 40)
            });

            _lblInfo.Location = new Point(20, 282); _lblInfo.Size = new Size(660, 50);
            c1.Controls.Add(_lblInfo);

            _btnSave.Location = new Point(20, 336);
            _btnSave.Click += async (s, e) => await SaveAsync();
            c1.Controls.Add(_btnSave);

            // ---------------- backup / restore ----------------
            Panel c2 = Card(408, 350, "Database backup and restore");

            AddLabel(c2, "Backup file (path on the computer where SQL Server runs)", 20, 54);
            _txtPath.Location = new Point(20, 78); _txtPath.Width = 560; _txtPath.MaxLength = 255;
            c2.Controls.Add(_txtPath);

            _btnBrowse.Location = new Point(590, 76);
            _btnBrowse.Click += (s, e) =>
            {
                using var dlg = new SaveFileDialog { Filter = "SQL Server backup (*.bak)|*.bak", FileName = Path.GetFileName(_txtPath.Text) };
                if (dlg.ShowDialog(FindForm()) == DialogResult.OK) _txtPath.Text = dlg.FileName;
            };
            c2.Controls.Add(_btnBrowse);

            _btnBackup.Location = new Point(20, 124);
            _btnBackup.Click += async (s, e) => await BackupAsync();
            c2.Controls.Add(_btnBackup);

            c2.Controls.Add(new Label
            {
                Text = "Restore replaces ALL current data with the data in a backup file. " +
                       "A safety copy of the current data is saved first. You will be logged out afterwards.",
                ForeColor = AppColors.Muted,
                Location = new Point(20, 180),
                Size = new Size(660, 44)
            });

            _btnRestore.Location = new Point(20, 232);
            _btnRestore.Click += async (s, e) => await RestoreAsync();
            c2.Controls.Add(_btnRestore);

            _lblBackup.Location = new Point(20, 280); _lblBackup.Size = new Size(660, 60);
            c2.Controls.Add(_lblBackup);

            root.Controls.Add(c1);
            root.Controls.Add(c2);
            Controls.Add(root);
        }

        // ------------------------------------------------------------------
        private void SetBusy(bool busy)
        {
            _btnSave.Enabled = !busy;
            _btnBrowse.Enabled = !busy;
            _btnBackup.Enabled = !busy;
            _btnRestore.Enabled = !busy;
            UseWaitCursor = busy;
        }

        private static void Show(Label label, OperationResult r)
        {
            label.ForeColor = r.Success ? Color.FromArgb(22, 163, 74) : AppColors.Danger;
            label.Text = r.Message;
        }

        private async Task LoadAsync()
        {
            try
            {
                var map = await Task.Run(() => _settings.GetAll());
                string path = await Task.Run(() => _backup.SuggestPath());
                if (IsDisposed) return;

                _txtName.Text = map.GetValueOrDefault("HotelName", "Victory Hotel");
                _txtAddress.Text = map.GetValueOrDefault("HotelAddress", "");
                _txtCurrency.Text = map.GetValueOrDefault("Currency", "ETB");
                decimal.TryParse(map.GetValueOrDefault("TaxRatePercent", "0"),
                    System.Globalization.NumberStyles.Number,
                    System.Globalization.CultureInfo.InvariantCulture, out decimal tax);
                _numTax.Value = Math.Clamp(tax, _numTax.Minimum, _numTax.Maximum);
                _txtPath.Text = path;
            }
            catch (Exception)
            {
                if (!IsDisposed) _lblInfo.Text = "Could not load the settings. Please check the database connection.";
            }
        }

        private async Task SaveAsync()
        {
            _lblInfo.Text = "";
            string name = _txtName.Text, address = _txtAddress.Text, currency = _txtCurrency.Text;
            decimal tax = _numTax.Value;

            SetBusy(true);
            try
            {
                OperationResult r = await Task.Run(() => _settings.Save(name, address, currency, tax));
                if (!IsDisposed) Show(_lblInfo, r);
            }
            finally { if (!IsDisposed) SetBusy(false); }
        }

        private async Task BackupAsync()
        {
            _lblBackup.Text = "Backing up...";
            string path = _txtPath.Text;

            SetBusy(true);
            try
            {
                OperationResult r = await Task.Run(() => _backup.Backup(path));
                if (!IsDisposed) Show(_lblBackup, r);
            }
            finally { if (!IsDisposed) SetBusy(false); }
        }

        private async Task RestoreAsync()
        {
            using var dlg = new OpenFileDialog { Filter = "SQL Server backup (*.bak)|*.bak", CheckFileExists = true };
            if (dlg.ShowDialog(FindForm()) != DialogResult.OK) return;

            if (MessageBox.Show(
                    "All current data will be REPLACED by the data in:\n" + dlg.FileName +
                    "\n\nA safety copy of the current data is saved first.\nContinue?",
                    "Confirm restore", MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
                    MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                return;

            _lblBackup.Text = "Restoring... please wait.";
            string path = dlg.FileName;

            SetBusy(true);
            try
            {
                OperationResult r = await Task.Run(() => _backup.Restore(path));
                if (IsDisposed) return;

                Show(_lblBackup, r);
                if (r.Success)
                {
                    MessageBox.Show(r.Message + "\n\nThe program will now return to the login screen.",
                        "Restore completed", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    SessionManager.Logout();
                    FindForm()?.Close();             // Program.cs shows the login form again
                }
            }
            finally { if (!IsDisposed) SetBusy(false); }
        }
    }
}