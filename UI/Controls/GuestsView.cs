using VictoryHotelManagementSystem.BusinessLogic;
using VictoryHotelManagementSystem.Models;
using VictoryHotelManagementSystem.Security;
using VictoryHotelManagementSystem.UI.Theme;

namespace VictoryHotelManagementSystem.UI.Controls
{
    public class GuestsView : UserControl
    {
        private static readonly Color Red = Color.FromArgb(220, 38, 38);

        private readonly GuestService _service = new();
        private readonly bool _canEdit = SessionManager.CanEdit(AppModule.Guests);
        private readonly bool _canDelete = SessionManager.CurrentUser?.Role == UserRoles.Administrator;

        private readonly TextBox _txtSearch = new();
        private readonly DataGridView _grid = new();
        private readonly Label _lblDetails = new();
        private readonly Label _lblCount = new();
        private readonly Button _btnAdd, _btnEdit, _btnDelete, _btnHistory;
        private readonly System.Windows.Forms.Timer _timer = new() { Interval = 350 };

        private int _loadId;
        private bool _suppress;

        public GuestsView()
        {
            Dock = DockStyle.Fill;
            BackColor = AppColors.LightGray;

            _btnAdd = MakeButton("+ REGISTER GUEST", AppColors.Gold, AppColors.Navy, 170);
            _btnEdit = MakeButton("EDIT", AppColors.Navy, Color.White, 90);
            _btnDelete = MakeButton("DELETE", Red, Color.White, 100);
            _btnHistory = MakeButton("HISTORY", Color.FromArgb(37, 99, 235), Color.White, 110);

            BuildUi();
            Load += async (s, e) => await LoadAsync();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _timer.Dispose();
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

            // ----- search row -----
            var filters = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 48,
                WrapContents = false,
                FlowDirection = FlowDirection.LeftToRight,
                BackColor = Color.Transparent
            };

            _txtSearch.Width = 320;
            _txtSearch.PlaceholderText = "Search by name, guest ID or phone";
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

            var btnSearch = MakeButton("SEARCH", AppColors.Navy, Color.White, 100);
            btnSearch.Click += async (s, e) => { _timer.Stop(); await LoadAsync(); };

            var btnClear = MakeButton("CLEAR", Color.White, AppColors.Navy, 90);
            btnClear.Click += async (s, e) =>
            {
                _suppress = true;
                _txtSearch.Clear();
                _suppress = false;
                await LoadAsync();
            };

            filters.Controls.AddRange(new Control[] { _txtSearch, btnSearch, btnClear });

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
            _btnDelete.Click += async (s, e) => await DeleteAsync();
            _btnHistory.Click += (s, e) => ShowHistory();

            if (_canEdit) actions.Controls.AddRange(new Control[] { _btnAdd, _btnEdit });
            if (_canDelete) actions.Controls.Add(_btnDelete);
            actions.Controls.Add(_btnHistory);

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

            _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "GuestId", HeaderText = "ID", FillWeight = 7 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "FullName", HeaderText = "Full name", FillWeight = 22 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Gender", HeaderText = "Gender", FillWeight = 9 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Phone", HeaderText = "Phone", FillWeight = 14 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Email", HeaderText = "Email", FillWeight = 18 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "City", HeaderText = "City", FillWeight = 11 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Country", HeaderText = "Country", FillWeight = 10 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = "ReservationCount",
                HeaderText = "Stays",
                FillWeight = 8,
                DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleCenter }
            });

            _grid.SelectionChanged += (s, e) => UpdateSelectionUi();
            _grid.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) ShowHistory(); };
        }

        // ------------------------------------------------------------------ data
        private Guest? Selected => _grid.CurrentRow?.DataBoundItem as Guest;

        private async Task LoadAsync(int? keepGuestId = null)
        {
            int id = ++_loadId;                       // ignore results of older searches
            keepGuestId ??= Selected?.GuestId;
            string search = _txtSearch.Text.Trim();

            try
            {
                List<Guest> guests = await Task.Run(() => _service.Search(search));
                if (IsDisposed || id != _loadId) return;

                _grid.DataSource = guests;
                _lblCount.Text = $"{guests.Count} guest(s)";

                if (keepGuestId != null)
                {
                    foreach (DataGridViewRow row in _grid.Rows)
                    {
                        if (row.DataBoundItem is Guest g && g.GuestId == keepGuestId)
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
                if (!IsDisposed) _lblCount.Text = "Could not load guests. Please check the database connection.";
            }
        }

        private void UpdateSelectionUi()
        {
            Guest? g = Selected;

            _btnEdit.Enabled = g != null;
            _btnDelete.Enabled = g != null;
            _btnHistory.Enabled = g != null;

            if (g == null)
            {
                _lblDetails.Text = "Select a guest to see the details.";
                return;
            }

            string Dash(string? s) => string.IsNullOrWhiteSpace(s) ? "-" : s;
            _lblDetails.Text =
                $"{g.FullName}   |   {g.Gender}   |   Phone: {g.Phone}   |   Email: {Dash(g.Email)}" + Environment.NewLine +
                $"Address: {Dash(g.Address)}   |   City: {Dash(g.City)}   |   Region: {Dash(g.Region)}   |   Country: {g.Country}";
        }

        // ------------------------------------------------------------------ actions
        private async Task AddAsync()
        {
            using var dlg = new GuestEditForm(null, guest => Task.Run(() => _service.Add(guest)));
            if (dlg.ShowDialog(FindForm()) == DialogResult.OK)
                await LoadAsync();
        }

        private async Task EditAsync()
        {
            Guest? guest = Selected;
            if (guest == null) return;

            using var dlg = new GuestEditForm(guest, edited =>
            {
                edited.GuestId = guest.GuestId;
                return Task.Run(() => _service.Update(edited));
            });

            if (dlg.ShowDialog(FindForm()) == DialogResult.OK)
                await LoadAsync(guest.GuestId);
        }

        private async Task DeleteAsync()
        {
            Guest? guest = Selected;
            if (guest == null) return;

            if (MessageBox.Show($"Delete guest \"{guest.FullName}\"?\nThis cannot be undone.",
                    "Confirm delete", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;

            OperationResult result = await Task.Run(() => _service.Delete(guest.GuestId));
            if (IsDisposed) return;

            ShowResult(result);
            if (result.Success) await LoadAsync(-1);
        }

        private void ShowHistory()
        {
            Guest? guest = Selected;
            if (guest == null) return;

            using var dlg = new GuestHistoryForm(guest);
            dlg.ShowDialog(FindForm());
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