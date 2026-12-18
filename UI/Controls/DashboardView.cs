using System.Data;
using VictoryHotelManagementSystem.BusinessLogic;
using VictoryHotelManagementSystem.Models;
using VictoryHotelManagementSystem.Security;
using VictoryHotelManagementSystem.UI.Theme;

namespace VictoryHotelManagementSystem.UI.Controls
{
    public class DashboardView : UserControl
    {
        private static readonly Color Green = Color.FromArgb(22, 163, 74);
        private static readonly Color Red = Color.FromArgb(220, 38, 38);
        private static readonly Color Blue = Color.FromArgb(37, 99, 235);
        private static readonly Color Gray = Color.FromArgb(107, 114, 128);

        private readonly DashboardService _service = new();
        private readonly bool _showFinance;

        // Cards
        private readonly SummaryCard _cTotal = new("Total Rooms", AppColors.Navy);
        private readonly SummaryCard _cAvail = new("Available Rooms", Green);
        private readonly SummaryCard _cOcc = new("Occupied Rooms", Red);
        private readonly SummaryCard _cRes = new("Reserved Today", AppColors.Gold);
        private readonly SummaryCard _cGuests = new("Total Guests", Blue);
        private readonly SummaryCard _cIn = new("Today's Check-ins", Blue);
        private readonly SummaryCard _cOut = new("Today's Check-outs", Blue);
        private readonly SummaryCard _cActive = new("Active Reservations", AppColors.Navy);
        private readonly SummaryCard _cToday = new("Today's Revenue (ETB)", Green);
        private readonly SummaryCard _cMonth = new("Monthly Revenue (ETB)", AppColors.Gold);

        // Charts
        private readonly BarChartControl _revenueChart = new() { Title = "Revenue - last 7 days (ETB)" };
        private readonly DonutChartControl _roomChart = new() { Title = "Room occupancy", CenterCaption = "rooms" };

        // Grids
        private readonly DataGridView _gridReservations = CreateGrid();
        private readonly DataGridView _gridTransactions = CreateGrid();
        private readonly DataGridView _gridCheckOuts = CreateGrid();

        private readonly Label _lblUpdated = new();
        private readonly Button _btnRefresh = new();

        public DashboardView()
        {
            _showFinance = SessionManager.CurrentUser?.Role != UserRoles.Receptionist;

            Dock = DockStyle.Fill;
            BackColor = AppColors.LightGray;

            BuildUi();
            Load += async (s, e) => await LoadDataAsync();
        }

