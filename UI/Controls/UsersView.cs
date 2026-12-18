using VictoryHotelManagementSystem.BusinessLogic;
using VictoryHotelManagementSystem.Models;
using VictoryHotelManagementSystem.Security;
using VictoryHotelManagementSystem.UI.Theme;

namespace VictoryHotelManagementSystem.UI.Controls
{
    public class UsersView : UserControl
    {
        private static readonly Color Green = Color.FromArgb(22, 163, 74);
        private static readonly Color Red = Color.FromArgb(220, 38, 38);
        private static readonly Color Gray = Color.FromArgb(107, 114, 128);
        private static readonly Color Blue = Color.FromArgb(37, 99, 235);

        private readonly UserService _service = new();
        private readonly bool _canEdit = SessionManager.CanEdit(AppModule.Users);

        private readonly TextBox _txtSearch = new();
        private readonly ComboBox _cmbRole = new();
        private readonly ComboBox _cmbStatus = new();
        private readonly DataGridView _grid = new();
        private readonly Label _lblDetails = new();
        private readonly Label _lblCount = new();
        private readonly Button _btnAdd, _btnEdit, _btnToggle, _btnReset, _btnDelete;
        private readonly System.Windows.Forms.Timer _timer = new() { Interval = 350 };
        private readonly Font _boldFont = new("Segoe UI", 9.5F, FontStyle.Bold);

        private int _loadId;
        private bool _suppress;

        public UsersView()
        {
            Dock = DockStyle.Fill;
            BackColor = AppColors.LightGray;

            _btnAdd = MakeButton("+ CREATE ACCOUNT", AppColors.Gold, AppColors.Navy, 170);
            _btnEdit = MakeButton("EDIT", AppColors.Navy, Color.White, 90);
            _btnToggle = MakeButton("DISABLE", Gray, Color.White, 120);
            _btnReset = MakeButton("RESET PASSWORD", Blue, Color.White, 160);
            _btnDelete = MakeButton("DELETE", Red, Color.White, 100);

            BuildUi();
            Load += async (s, e) => await LoadAsync();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _timer.Dispose();
                _boldFont.Dispose();
            }
            base.Dispose(disposing);
        }

        // ------------------------------------------------------------------ UI
        private static Button MakeButton(string text, Color back, Color fore, int width)
        {
            var b = new Button
            {
                Text = text,
                Size = new Size(width, 36),
                Margin = new Padding(0, 0, 10, 0),
                FlatStyle = FlatStyle.Flat,
                BackColor = back,
                ForeColor = fore,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            b.FlatAppearance.BorderSize = 0;
            return b;
        }

        private void BuildUi()
        {
            var root = new Panel { Dock = DockStyle.Fill, Padding = new Padding(24, 12, 24, 16), BackColor = AppColors.LightGray };

            // ----- filter row -----
            var filters = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 48,
                WrapContents = false,
                FlowDirection = FlowDirection.LeftToRight,
                BackColor = Color.Transparent
            };

            _txtSearch.Width = 280;
            _txtSearch.PlaceholderText = "Search username, employee name or ID";
            _txtSearch.Margin = new Padding(0, 6, 10, 0);
            _txtSearch.MaxLength = 50;
            _txtSearch.TextChanged += (s, e) =>
            {
                if (_suppress) return;
                _timer.Stop();
                _timer.Start();
            };
            _txtSearch.KeyDown += async (s, e) =>
            {
                if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; _timer.Stop(); await LoadAsync(); }
            };
            _timer.Tick += async (s, e) => { _timer.Stop(); await LoadAsync(); };

            _cmbRole.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbRole.Width = 160;
            _cmbRole.Margin = new Padding(0, 6, 10, 0);
            _cmbRole.Items.Add("All roles");
            _cmbRole.Items.AddRange(AccountRoles.All);
            _cmbRole.SelectedIndex = 0;
            _cmbRole.SelectedIndexChanged += async (s, e) => { if (!_suppress) await LoadAsync(); };

            _cmbStatus.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbStatus.Width = 140;
            _cmbStatus.Margin = new Padding(0, 6, 10, 0);
            _cmbStatus.Items.AddRange(new object[] { "All", "Active", "Disabled" });
            _cmbStatus.SelectedIndex = 0;
            _cmbStatus.SelectedIndexChanged += async (s, e) => { if (!_suppress) await LoadAsync(); };

            var btnSearch = MakeButton("SEARCH", AppColors.Navy, Color.White, 100);
            btnSearch.Click += async (s, e) => { _timer.Stop(); await LoadAsync(); };

            var btnClear = MakeButton("CLEAR", Color.White, AppColors.Navy, 90);
            btnClear.Click += async (s, e) =>
            {
                _suppress = true;
                _txtSearch.Clear();
                _cmbRole.SelectedIndex = 0;
                _cmbStatus.SelectedIndex = 0;
                _suppress = false;
                await LoadAsync();
            };

            filters.Controls.AddRange(new Control[] { _txtSearch, _cmbRole, _cmbStatus, btnSearch, btnClear });

