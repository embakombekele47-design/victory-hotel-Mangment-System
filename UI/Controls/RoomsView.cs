using VictoryHotelManagementSystem.BusinessLogic;
using VictoryHotelManagementSystem.Models;
using VictoryHotelManagementSystem.Security;
using VictoryHotelManagementSystem.UI.Theme;

namespace VictoryHotelManagementSystem.UI.Controls
{
    public class RoomsView : UserControl
    {
        private static readonly Color Green = Color.FromArgb(22, 163, 74);
        private static readonly Color Red = Color.FromArgb(220, 38, 38);
        private static readonly Color Gray = Color.FromArgb(107, 114, 128);

        private readonly RoomService _service = new();
        private readonly bool _canEdit = SessionManager.CanEdit(AppModule.Rooms);

        private readonly TextBox _txtSearch = new();
        private readonly ComboBox _cmbType = new();
        private readonly ComboBox _cmbStatus = new();
        private readonly DataGridView _grid = new();
        private readonly Label _lblDetails = new();
        private readonly Label _lblCount = new();
        private readonly Button _btnAdd, _btnEdit, _btnDelete, _btnMaint;
        private readonly System.Windows.Forms.Timer _timer = new() { Interval = 350 };
        private readonly Font _boldFont = new("Segoe UI", 9.5F, FontStyle.Bold);

        private int _loadId;
        private bool _suppress;

        public RoomsView()
        {
            Dock = DockStyle.Fill;
            BackColor = AppColors.LightGray;

            _btnAdd = MakeButton("+ ADD ROOM", AppColors.Gold, AppColors.Navy, 130);
            _btnEdit = MakeButton("EDIT", AppColors.Navy, Color.White, 90);
            _btnDelete = MakeButton("DELETE", Red, Color.White, 100);
            _btnMaint = MakeButton("SET MAINTENANCE", Gray, Color.White, 170);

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

            _txtSearch.Width = 260;
            _txtSearch.PlaceholderText = "Search room number or description";
            _txtSearch.Margin = new Padding(0, 6, 10, 0);
            _txtSearch.MaxLength = 50;
            _txtSearch.TextChanged += (s, e) =>
            {
                if (_suppress) return;
                _timer.Stop();
                _timer.Start();     // wait until the user stops typing
            };
            _txtSearch.KeyDown += async (s, e) =>
            {
                if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; _timer.Stop(); await LoadAsync(); }
            };
            _timer.Tick += async (s, e) => { _timer.Stop(); await LoadAsync(); };

            _cmbType.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbType.Width = 150;
            _cmbType.Margin = new Padding(0, 6, 10, 0);
            _cmbType.Items.Add("All types");
            _cmbType.Items.AddRange(RoomTypes.All);
            _cmbType.SelectedIndex = 0;
            _cmbType.SelectedIndexChanged += async (s, e) => { if (!_suppress) await LoadAsync(); };

            _cmbStatus.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbStatus.Width = 150;
            _cmbStatus.Margin = new Padding(0, 6, 10, 0);
            _cmbStatus.Items.Add("All statuses");
            _cmbStatus.Items.AddRange(RoomDisplayStatus.All);
            _cmbStatus.SelectedIndex = 0;
            _cmbStatus.SelectedIndexChanged += async (s, e) => { if (!_suppress) await LoadAsync(); };

            var btnSearch = MakeButton("SEARCH", AppColors.Navy, Color.White, 100);
            btnSearch.Click += async (s, e) => { _timer.Stop(); await LoadAsync(); };

            var btnClear = MakeButton("CLEAR", AppColors.LightGray, AppColors.Navy, 90);
            btnClear.BackColor = Color.White;
            btnClear.Click += async (s, e) =>
            {
                _suppress = true;
                _txtSearch.Clear();
                _cmbType.SelectedIndex = 0;
                _cmbStatus.SelectedIndex = 0;
                _suppress = false;
                await LoadAsync();
            };

            filters.Controls.AddRange(new Control[] { _txtSearch, _cmbType, _cmbStatus, btnSearch, btnClear });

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
            _btnMaint.Click += async (s, e) => await ToggleMaintenanceAsync();

            if (_canEdit)
                actions.Controls.AddRange(new Control[] { _btnAdd, _btnEdit, _btnDelete, _btnMaint });

            _lblCount.AutoSize = true;
            _lblCount.ForeColor = AppColors.Muted;
            _lblCount.Margin = new Padding(10, 9, 0, 0);
            actions.Controls.Add(_lblCount);

            var toolbar = new Panel { Dock = DockStyle.Top, Height = 100, BackColor = Color.Transparent };
            toolbar.Controls.Add(actions);   // added first  -> ends up below
            toolbar.Controls.Add(filters);   // added second -> on top

            // ----- grid -----
            ConfigureGrid();
            var gridHost = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(1) };
            gridHost.Controls.Add(_grid);

            // ----- details -----
            var details = new Panel { Dock = DockStyle.Bottom, Height = 76, BackColor = Color.White, Padding = new Padding(16, 10, 16, 8) };
            _lblDetails.Dock = DockStyle.Fill;
            _lblDetails.ForeColor = AppColors.Text;
            _lblDetails.Text = "Select a room to see its details.";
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

