using VictoryHotelManagementSystem.BusinessLogic;
using VictoryHotelManagementSystem.Models;
using VictoryHotelManagementSystem.Security;
using VictoryHotelManagementSystem.UI.Theme;

namespace VictoryHotelManagementSystem.UI.Controls
{
    public enum StayMode { CheckIn, CheckOut }

    public class StayView : UserControl
    {
        private static readonly Color Green = Color.FromArgb(22, 163, 74);
        private static readonly Color Red = Color.FromArgb(220, 38, 38);
        private static readonly Color Amber = Color.FromArgb(180, 130, 10);
        private static readonly Color Gray = Color.FromArgb(107, 114, 128);

        private readonly StayMode _mode;
        private readonly AppModule _module;
        private readonly StayService _service = new();
        private readonly bool _canEdit;

        private readonly TextBox _txtSearch = new();
        private readonly DataGridView _grid = new();
        private readonly Label _lblDetails = new();
        private readonly Label _lblCount = new();
        private readonly Button _btnAction;
        private readonly System.Windows.Forms.Timer _timer = new() { Interval = 350 };
        private readonly Font _boldFont = new("Segoe UI", 9.5F, FontStyle.Bold);

        private int _loadId;
        private bool _suppress;

        public StayView(StayMode mode)
        {
            _mode = mode;
            _module = mode == StayMode.CheckIn ? AppModule.CheckIn : AppModule.CheckOut;
            _canEdit = SessionManager.CanEdit(_module);

            Dock = DockStyle.Fill;
            BackColor = AppColors.LightGray;

            _btnAction = MakeButton(
                mode == StayMode.CheckIn ? "CHECK IN SELECTED GUEST" : "CHECK OUT SELECTED GUEST",
                AppColors.Gold, AppColors.Navy, 260);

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

            var btnRefresh = MakeButton("REFRESH", Color.White, AppColors.Navy, 100);
            btnRefresh.Click += async (s, e) => await LoadAsync();

            filters.Controls.AddRange(new Control[] { _txtSearch, btnSearch, btnClear, btnRefresh });

            // ----- action row -----
            var actions = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 48,
                WrapContents = false,
                FlowDirection = FlowDirection.LeftToRight,
                BackColor = Color.Transparent
            };

            _btnAction.Click += async (s, e) =>
            {
                if (_mode == StayMode.CheckIn) await CheckInAsync();
                else await CheckOutAsync();
            };
            if (_canEdit) actions.Controls.Add(_btnAction);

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
            var timeStyle = new DataGridViewCellStyle { Format = "yyyy-MM-dd HH:mm" };
            var centerStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleCenter };
            var moneyStyle = new DataGridViewCellStyle { Format = "N2", Alignment = DataGridViewContentAlignment.MiddleRight };

            _grid.Columns.Add(Col("ReservationId", "Res. ID", 8));
            _grid.Columns.Add(Col("GuestName", "Guest", 20));
            _grid.Columns.Add(Col("GuestPhone", "Phone", 13));
            _grid.Columns.Add(Col("RoomNumber", "Room", 7));

            if (_mode == StayMode.CheckIn)
            {
                _grid.Columns.Add(Col("PlannedCheckIn", "Check-in", 11, dateStyle));
                _grid.Columns.Add(Col("PlannedCheckOut", "Check-out", 11, dateStyle));
                _grid.Columns.Add(Col("Nights", "Nights", 7, centerStyle));
                _grid.Columns.Add(Col("Estimated", "Total (ETB)", 12, moneyStyle));
                _grid.Columns.Add(Col("ArrivalFlag", "Readiness", 18));
            }
            else
            {
                _grid.Columns.Add(Col("ActualCheckIn", "Checked in at", 15, timeStyle));
                _grid.Columns.Add(Col("PlannedCheckOut", "Planned out", 11, dateStyle));
                _grid.Columns.Add(Col("BillTotal", "Bill (ETB)", 11, moneyStyle));
                _grid.Columns.Add(Col("AmountPaid", "Paid (ETB)", 11, moneyStyle));
                _grid.Columns.Add(Col("Balance", "Balance (ETB)", 11, moneyStyle));
                _grid.Columns.Add(Col("StayFlag", "Stay", 10));
            }

            _grid.CellFormatting += (s, e) =>
            {
                if (e.RowIndex < 0) return;
                string prop = _grid.Columns[e.ColumnIndex].DataPropertyName;
                string? text = e.Value as string;

                if (prop == "ArrivalFlag")
                {
                    e.CellStyle.ForeColor = text switch
                    {
                        "Ready" => Green,
                        "Arrives later" => Amber,
                        _ => Red
                    };
                    e.CellStyle.Font = _boldFont;
                }
                else if (prop == "StayFlag")
                {
                    e.CellStyle.ForeColor = text switch
                    {
                        "Overdue" => Red,
                        "Due today" => Amber,
                        _ => Green
                    };
                    e.CellStyle.Font = _boldFont;
                }
                else if (prop == "Balance" && e.Value is decimal d && d > 0)
                {
                    e.CellStyle.ForeColor = Red;
                    e.CellStyle.Font = _boldFont;
                }
            };

