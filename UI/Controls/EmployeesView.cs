using VictoryHotelManagementSystem.BusinessLogic;
using VictoryHotelManagementSystem.Models;
using VictoryHotelManagementSystem.Security;
using VictoryHotelManagementSystem.UI.Theme;

namespace VictoryHotelManagementSystem.UI.Controls
{
    public class EmployeesView : UserControl
    {
        private static readonly Color Green = Color.FromArgb(22, 163, 74);
        private static readonly Color Red = Color.FromArgb(220, 38, 38);
        private static readonly Color Gray = Color.FromArgb(107, 114, 128);

        private readonly EmployeeService _service = new();
        private readonly bool _canEdit = SessionManager.CanEdit(AppModule.Employees);
        private readonly bool _showSalary = EmployeeService.CanSeeSalary;

        private readonly TextBox _txtSearch = new();
        private readonly ComboBox _cmbPosition = new();
        private readonly ComboBox _cmbStatus = new();
        private readonly DataGridView _grid = new();
        private readonly Label _lblDetails = new();
        private readonly Label _lblCount = new();
        private readonly Button _btnAdd, _btnEdit, _btnToggle, _btnDelete;
        private readonly System.Windows.Forms.Timer _timer = new() { Interval = 350 };
        private readonly Font _boldFont = new("Segoe UI", 9.5F, FontStyle.Bold);

        private int _loadId;
        private bool _suppress;

        public EmployeesView()
        {
            Dock = DockStyle.Fill;
            BackColor = AppColors.LightGray;

            _btnAdd = MakeButton("+ ADD EMPLOYEE", AppColors.Gold, AppColors.Navy, 160);
            _btnEdit = MakeButton("EDIT", AppColors.Navy, Color.White, 90);
            _btnToggle = MakeButton("DEACTIVATE", Gray, Color.White, 130);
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
            _txtSearch.PlaceholderText = "Search name, phone, ID or position";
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

            _cmbPosition.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbPosition.Width = 160;
            _cmbPosition.Margin = new Padding(0, 6, 10, 0);
            _cmbPosition.Items.Add("All positions");
            _cmbPosition.Items.AddRange(EmployeePositions.All);
            _cmbPosition.SelectedIndex = 0;
            _cmbPosition.SelectedIndexChanged += async (s, e) => { if (!_suppress) await LoadAsync(); };

            _cmbStatus.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbStatus.Width = 140;
            _cmbStatus.Margin = new Padding(0, 6, 10, 0);
            _cmbStatus.Items.AddRange(new object[] { "All", "Active", "Inactive" });
            _cmbStatus.SelectedIndex = 0;
            _cmbStatus.SelectedIndexChanged += async (s, e) => { if (!_suppress) await LoadAsync(); };

            var btnSearch = MakeButton("SEARCH", AppColors.Navy, Color.White, 100);
            btnSearch.Click += async (s, e) => { _timer.Stop(); await LoadAsync(); };

            var btnClear = MakeButton("CLEAR", Color.White, AppColors.Navy, 90);
            btnClear.Click += async (s, e) =>
            {
                _suppress = true;
                _txtSearch.Clear();
                _cmbPosition.SelectedIndex = 0;
                _cmbStatus.SelectedIndex = 0;
                _suppress = false;
                await LoadAsync();
            };

            filters.Controls.AddRange(new Control[] { _txtSearch, _cmbPosition, _cmbStatus, btnSearch, btnClear });

            // ----- action row -----
            var actions = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 48,
                WrapContents = false,
                FlowDirection = FlowDirection.LeftToRight,
                BackColor = Color.Transparent
            };

            _btnAdd.Click += async (s, e) => await AddAsync();
            _btnEdit.Click += async (s, e) => await EditAsync();
            _btnToggle.Click += async (s, e) => await ToggleAsync();
            _btnDelete.Click += async (s, e) => await DeleteAsync();

            if (_canEdit)
                actions.Controls.AddRange(new Control[] { _btnAdd, _btnEdit, _btnToggle, _btnDelete });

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
            var details = new Panel { Dock = DockStyle.Bottom, Height = 86, BackColor = Color.White, Padding = new Padding(16, 10, 16, 8) };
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

            var dateStyle = new DataGridViewCellStyle { Format = "yyyy-MM-dd" };
            var moneyStyle = new DataGridViewCellStyle { Format = "N2", Alignment = DataGridViewContentAlignment.MiddleRight };

            _grid.Columns.Add(Col("EmployeeId", "ID", 6));
            _grid.Columns.Add(Col("FullName", "Full name", 22));
            _grid.Columns.Add(Col("Gender", "Gender", 8));
            _grid.Columns.Add(Col("Phone", "Phone", 13));
            _grid.Columns.Add(Col("Position", "Position", 13));
            if (_showSalary)
                _grid.Columns.Add(Col("Salary", "Salary (ETB)", 12, moneyStyle));
            _grid.Columns.Add(Col("HireDate", "Hired", 11, dateStyle));
            _grid.Columns.Add(Col("AccountText", "Login", 11));
            _grid.Columns.Add(Col("StatusText", "Status", 9));

            _grid.CellFormatting += (s, e) =>
            {
                if (e.RowIndex < 0) return;
                if (_grid.Rows[e.RowIndex].DataBoundItem is not Employee emp) return;

                if (_grid.Columns[e.ColumnIndex].DataPropertyName == "StatusText")
                {
                    e.CellStyle.ForeColor = emp.IsActive ? Green : Red;
                    e.CellStyle.Font = _boldFont;
                }
                else if (!emp.IsActive)
                {
                    e.CellStyle.ForeColor = Gray;
                }
            };

