using VictoryHotelManagementSystem.BusinessLogic;
using VictoryHotelManagementSystem.Models;
using VictoryHotelManagementSystem.Security;
using VictoryHotelManagementSystem.UI.Theme;

namespace VictoryHotelManagementSystem.UI.Controls
{
    public class ReservationsView : UserControl
    {
        private static readonly Color Green = Color.FromArgb(22, 163, 74);
        private static readonly Color Red = Color.FromArgb(220, 38, 38);
        private static readonly Color Blue = Color.FromArgb(37, 99, 235);
        private static readonly Color Gray = Color.FromArgb(107, 114, 128);
        private static readonly Color Amber = Color.FromArgb(180, 130, 10);

        private readonly ReservationService _service = new();
        private readonly bool _canEdit = SessionManager.CanEdit(AppModule.Reservations);

        private readonly TextBox _txtSearch = new();
        private readonly ComboBox _cmbStatus = new();
        private readonly DataGridView _grid = new();
        private readonly Label _lblDetails = new();
        private readonly Label _lblCount = new();
        private readonly Button _btnNew, _btnEdit, _btnCancel;
        private readonly System.Windows.Forms.Timer _timer = new() { Interval = 350 };
        private readonly Font _boldFont = new("Segoe UI", 9.5F, FontStyle.Bold);

        private int _loadId;
        private bool _suppress;

        public ReservationsView()
        {
            Dock = DockStyle.Fill;
            BackColor = AppColors.LightGray;

            _btnNew = MakeButton("+ NEW RESERVATION", AppColors.Gold, AppColors.Navy, 190);
            _btnEdit = MakeButton("EDIT", AppColors.Navy, Color.White, 90);
            _btnCancel = MakeButton("CANCEL RESERVATION", Red, Color.White, 200);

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

            _txtSearch.Width = 300;
            _txtSearch.PlaceholderText = "Search guest, phone, room or reservation ID";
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

            _cmbStatus.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbStatus.Width = 160;
            _cmbStatus.Margin = new Padding(0, 6, 10, 0);
            _cmbStatus.Items.Add("All statuses");
            _cmbStatus.Items.AddRange(ReservationStatuses.All);
            _cmbStatus.SelectedIndex = 0;
            _cmbStatus.SelectedIndexChanged += async (s, e) => { if (!_suppress) await LoadAsync(); };

            var btnSearch = MakeButton("SEARCH", AppColors.Navy, Color.White, 100);
            btnSearch.Click += async (s, e) => { _timer.Stop(); await LoadAsync(); };

            var btnClear = MakeButton("CLEAR", Color.White, AppColors.Navy, 90);
            btnClear.Click += async (s, e) =>
            {
                _suppress = true;
                _txtSearch.Clear();
                _cmbStatus.SelectedIndex = 0;
                _suppress = false;
                await LoadAsync();
            };

            filters.Controls.AddRange(new Control[] { _txtSearch, _cmbStatus, btnSearch, btnClear });

            // ----- action row -----
            var actions = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 48,
                WrapContents = false,
                FlowDirection = FlowDirection.LeftToRight,
                BackColor = Color.Transparent
            };

            _btnNew.Click += async (s, e) => await NewAsync();
            _btnEdit.Click += async (s, e) => await EditAsync();
            _btnCancel.Click += async (s, e) => await CancelReservationAsync();

            if (_canEdit)
                actions.Controls.AddRange(new Control[] { _btnNew, _btnEdit, _btnCancel });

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
            var centerStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleCenter };
            var moneyStyle = new DataGridViewCellStyle { Format = "N2", Alignment = DataGridViewContentAlignment.MiddleRight };