            _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "RoomNumber", HeaderText = "Room No", FillWeight = 14 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "RoomType", HeaderText = "Type", FillWeight = 16 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = "Price",
                HeaderText = "Price (ETB)",
                FillWeight = 18,
                DefaultCellStyle = new DataGridViewCellStyle { Format = "N2", Alignment = DataGridViewContentAlignment.MiddleRight }
            });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "DisplayStatus", HeaderText = "Status", FillWeight = 18 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Description", HeaderText = "Description", FillWeight = 34 });

            _grid.CellFormatting += (s, e) =>
            {
                if (e.RowIndex < 0) return;
                if (_grid.Columns[e.ColumnIndex].DataPropertyName != "DisplayStatus") return;

                e.CellStyle.ForeColor = (e.Value as string) switch
                {
                    "Available" => Green,
                    "Occupied" => Red,
                    "Reserved" => Color.FromArgb(180, 130, 10),
                    "Maintenance" => Gray,
                    _ => AppColors.Text
                };
                e.CellStyle.Font = _boldFont;
            };

            _grid.SelectionChanged += (s, e) => UpdateSelectionUi();
            _grid.CellDoubleClick += async (s, e) => { if (e.RowIndex >= 0 && _canEdit) await EditAsync(); };
        }

        // ------------------------------------------------------------------ data
        private Room? Selected => _grid.CurrentRow?.DataBoundItem as Room;

        private async Task LoadAsync(int? keepRoomId = null)
        {
            int id = ++_loadId;                       // ignore results of older searches
            keepRoomId ??= Selected?.RoomId;

            string search = _txtSearch.Text.Trim();
            string type = _cmbType.SelectedIndex > 0 ? (string)_cmbType.SelectedItem! : "";
            string status = _cmbStatus.SelectedIndex > 0 ? (string)_cmbStatus.SelectedItem! : "";

            try
            {
                List<Room> rooms = await Task.Run(() => _service.Search(search, type, status));
                if (IsDisposed || id != _loadId) return;

                _grid.DataSource = rooms;
                _lblCount.Text = $"{rooms.Count} room(s)";

                if (keepRoomId != null)
                {
                    foreach (DataGridViewRow row in _grid.Rows)
                    {
                        if (row.DataBoundItem is Room r && r.RoomId == keepRoomId)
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
                if (!IsDisposed) _lblCount.Text = "Could not load rooms. Please check the database connection.";
            }
        }

        private void UpdateSelectionUi()
        {
            Room? r = Selected;

            _btnEdit.Enabled = r != null;
            _btnDelete.Enabled = r != null;
            _btnMaint.Enabled = r != null;
            _btnMaint.Text = r?.DisplayStatus == RoomDisplayStatusMaintenance
                ? "RETURN TO SERVICE"
                : "SET MAINTENANCE";

            if (r == null)
            {
                _lblDetails.Text = "Select a room to see its details.";
                return;
            }

            string desc = string.IsNullOrWhiteSpace(r.Description) ? "-" : r.Description!;
            _lblDetails.Text =
                $"Room {r.RoomNumber}   |   {r.RoomType}   |   {r.Price:N2} ETB per night   |   Status: {r.DisplayStatus}" +
                Environment.NewLine + $"Description: {desc}";
        }

        private const string RoomDisplayStatusMaintenance = "Maintenance";

        // ------------------------------------------------------------------ actions
        private async Task AddAsync()
        {
            using var dlg = new RoomEditForm(null, room => Task.Run(() => _service.Add(room)));
            if (dlg.ShowDialog(FindForm()) == DialogResult.OK)
                await LoadAsync();
        }

        private async Task EditAsync()
        {
            Room? room = Selected;
            if (room == null) return;

            using var dlg = new RoomEditForm(room, edited =>
            {
                edited.RoomId = room.RoomId;
                return Task.Run(() => _service.Update(edited));
            });

            if (dlg.ShowDialog(FindForm()) == DialogResult.OK)
                await LoadAsync(room.RoomId);
        }

        private async Task DeleteAsync()
        {
            Room? room = Selected;
            if (room == null) return;

            if (MessageBox.Show($"Delete room {room.RoomNumber}?\nThis cannot be undone.",
                    "Confirm delete", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;

            OperationResult result = await Task.Run(() => _service.Delete(room.RoomId));
            if (IsDisposed) return;

            Show(result);
            if (result.Success) await LoadAsync(-1);
        }

        private async Task ToggleMaintenanceAsync()
        {
            Room? room = Selected;
            if (room == null) return;

            bool setOn = room.DisplayStatus != RoomDisplayStatusMaintenance;

            OperationResult result = await Task.Run(() => _service.SetMaintenance(room.RoomId, setOn));
            if (IsDisposed) return;

            Show(result);
            await LoadAsync(room.RoomId);
        }

        private static void Show(OperationResult result)
        {
            MessageBox.Show(result.Message,
                result.Success ? "Success" : "Not allowed",
                MessageBoxButtons.OK,
                result.Success ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
        }
    }
}