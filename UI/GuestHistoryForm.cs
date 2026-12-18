using System.Data;
using VictoryHotelManagementSystem.BusinessLogic;
using VictoryHotelManagementSystem.Models;
using VictoryHotelManagementSystem.Security;
using VictoryHotelManagementSystem.UI.Theme;

namespace VictoryHotelManagementSystem.UI
{
    /// <summary>Shows the reservation history and payment history of one guest.</summary>
    public class GuestHistoryForm : Form
    {
        private readonly Guest _guest;
        private readonly GuestService _service = new();

        private readonly DataGridView _gridRes = CreateGrid();
        private readonly DataGridView _gridPay = CreateGrid();
        private readonly Label _lblStatus = new();

        public GuestHistoryForm(Guest guest)
        {
            _guest = guest;
            BuildUi();
            Shown += async (s, e) => await LoadAsync();
        }

        private void BuildUi()
        {
            Text = "Guest History";
            ClientSize = new Size(860, 520);
            MinimumSize = new Size(700, 420);
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            BackColor = Color.White;
            Font = new Font("Segoe UI", 10F);

            var header = new Panel { Dock = DockStyle.Top, Height = 70, BackColor = Color.White, Padding = new Padding(20, 10, 20, 0) };
            header.Controls.Add(new Label
            {
                Text = _guest.FullName,
                Font = new Font("Segoe UI", 15F, FontStyle.Bold),
                ForeColor = AppColors.Navy,
                AutoSize = true,
                Location = new Point(20, 10)
            });
            header.Controls.Add(new Label
            {
                Text = $"Guest ID {_guest.GuestId}   |   {_guest.Phone}",
                ForeColor = AppColors.Muted,
                AutoSize = true,
                Location = new Point(22, 42)
            });

            var tabs = new TabControl { Dock = DockStyle.Fill };

            var tabRes = new TabPage("Reservations") { BackColor = Color.White, Padding = new Padding(8) };
            tabRes.Controls.Add(_gridRes);
            tabs.TabPages.Add(tabRes);

            if (SessionManager.CanView(AppModule.Billing))
            {
                var tabPay = new TabPage("Payments") { BackColor = Color.White, Padding = new Padding(8) };
                tabPay.Controls.Add(_gridPay);
                tabs.TabPages.Add(tabPay);
            }

            _lblStatus.Dock = DockStyle.Bottom;
            _lblStatus.Height = 28;
            _lblStatus.ForeColor = AppColors.Muted;
            _lblStatus.Padding = new Padding(20, 4, 0, 0);

            var btnClose = new Button
            {
                Text = "CLOSE",
                Dock = DockStyle.Bottom,
                Height = 40,
                FlatStyle = FlatStyle.Flat,
                BackColor = AppColors.Navy,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                Cursor = Cursors.Hand,
                DialogResult = DialogResult.Cancel
            };
            btnClose.FlatAppearance.BorderSize = 0;
            CancelButton = btnClose;

            // Fill first, then Bottom, then Top
            Controls.Add(tabs);
            Controls.Add(_lblStatus);
            Controls.Add(btnClose);
            Controls.Add(header);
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
                ColumnHeadersHeight = 34
            };
            g.RowTemplate.Height = 30;
            g.ColumnHeadersDefaultCellStyle.BackColor = AppColors.Navy;
            g.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            g.ColumnHeadersDefaultCellStyle.SelectionBackColor = AppColors.Navy;
            g.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            g.DefaultCellStyle.SelectionBackColor = Color.FromArgb(254, 243, 199);
            g.DefaultCellStyle.SelectionForeColor = AppColors.Text;
            g.DefaultCellStyle.ForeColor = AppColors.Text;
            return g;
        }

        private async Task LoadAsync()
        {
            _lblStatus.Text = "Loading...";
            try
            {
                var (res, pay) = await Task.Run(() =>
                    (_service.GetReservationHistory(_guest.GuestId),
                     _service.GetTransactionHistory(_guest.GuestId)));
                if (IsDisposed) return;

                Bind(_gridRes, res);
                Bind(_gridPay, pay);

                decimal totalPaid = pay.Columns.Contains("Amount (ETB)")
                    ? pay.AsEnumerable().Sum(r => r.Field<decimal>("Amount (ETB)"))
                    : 0m;

                _lblStatus.Text = SessionManager.CanView(AppModule.Billing)
                    ? $"{res.Rows.Count} reservation(s)   |   {pay.Rows.Count} payment(s)   |   Total paid: {totalPaid:N2} ETB"
                    : $"{res.Rows.Count} reservation(s)";
            }
            catch (UnauthorizedAccessException ex)
            {
                if (!IsDisposed) _lblStatus.Text = ex.Message;
            }
            catch (Exception)
            {
                if (!IsDisposed) _lblStatus.Text = "Could not load the history. Please check the database connection.";
            }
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