            _grid.SelectionChanged += (s, e) => UpdateSelectionUi();
            _grid.CellDoubleClick += async (s, e) => { if (e.RowIndex >= 0 && _canEdit) await EditAsync(); };
        }

        private static DataGridViewTextBoxColumn Col(string prop, string header, float weight, DataGridViewCellStyle? style = null)
        {
            var c = new DataGridViewTextBoxColumn { DataPropertyName = prop, HeaderText = header, FillWeight = weight };
            if (style != null) c.DefaultCellStyle = style;
            return c;
        }

        // ------------------------------------------------------------------ data
        private Employee? Selected => _grid.CurrentRow?.DataBoundItem as Employee;

        private bool IsMe(Employee e) => e.EmployeeId == SessionManager.CurrentUser?.EmployeeId;

        private async Task LoadAsync(int? keepId = null)
        {
            int id = ++_loadId;                       // ignore results of older searches
            keepId ??= Selected?.EmployeeId;

            string search = _txtSearch.Text.Trim();
            string position = _cmbPosition.SelectedIndex > 0 ? (string)_cmbPosition.SelectedItem! : "";
            int active = _cmbStatus.SelectedIndex switch { 1 => 1, 2 => 0, _ => -1 };

            try
            {
                List<Employee> items = await Task.Run(() => _service.Search(search, position, active));
                if (IsDisposed || id != _loadId) return;

                _grid.DataSource = items;
                _lblCount.Text = $"{items.Count} employee(s)   |   {items.Count(x => x.IsActive)} active";

                if (keepId != null)
                {
                    foreach (DataGridViewRow row in _grid.Rows)
                    {
                        if (row.DataBoundItem is Employee emp && emp.EmployeeId == keepId)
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
                if (!IsDisposed) _lblCount.Text = "Could not load employees. Run 04_Employee_Update.sql and check the database connection.";
            }
        }

        private void UpdateSelectionUi()
        {
            Employee? emp = Selected;

            _btnEdit.Enabled = emp != null;
            _btnToggle.Enabled = emp != null && (!emp.IsActive || !IsMe(emp));
            _btnDelete.Enabled = emp != null && !IsMe(emp);
            _btnToggle.Text = emp != null && !emp.IsActive ? "ACTIVATE" : "DEACTIVATE";
            _btnToggle.BackColor = emp != null && !emp.IsActive ? Green : Gray;

            if (emp == null)
            {
                _lblDetails.Text = "Select an employee to see the details.";
                return;
            }

            string resp = string.IsNullOrWhiteSpace(emp.Responsibilities) ? "-" : emp.Responsibilities!;
            string salary = _showSalary ? $"   |   Salary: {emp.Salary:N2} ETB" : "";
            _lblDetails.Text =
                $"{emp.FullName}   |   {emp.Gender}   |   Phone: {emp.Phone}   |   {emp.Position}{salary}" + Environment.NewLine +
                $"Hired: {emp.HireDate:yyyy-MM-dd}   |   Login account: {emp.AccountText}   |   Status: {emp.StatusText}" + Environment.NewLine +
                $"Responsibilities: {resp}";
        }

        // ------------------------------------------------------------------ actions
        private async Task AddAsync()
        {
            using var dlg = new EmployeeEditForm(null, emp => Task.Run(() => _service.Add(emp)));
            if (dlg.ShowDialog(FindForm()) == DialogResult.OK)
                await LoadAsync(-1);
        }

        private async Task EditAsync()
        {
            Employee? emp = Selected;
            if (emp == null) return;

            // The grid copy may have a hidden salary only for non-admins, who cannot edit anyway.
            using var dlg = new EmployeeEditForm(emp, edited =>
            {
                edited.EmployeeId = emp.EmployeeId;
                return Task.Run(() => _service.Update(edited));
            });

            if (dlg.ShowDialog(FindForm()) == DialogResult.OK)
                await LoadAsync(emp.EmployeeId);
        }

        private async Task ToggleAsync()
        {
            Employee? emp = Selected;
            if (emp == null) return;

            bool activate = !emp.IsActive;
            if (!activate)
            {
                string warn = string.IsNullOrEmpty(emp.Username)
                    ? $"Deactivate {emp.FullName}?"
                    : $"Deactivate {emp.FullName}?\nThis employee will no longer be able to log in ({emp.Username}).";
                if (MessageBox.Show(warn, "Confirm", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                    return;
            }

            OperationResult result = await Task.Run(() => _service.SetActive(emp.EmployeeId, activate));
            if (IsDisposed) return;

            ShowResult(result);
            await LoadAsync(emp.EmployeeId);
        }

        private async Task DeleteAsync()
        {
            Employee? emp = Selected;
            if (emp == null) return;

            if (MessageBox.Show($"Delete employee \"{emp.FullName}\"?\nThis cannot be undone.",
                    "Confirm delete", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;

            OperationResult result = await Task.Run(() => _service.Delete(emp.EmployeeId));
            if (IsDisposed) return;

            ShowResult(result);
            if (result.Success) await LoadAsync(-1);
        }

        private static void ShowResult(OperationResult result)
        {
            MessageBox.Show(result.Message,
                result.Success ? "Success" : "Not allowed",
                MessageBoxButtons.OK,
                result.Success ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
        }
    }
}