            _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "ReservationId", HeaderText = "ID", FillWeight = 7 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "GuestName", HeaderText = "Guest", FillWeight = 22 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "RoomNumber", HeaderText = "Room", FillWeight = 8 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "CheckIn", HeaderText = "Check-in", FillWeight = 12, DefaultCellStyle = dateStyle });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "CheckOut", HeaderText = "Check-out", FillWeight = 12, DefaultCellStyle = dateStyle });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Nights", HeaderText = "Nights", FillWeight = 7, DefaultCellStyle = centerStyle });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Estimated", HeaderText = "Total (ETB)", FillWeight = 13, DefaultCellStyle = moneyStyle });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Status", HeaderText = "Status", FillWeight = 12 });

            _grid.CellFormatting += (s, e) =>
            {
                if (e.RowIndex < 0) return;
                if (_grid.Columns[e.ColumnIndex].DataPropertyName != "Status") return;

                e.CellStyle.ForeColor = (e.Value as string) switch
                {
                    "Pending" => Amber,
                    "Confirmed" => Blue,
                    "Checked-In" => Green,
                    "Checked-Out" => Gray,
                    "Cancelled" => Red,
                    _ => AppColors.Text
                };
                e.CellStyle.Font = _boldFont;
            };

            _grid.SelectionChanged += (s, e) => UpdateSelectionUi();
            _grid.CellDoubleClick += async (s, e) =>
            {
                if (e.RowIndex >= 0 && _canEdit && Selected != null && ReservationStatuses.IsEditable(Selected.Status))
                    await EditAsync();
            };
        }

        // ------------------------------------------------------------------ data
        private Reservation? Selected => _grid.CurrentRow?.DataBoundItem as Reservation;

        private async Task LoadAsync(int? keepId = null)
        {
            int id = ++_loadId;                       // ignore results of older searches
            keepId ??= Selected?.ReservationId;

            string search = _txtSearch.Text.Trim();
            string status = _cmbStatus.SelectedIndex > 0 ? (string)_cmbStatus.SelectedItem! : "";

            try
            {
                List<Reservation> items = await Task.Run(() => _service.Search(search, status));
                if (IsDisposed || id != _loadId) return;

                _grid.DataSource = items;
                _lblCount.Text = $"{items.Count} reservation(s)";

                if (keepId != null)
                {
                    foreach (DataGridViewRow row in _grid.Rows)
                    {
                        if (row.DataBoundItem is Reservation r && r.ReservationId == keepId)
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
                if (!IsDisposed) _lblCount.Text = "Could not load reservations. Please check the database connection.";
            }
        }

        private void UpdateSelectionUi()
        {
            Reservation? r = Selected;
            bool editable = r != null && ReservationStatuses.IsEditable(r.Status);

            _btnEdit.Enabled = editable;
            _btnCancel.Enabled = editable;

            if (r == null)
            {
                _lblDetails.Text = "Select a reservation to see the details.";
                return;
            }

            string notes = string.IsNullOrWhiteSpace(r.Notes) ? "-" : r.Notes!;
            _lblDetails.Text =
                $"Reservation #{r.ReservationId}   |   {r.GuestName} ({r.GuestPhone})   |   Room {r.RoomNumber} ({r.RoomType})   |   Status: {r.Status}" + Environment.NewLine +
                $"{r.CheckIn:yyyy-MM-dd} to {r.CheckOut:yyyy-MM-dd}   |   {r.Nights} night(s) x {r.Rate:N2} = {r.Estimated:N2} ETB   |   Booked on {r.ReservedOn:yyyy-MM-dd} by {r.EmployeeName}" + Environment.NewLine +
                $"Notes: {notes}";
        }

        // ------------------------------------------------------------------ actions
        private async Task NewAsync()
        {
            using var dlg = new ReservationEditForm(_service, null);
            if (dlg.ShowDialog(FindForm()) == DialogResult.OK)
            {
                ShowMessage(dlg.ResultMessage, true);
                await LoadAsync(-1);
            }
        }

        private async Task EditAsync()
        {
            Reservation? res = Selected;
            if (res == null || !ReservationStatuses.IsEditable(res.Status)) return;

            using var dlg = new ReservationEditForm(_service, res);
            if (dlg.ShowDialog(FindForm()) == DialogResult.OK)
            {
                ShowMessage(dlg.ResultMessage, true);
                await LoadAsync(res.ReservationId);
            }
        }

        private async Task CancelReservationAsync()
        {
            Reservation? res = Selected;
            if (res == null || !ReservationStatuses.IsEditable(res.Status)) return;

            if (MessageBox.Show(
                    $"Cancel reservation #{res.ReservationId} for {res.GuestName} (room {res.RoomNumber})?",
                    "Confirm cancel", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;

            OperationResult result = await Task.Run(() => _service.Cancel(res.ReservationId));
            if (IsDisposed) return;

            ShowMessage(result.Message, result.Success);
            await LoadAsync(res.ReservationId);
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