            // ----- action row -----
            var actions = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 48,
                WrapContents = false,
                FlowDirection = FlowDirection.LeftToRight,
                BackColor = Color.Transparent
            };

            _btnAdd.Click += async (s, e) => await CreateAsync();
            _btnEdit.Click += async (s, e) => await EditAsync();
            _btnToggle.Click += async (s, e) => await ToggleAsync();
            _btnReset.Click += async (s, e) => await ResetAsync();
            _btnDelete.Click += async (s, e) => await DeleteAsync();

            if (_canEdit)
                actions.Controls.AddRange(new Control[] { _btnAdd, _btnEdit, _btnToggle, _btnReset, _btnDelete });

            _lblCount.AutoSize = true;
            _lblCount.ForeColor = AppColors.Muted;
            _lblCount.Margin = new Padding(10, 9, 0, 0);
            actions.Controls.Add(_lblCount);

            var toolbar = new Panel { Dock = DockStyle.Top, Height = 100, BackColor = Color.Transparent };
            toolbar.Controls.Add(actions);
            toolbar.Controls.Add(filters);

            // ----- grid -----
            ConfigureGrid();
            var gridHost = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(1) };
            gridHost.Controls.Add(_grid);

            // ----- details -----
            var details = new Panel { Dock = DockStyle.Bottom, Height = 80, BackColor = Color.White, Padding = new Padding(16, 10, 16, 8) };
            _lblDetails.Dock = DockStyle.Fill;
            _lblDetails.ForeColor = AppColors.Text;
            details.Controls.Add(_lblDetails);

            // Order: Fill first, then Bottom, then Top
            root.Controls.Add(gridHost);
            root.Controls.Add(details);
            root.Controls.Add(toolbar);
            Controls.Add(root);

            UpdateSelectionUi();
        }

        private void ConfigureGrid()
        {
            _grid.Dock = DockStyle.Fill;
            _grid.ReadOnly = true;
            _grid.AutoGenerateColumns = false;
            _grid.AllowUserToAddRows = false;
            _grid.AllowUserToDeleteRows = false;
            _grid.AllowUserToResizeRows = false;
            _grid.RowHeadersVisible = false;
            _grid.MultiSelect = false;
            _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            _grid.BorderStyle = BorderStyle.None;
            _grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            _grid.BackgroundColor = Color.White;
            _grid.GridColor = AppColors.LightGray;
            _grid.EnableHeadersVisualStyles = false;
            _grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            _grid.ColumnHeadersHeight = 36;
            _grid.RowTemplate.Height = 32;
            _grid.ColumnHeadersDefaultCellStyle.BackColor = AppColors.Navy;
            _grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            _grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = AppColors.Navy;
            _grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            _grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(254, 243, 199);
            _grid.DefaultCellStyle.SelectionForeColor = AppColors.Text;
            _grid.DefaultCellStyle.ForeColor = AppColors.Text;

            _grid.Columns.Add(Col("UserId", "ID", 6));
            _grid.Columns.Add(Col("Username", "Username", 16));
            _grid.Columns.Add(Col("EmployeeName", "Employee", 22));
            _grid.Columns.Add(Col("Position", "Position", 13));
            _grid.Columns.Add(Col("Role", "Role", 13));
            _grid.Columns.Add(Col("StatusText", "Status", 14));
            _grid.Columns.Add(Col("LastLoginText", "Last login", 16));

            _grid.CellFormatting += (s, e) =>
            {
                if (e.RowIndex < 0) return;
                if (_grid.Rows[e.RowIndex].DataBoundItem is not UserListItem u) return;

                if (_grid.Columns[e.ColumnIndex].DataPropertyName == "StatusText")
                {
                    e.CellStyle.ForeColor = u.CanLogin ? Green : Red;
                    e.CellStyle.Font = _boldFont;
                }
                else if (!u.CanLogin)
                {
                    e.CellStyle.ForeColor = Gray;
                }
            };

            _grid.SelectionChanged += (s, e) => UpdateSelectionUi();
            _grid.CellDoubleClick += async (s, e) => { if (e.RowIndex >= 0 && _canEdit) await EditAsync(); };
        }

        private static DataGridViewTextBoxColumn Col(string prop, string header, float weight) =>
            new() { DataPropertyName = prop, HeaderText = header, FillWeight = weight };

        // ------------------------------------------------------------------ data
        private UserListItem? Selected => _grid.CurrentRow?.DataBoundItem as UserListItem;

        private static bool IsMe(UserListItem u) => u.UserId == SessionManager.CurrentUser?.UserId;

        private async Task LoadAsync(int? keepId = null)
        {
            int id = ++_loadId;                       // ignore results of older searches
            keepId ??= Selected?.UserId;

            string search = _txtSearch.Text.Trim();
            string role = _cmbRole.SelectedIndex > 0 ? (string)_cmbRole.SelectedItem! : "";
            int active = _cmbStatus.SelectedIndex switch { 1 => 1, 2 => 0, _ => -1 };

            try
            {
                List<UserListItem> items = await Task.Run(() => _service.Search(search, role, active));
                if (IsDisposed || id != _loadId) return;

                _grid.DataSource = items;
                _lblCount.Text = $"{items.Count} account(s)   |   {items.Count(x => x.CanLogin)} can log in";

                if (keepId != null)
                {
                    foreach (DataGridViewRow row in _grid.Rows)
                    {
                        if (row.DataBoundItem is UserListItem u && u.UserId == keepId)
                        {
                            _grid.CurrentCell = row.Cells[0];
                            break;
                        }
                    }
                }
                UpdateSelectionUi();
            }
            catch (UnauthorizedAccessException ex)
            {
                if (!IsDisposed) _lblCount.Text = ex.Message;
            }
            catch (Exception)
            {
                if (!IsDisposed) _lblCount.Text = "Could not load accounts. Please check the database connection.";
            }
        }

        private void UpdateSelectionUi()
        {
            UserListItem? u = Selected;

            _btnEdit.Enabled = u != null;
            _btnReset.Enabled = u != null;
            _btnDelete.Enabled = u != null && !IsMe(u);
            _btnToggle.Enabled = u != null && (!u.IsActive || !IsMe(u));
            _btnToggle.Text = u != null && !u.IsActive ? "ENABLE" : "DISABLE";
            _btnToggle.BackColor = u != null && !u.IsActive ? Green : Gray;

            if (u == null)
            {
                _lblDetails.Text = "Select an account to see the details.";
                return;
            }

            _lblDetails.Text =
                $"{u.Username}   |   Employee: {u.EmployeeName} ({u.Position})   |   Role: {u.Role}   |   Status: {u.StatusText}" + Environment.NewLine +
                $"Created: {u.CreatedAt:yyyy-MM-dd}   |   Last login: {u.LastLoginText}" +
                (IsMe(u) ? "   |   (this is your own account)" : "");
        }

        // ------------------------------------------------------------------ actions
        private async Task CreateAsync()
        {
            List<EmployeeChoice> employees;
            try
            {
                employees = await Task.Run(() => _service.GetAvailableEmployees());
            }
            catch (UnauthorizedAccessException ex)
            {
                ShowMessage(ex.Message, false);
                return;
            }
            catch (Exception)
            {
                ShowMessage("Could not load the employees. Please check the database connection.", false);
                return;
            }
            if (IsDisposed) return;

            if (employees.Count == 0)
            {
                ShowMessage("Every active employee already has a login account.\nAdd a new employee first in the Employees module.", false);
                return;
            }

            using var dlg = new UserEditForm(null, employees, input => Task.Run(() => _service.Create(input)));
            if (dlg.ShowDialog(FindForm()) == DialogResult.OK)
            {
                ShowMessage(dlg.ResultMessage, true);
                await LoadAsync(-1);
            }
        }

        private async Task EditAsync()
        {
            UserListItem? u = Selected;
            if (u == null) return;

            using var dlg = new UserEditForm(u, null, input => Task.Run(() => _service.Update(input)));
            if (dlg.ShowDialog(FindForm()) == DialogResult.OK)
            {
                ShowMessage(dlg.ResultMessage, true);
                await LoadAsync(u.UserId);
            }
        }

        private async Task ToggleAsync()
        {
            UserListItem? u = Selected;
            if (u == null) return;

            bool enable = !u.IsActive;
            if (!enable &&
                MessageBox.Show($"Disable the account \"{u.Username}\"?\nThe user will no longer be able to log in.",
                    "Confirm", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;

            OperationResult result = await Task.Run(() => _service.SetActive(u.UserId, enable));
            if (IsDisposed) return;

            ShowMessage(result.Message, result.Success);
            await LoadAsync(u.UserId);
        }

        private async Task ResetAsync()
        {
            UserListItem? u = Selected;
            if (u == null) return;

            using var dlg = new PasswordForm(
                "Reset password",
                $"Account: {u.Username}   |   {u.EmployeeName}",
                askCurrent: false, allowGenerate: true,
                save: (_, newPwd) => Task.Run(() => _service.ResetPassword(u.UserId, newPwd)));

            if (dlg.ShowDialog(FindForm()) == DialogResult.OK)
                ShowMessage(dlg.ResultMessage + "\nGive the new password to the user and ask them to change it after logging in.", true);
        }

        private async Task DeleteAsync()
        {
            UserListItem? u = Selected;
            if (u == null) return;

            if (MessageBox.Show(
                    $"Delete the account \"{u.Username}\" ({u.EmployeeName})?\n" +
                    "The employee record is kept, but this login will be removed permanently.",
                    "Confirm delete", MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
                    MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                return;

            OperationResult result = await Task.Run(() => _service.Delete(u.UserId));
            if (IsDisposed) return;

            ShowMessage(result.Message, result.Success);
            if (result.Success) await LoadAsync(-1);
        }

        private static void ShowMessage(string message, bool success)
        {
            MessageBox.Show(message,
                success ? "Success" : "Not allowed",
                MessageBoxButtons.OK,
                success ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
        }
    }
}