        // ------------------------------------------------------------------ UI
        private void BuildUi()
        {
            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                AutoScroll = true,
                Padding = new Padding(24, 16, 24, 16),
                BackColor = AppColors.LightGray
            };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            // Row 0: header
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));
            root.Controls.Add(BuildHeader());

            // Row 1: summary cards (two rows of cards)
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 208));
            root.Controls.Add(BuildCards());

            // Row 2: charts
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 300));
            root.Controls.Add(_showFinance
                ? Row(300, (_revenueChart, 60f), (_roomChart, 40f))
                : Row(300, (_roomChart, 100f)));

            // Row 3: tables
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 340));
            var pRes = GridPanel("Recent reservations", _gridReservations);
            var pOut = GridPanel("Upcoming check-outs", _gridCheckOuts);
            if (_showFinance)
            {
                var pTrans = GridPanel("Recent transactions", _gridTransactions);
                root.Controls.Add(Row(340, (pRes, 40f), (pTrans, 32f), (pOut, 28f)));
            }
            else
            {
                root.Controls.Add(Row(340, (pRes, 60f), (pOut, 40f)));
            }

            Controls.Add(root);
        }

        private Control BuildHeader()
        {
            var panel = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };

            panel.Controls.Add(new Label
            {
                Text = "Dashboard",
                Font = new Font("Segoe UI", 18F, FontStyle.Bold),
                ForeColor = AppColors.Navy,
                AutoSize = true,
                Location = new Point(0, 6)
            });

            _lblUpdated.AutoSize = true;
            _lblUpdated.ForeColor = AppColors.Muted;
            _lblUpdated.Location = new Point(170, 18);
            panel.Controls.Add(_lblUpdated);

            _btnRefresh.Text = "REFRESH";
            _btnRefresh.Dock = DockStyle.Fill;
            _btnRefresh.FlatStyle = FlatStyle.Flat;
            _btnRefresh.FlatAppearance.BorderSize = 0;
            _btnRefresh.BackColor = AppColors.Gold;
            _btnRefresh.ForeColor = AppColors.Navy;
            _btnRefresh.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            _btnRefresh.Cursor = Cursors.Hand;
            _btnRefresh.Click += async (s, e) => await LoadDataAsync();

            var host = new Panel { Dock = DockStyle.Right, Width = 120, Padding = new Padding(0, 8, 0, 8) };
            host.Controls.Add(_btnRefresh);

            // Quick action for the administrator: add a room
            if (SessionManager.CanEdit(AppModule.Rooms))
            {
                var btnAddRoom = new Button
                {
                    Text = "+ ADD ROOM",
                    Dock = DockStyle.Fill,
                    FlatStyle = FlatStyle.Flat,
                    BackColor = AppColors.Navy,
                    ForeColor = Color.White,
                    Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                    Cursor = Cursors.Hand
                };
                btnAddRoom.FlatAppearance.BorderSize = 0;
                btnAddRoom.Click += async (s, e) => await AddRoomAsync();

                var addHost = new Panel { Dock = DockStyle.Right, Width = 140, Padding = new Padding(0, 8, 10, 8) };
                addHost.Controls.Add(btnAddRoom);
                panel.Controls.Add(addHost);
            }

            panel.Controls.Add(host);

            return panel;
        }

        private Control BuildCards()
        {
            var cards = _showFinance
                ? new[] { _cTotal, _cAvail, _cOcc, _cRes, _cGuests, _cIn, _cOut, _cActive, _cToday, _cMonth }
                : new[] { _cTotal, _cAvail, _cOcc, _cRes, _cGuests, _cIn, _cOut, _cActive };

            int columns = cards.Length / 2;

            var table = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = columns,
                RowCount = 2,
                BackColor = Color.Transparent
            };
            for (int i = 0; i < columns; i++)
                table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / columns));
            table.RowStyles.Add(new RowStyle(SizeType.Absolute, 102));
            table.RowStyles.Add(new RowStyle(SizeType.Absolute, 102));

            foreach (SummaryCard card in cards)
            {
                card.Dock = DockStyle.Fill;
                table.Controls.Add(card);
            }
            return table;
        }

        private static TableLayoutPanel Row(int height, params (Control Ctl, float Percent)[] items)
        {
            var table = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                Height = height,
                ColumnCount = items.Length,
                RowCount = 1,
                BackColor = Color.Transparent
            };
            table.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            foreach (var (ctl, percent) in items)
            {
                table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, percent));
                ctl.Dock = DockStyle.Fill;
                ctl.Margin = new Padding(0, 0, 12, 0);
                table.Controls.Add(ctl);
            }
            return table;
        }

        private static Panel GridPanel(string title, DataGridView grid)
        {
            var panel = new Panel { BackColor = Color.White, Padding = new Padding(12, 8, 12, 12) };
            panel.Controls.Add(grid);                       // fill first
            panel.Controls.Add(new Label                    // then the title on top
            {
                Text = title,
                Dock = DockStyle.Top,
                Height = 32,
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = AppColors.Navy
            });
            return panel;
        }

        private static DataGridView CreateGrid()
        {
            var g = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                RowHeadersVisible = false,
                MultiSelect = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BorderStyle = BorderStyle.None,
                CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
                BackgroundColor = Color.White,
                GridColor = AppColors.LightGray,
                EnableHeadersVisualStyles = false,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
                ColumnHeadersHeight = 32
            };
            g.RowTemplate.Height = 28;
            g.ColumnHeadersDefaultCellStyle.BackColor = AppColors.Navy;
            g.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            g.ColumnHeadersDefaultCellStyle.SelectionBackColor = AppColors.Navy;
            g.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            g.DefaultCellStyle.SelectionBackColor = Color.FromArgb(254, 243, 199);
            g.DefaultCellStyle.SelectionForeColor = AppColors.Text;
            g.DefaultCellStyle.ForeColor = AppColors.Text;
            return g;
        }

        // ------------------------------------------------------------------ data
        private async Task AddRoomAsync()
        {
            var rooms = new RoomService();
            using var dlg = new RoomEditForm(null, room => Task.Run(() => rooms.Add(room)));
            if (dlg.ShowDialog(FindForm()) == DialogResult.OK)
                await LoadDataAsync();       // the room counts update immediately
        }

        private async Task LoadDataAsync()
        {
            _btnRefresh.Enabled = false;
            _lblUpdated.Text = "Loading...";

            try
            {
                DashboardData data = await Task.Run(() => _service.GetData());
                if (IsDisposed) return;

                Apply(data);
                _lblUpdated.Text = "Last updated: " + DateTime.Now.ToString("HH:mm:ss");
            }
            catch (UnauthorizedAccessException ex)
            {
                if (!IsDisposed) _lblUpdated.Text = ex.Message;
            }
            catch (Exception)
            {
                if (!IsDisposed) _lblUpdated.Text = "Could not load dashboard data. Please check the database connection.";
            }
            finally
            {
                if (!IsDisposed) _btnRefresh.Enabled = true;
            }
        }

        private void Apply(DashboardData data)
        {
            DashboardStats s = data.Stats;

            _cTotal.Value = s.TotalRooms.ToString();
            _cAvail.Value = s.AvailableRooms.ToString();
            _cOcc.Value = s.OccupiedRooms.ToString();
            _cRes.Value = s.ReservedRooms.ToString();
            _cGuests.Value = s.TotalGuests.ToString();
            _cIn.Value = s.TodayCheckIns.ToString();
            _cOut.Value = s.TodayCheckOuts.ToString();
            _cActive.Value = s.ActiveReservations.ToString();
            _cToday.Value = s.TodayRevenue.ToString("N2");
            _cMonth.Value = s.MonthlyRevenue.ToString("N2");

            _roomChart.SetData(new[]
            {
                ("Available",   s.AvailableRooms,   Green),
                ("Occupied",    s.OccupiedRooms,    Red),
                ("Reserved",    s.ReservedRooms,    AppColors.Gold),
                ("Maintenance", s.MaintenanceRooms, Gray)
            });

            _revenueChart.SetData(data.Last7Days.Select(d => (d.Date.ToString("ddd dd"), d.Amount)));

            Bind(_gridReservations, data.RecentReservations);
            Bind(_gridCheckOuts, data.UpcomingCheckOuts);
            if (_showFinance) Bind(_gridTransactions, data.RecentTransactions);
        }

        private static void Bind(DataGridView grid, DataTable table)
        {
            grid.DataSource = table;
            foreach (DataGridViewColumn col in grid.Columns)
            {
                if (col.HeaderText.Contains("Amount"))
                {
                    col.DefaultCellStyle.Format = "N2";
                    col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                }
            }
        }
    }
}