            _grid.SelectionChanged += (s, e) => UpdateSelectionUi();
        }

        private static DataGridViewTextBoxColumn Col(string prop, string header, float weight, DataGridViewCellStyle? style = null)
        {
            var c = new DataGridViewTextBoxColumn { DataPropertyName = prop, HeaderText = header, FillWeight = weight };
            if (style != null) c.DefaultCellStyle = style;
            return c;
        }

        // ------------------------------------------------------------------ data
        private StayItem? Selected => _grid.CurrentRow?.DataBoundItem as StayItem;

        private async Task LoadAsync(int? keepId = null)
        {
            int id = ++_loadId;                       // ignore results of older searches
            keepId ??= Selected?.ReservationId;
            string search = _txtSearch.Text.Trim();

            try
            {
                List<StayItem> items = await Task.Run(() =>
                    _mode == StayMode.CheckIn ? _service.GetArrivals(search) : _service.GetInHouse(search));
                if (IsDisposed || id != _loadId) return;

                _grid.DataSource = items;
                _lblCount.Text = _mode == StayMode.CheckIn
                    ? $"{items.Count} reservation(s) waiting for check-in"
                    : $"{items.Count} guest(s) in the hotel";

                if (keepId != null)
                {
                    foreach (DataGridViewRow row in _grid.Rows)
                    {
                        if (row.DataBoundItem is StayItem it && it.ReservationId == keepId)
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
                if (!IsDisposed) _lblCount.Text = "Could not load the list. Please check the database connection.";
            }
        }

        private void UpdateSelectionUi()
        {
            StayItem? s = Selected;

            _btnAction.Enabled = s != null && (_mode == StayMode.CheckOut || s.CanCheckIn);

            if (s == null)
            {
                _lblDetails.Text = _mode == StayMode.CheckIn
                    ? "Select a confirmed reservation to check the guest in."
                    : "Select a guest to check out.";
                return;
            }

            if (_mode == StayMode.CheckIn)
            {
                _lblDetails.Text =
                    $"Reservation #{s.ReservationId}   |   {s.GuestName} ({s.GuestPhone}), Guest ID {s.GuestId}   |   Room {s.RoomNumber} ({s.RoomType})" + Environment.NewLine +
                    $"{s.PlannedCheckIn:yyyy-MM-dd} to {s.PlannedCheckOut:yyyy-MM-dd}   |   {s.Nights} night(s) x {s.Rate:N2} = {s.Estimated:N2} ETB" + Environment.NewLine +
                    $"Status: {s.ArrivalFlag}";
            }
            else
            {
                _lblDetails.Text =
                    $"Reservation #{s.ReservationId}   |   {s.GuestName} ({s.GuestPhone})   |   Room {s.RoomNumber} ({s.RoomType})" + Environment.NewLine +
                    $"Checked in {s.ActualCheckIn:yyyy-MM-dd HH:mm}   |   Planned check-out {s.PlannedCheckOut:yyyy-MM-dd}   |   {s.StayFlag}" + Environment.NewLine +
                    $"Bill {s.BillTotal:N2} ETB   |   Paid {s.AmountPaid:N2} ETB   |   Balance {s.Balance:N2} ETB ({s.PaymentStatus})";
            }
        }

        // ------------------------------------------------------------------ actions
        private async Task CheckInAsync()
        {
            StayItem? s = Selected;
            if (s == null || !s.CanCheckIn) return;

            string text =
                "Please verify the guest information:\n\n" +
                $"Guest:  {s.GuestName}\nPhone:  {s.GuestPhone}\n" +
                $"Room:  {s.RoomNumber} ({s.RoomType})\n" +
                $"Stay:  {s.PlannedCheckIn:yyyy-MM-dd} to {s.PlannedCheckOut:yyyy-MM-dd}\n\n" +
                "Check this guest in now?";

            if (MessageBox.Show(text, "Confirm check-in", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            OperationResult result = await Task.Run(() => _service.CheckIn(s.ReservationId));
            if (IsDisposed) return;

            ShowMessage(result);
            await LoadAsync(-1);
        }

        private async Task CheckOutAsync()
        {
            StayItem? s = Selected;
            if (s == null) return;

            using var dlg = new CheckOutConfirmForm(s);
            if (dlg.ShowDialog(FindForm()) != DialogResult.OK) return;

            bool maintenance = dlg.SendToMaintenance;
            OperationResult result = await Task.Run(() => _service.CheckOut(s.ReservationId, maintenance));
            if (IsDisposed) return;

            ShowMessage(result);
            await LoadAsync(-1);
        }

        private static void ShowMessage(OperationResult result)
        {
            MessageBox.Show(result.Message,
                result.Success ? "Success" : "Not allowed",
                MessageBoxButtons.OK,
                result.Success ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
        }
    }
}