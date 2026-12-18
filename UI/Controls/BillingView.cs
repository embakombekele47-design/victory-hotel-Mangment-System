using VictoryHotelManagementSystem.BusinessLogic;
using VictoryHotelManagementSystem.Helpers;
using VictoryHotelManagementSystem.Models;
using VictoryHotelManagementSystem.Security;
using VictoryHotelManagementSystem.UI.Theme;

namespace VictoryHotelManagementSystem.UI.Controls
{
    public enum BillingMode { Billing, Payments }

    public class BillingView : UserControl
    {
        private static readonly Color Green = Color.FromArgb(22, 163, 74);
        private static readonly Color Red = Color.FromArgb(220, 38, 38);
        private static readonly Color Blue = Color.FromArgb(37, 99, 235);
        private static readonly Color Amber = Color.FromArgb(180, 130, 10);

        private readonly BillingMode _mode;
        private readonly AppModule _module;
        private readonly BillingService _service = new();
        private readonly bool _canEdit;
        private readonly bool _canInvoice;

        private readonly TextBox _txtSearch = new();
        private readonly ComboBox _cmbStatus = new();
        private readonly DataGridView _gridBills = new();
        private readonly DataGridView _gridPay = new();
        private readonly Label _lblDetails = new();
        private readonly Label _lblCount = new();
        private readonly Button _btnPrimary, _btnInvoice, _btnReceipt;
        private readonly System.Windows.Forms.Timer _timer = new() { Interval = 350 };
        private readonly Font _boldFont = new("Segoe UI", 9.5F, FontStyle.Bold);

        private int _loadId;
        private int _detailId;
        private bool _suppress;
        private List<BillLine>? _lines;

        public BillingView(BillingMode mode)
        {
            _mode = mode;
            _module = mode == BillingMode.Billing ? AppModule.Billing : AppModule.Payments;
            _canEdit = SessionManager.CanEdit(_module);
            _canInvoice = SessionManager.CanView(AppModule.Billing);

            Dock = DockStyle.Fill;
            BackColor = AppColors.LightGray;

            _btnPrimary = MakeButton(mode == BillingMode.Billing ? "+ ADD SERVICE" : "RECORD PAYMENT",
                                     AppColors.Gold, AppColors.Navy, 190);
            _btnInvoice = MakeButton("PRINT INVOICE", AppColors.Navy, Color.White, 150);
            _btnReceipt = MakeButton("PRINT RECEIPT", Blue, Color.White, 150);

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

        private int DefaultFilterIndex => _mode == BillingMode.Payments ? 1 : 0;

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
            _txtSearch.PlaceholderText = "Search guest, phone, room, bill or reservation ID";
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
            _cmbStatus.Width = 210;
            _cmbStatus.Margin = new Padding(0, 6, 10, 0);
            _cmbStatus.Items.AddRange(new object[]
                { "All statuses", "Outstanding (not fully paid)", "Paid", "Unpaid", "Partially Paid" });
            _cmbStatus.SelectedIndex = DefaultFilterIndex;
            _cmbStatus.SelectedIndexChanged += async (s, e) => { if (!_suppress) await LoadAsync(); };

            var btnSearch = MakeButton("SEARCH", AppColors.Navy, Color.White, 100);
            btnSearch.Click += async (s, e) => { _timer.Stop(); await LoadAsync(); };

            var btnClear = MakeButton("CLEAR", Color.White, AppColors.Navy, 90);
            btnClear.Click += async (s, e) =>
            {
                _suppress = true;
                _txtSearch.Clear();
                _cmbStatus.SelectedIndex = DefaultFilterIndex;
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

            _btnPrimary.Click += async (s, e) =>
            {
                if (_mode == BillingMode.Billing) await AddServiceAsync();
                else await RecordPaymentAsync();
            };
            _btnInvoice.Click += async (s, e) => await PrintInvoiceAsync();
            _btnReceipt.Click += async (s, e) => await PrintSelectedReceiptAsync();

            if (_canEdit) actions.Controls.Add(_btnPrimary);
            if (_canInvoice) actions.Controls.Add(_btnInvoice);
            actions.Controls.Add(_btnReceipt);

            _lblCount.AutoSize = true;
            _lblCount.ForeColor = AppColors.Muted;
            _lblCount.Margin = new Padding(10, 9, 0, 0);
            actions.Controls.Add(_lblCount);

            var toolbar = new Panel { Dock = DockStyle.Top, Height = 100, BackColor = Color.Transparent };
            toolbar.Controls.Add(actions);
            toolbar.Controls.Add(filters);

            // ----- grids (bills on top, payment history below) -----
            ConfigureBillsGrid();
            ConfigurePaymentsGrid();

            var center = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                BackColor = Color.Transparent
            };
            center.RowStyles.Add(new RowStyle(SizeType.Percent, 62));
            center.RowStyles.Add(new RowStyle(SizeType.Percent, 38));

            var billHost = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Padding = new Padding(1),
                Margin = new Padding(0, 0, 0, 10)
            };
            billHost.Controls.Add(_gridBills);

            var payHost = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Padding = new Padding(12, 8, 12, 8),
                Margin = Padding.Empty
            };
            payHost.Controls.Add(_gridPay);                       // fill first
            payHost.Controls.Add(new Label                        // then the title on top
            {
                Text = "Payment history of the selected bill",
                Dock = DockStyle.Top,
                Height = 28,
                Font = new Font("Segoe UI", 10.5F, FontStyle.Bold),
                ForeColor = AppColors.Navy
            });

            center.Controls.Add(billHost, 0, 0);
            center.Controls.Add(payHost, 0, 1);

            // ----- details -----
            var details = new Panel { Dock = DockStyle.Bottom, Height = 92, BackColor = Color.White, Padding = new Padding(16, 10, 16, 8) };
            _lblDetails.Dock = DockStyle.Fill;
            _lblDetails.ForeColor = AppColors.Text;
            details.Controls.Add(_lblDetails);

            // Order: Fill first, then Bottom, then Top
            root.Controls.Add(center);
            root.Controls.Add(details);
            root.Controls.Add(toolbar);
            Controls.Add(root);

            UpdateSelectionUi();
        }

        private static void StyleGrid(DataGridView g)
        {
            g.Dock = DockStyle.Fill;
            g.ReadOnly = true;
            g.AutoGenerateColumns = false;
            g.AllowUserToAddRows = false;
            g.AllowUserToDeleteRows = false;
            g.AllowUserToResizeRows = false;
            g.RowHeadersVisible = false;
            g.MultiSelect = false;
            g.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            g.BorderStyle = BorderStyle.None;
            g.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            g.BackgroundColor = Color.White;
            g.GridColor = AppColors.LightGray;
            g.EnableHeadersVisualStyles = false;
            g.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            g.ColumnHeadersHeight = 34;
            g.RowTemplate.Height = 30;
            g.ColumnHeadersDefaultCellStyle.BackColor = AppColors.Navy;
            g.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            g.ColumnHeadersDefaultCellStyle.SelectionBackColor = AppColors.Navy;
            g.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            g.DefaultCellStyle.SelectionBackColor = Color.FromArgb(254, 243, 199);
            g.DefaultCellStyle.SelectionForeColor = AppColors.Text;
            g.DefaultCellStyle.ForeColor = AppColors.Text;
        }

        private static DataGridViewTextBoxColumn Col(string prop, string header, float weight, DataGridViewCellStyle? style = null)
        {
            var c = new DataGridViewTextBoxColumn { DataPropertyName = prop, HeaderText = header, FillWeight = weight };
            if (style != null) c.DefaultCellStyle = style;
            return c;
        }

        private void ConfigureBillsGrid()
        {
            StyleGrid(_gridBills);

            var dateStyle = new DataGridViewCellStyle { Format = "yyyy-MM-dd" };
            var moneyStyle = new DataGridViewCellStyle { Format = "N2", Alignment = DataGridViewContentAlignment.MiddleRight };

            _gridBills.Columns.Add(Col("BillId", "Bill", 6));
            _gridBills.Columns.Add(Col("ReservationId", "Res.", 6));
            _gridBills.Columns.Add(Col("GuestName", "Guest", 20));
            _gridBills.Columns.Add(Col("RoomNumber", "Room", 7));
            _gridBills.Columns.Add(Col("BillDate", "Bill date", 11, dateStyle));
            _gridBills.Columns.Add(Col("Total", "Total (ETB)", 12, moneyStyle));
            _gridBills.Columns.Add(Col("Paid", "Paid (ETB)", 12, moneyStyle));
            _gridBills.Columns.Add(Col("Balance", "Balance (ETB)", 12, moneyStyle));
            _gridBills.Columns.Add(Col("Status", "Status", 14));

            _gridBills.CellFormatting += (s, e) =>
            {
                if (e.RowIndex < 0) return;
                string prop = _gridBills.Columns[e.ColumnIndex].DataPropertyName;

                if (prop == "Status")
                {
                    e.CellStyle.ForeColor = (e.Value as string) switch
                    {
                        "Paid" => Green,
                        "Partially Paid" => Amber,
                        "Unpaid" => Red,
                        _ => AppColors.Text
                    };
                    e.CellStyle.Font = _boldFont;
                }
                else if (prop == "Balance" && e.Value is decimal d && d > 0)
                {
                    e.CellStyle.ForeColor = Red;
                    e.CellStyle.Font = _boldFont;
                }
            };

            _gridBills.SelectionChanged += (s, e) => UpdateSelectionUi();
        }

        private void ConfigurePaymentsGrid()
        {
            StyleGrid(_gridPay);

            var timeStyle = new DataGridViewCellStyle { Format = "yyyy-MM-dd HH:mm" };
            var moneyStyle = new DataGridViewCellStyle { Format = "N2", Alignment = DataGridViewContentAlignment.MiddleRight };

            _gridPay.Columns.Add(Col("PaymentId", "ID", 8));
            _gridPay.Columns.Add(Col("PaidOn", "Date", 22, timeStyle));
            _gridPay.Columns.Add(Col("Amount", "Amount (ETB)", 18, moneyStyle));
            _gridPay.Columns.Add(Col("Method", "Method", 14));
            _gridPay.Columns.Add(Col("Reference", "Reference", 20));
            _gridPay.Columns.Add(Col("EmployeeName", "Received by", 22));

            _gridPay.SelectionChanged += (s, e) => UpdateButtons();
        }

        // ------------------------------------------------------------------ data
        private Bill? Selected => _gridBills.CurrentRow?.DataBoundItem as Bill;
        private PaymentRecord? SelectedPayment => _gridPay.CurrentRow?.DataBoundItem as PaymentRecord;

        private async Task LoadAsync(int? keepBillId = null)
        {
            int id = ++_loadId;                       // ignore results of older searches
            keepBillId ??= Selected?.BillId;

            string search = _txtSearch.Text.Trim();
            int idx = _cmbStatus.SelectedIndex;
            bool outstanding = idx == 1;
            string status = idx >= 2 ? (string)_cmbStatus.SelectedItem! : "";

            try
            {
                List<Bill> bills = await Task.Run(() => _service.Search(_module, search, status, outstanding));
                if (IsDisposed || id != _loadId) return;

                _gridBills.DataSource = bills;
                _lblCount.Text =
                    $"{bills.Count} bill(s)   |   Billed {bills.Sum(b => b.Total):N2}   |   " +
                    $"Paid {bills.Sum(b => b.Paid):N2}   |   Outstanding {bills.Sum(b => b.Balance):N2} ETB";

                if (keepBillId != null)
                {
                    foreach (DataGridViewRow row in _gridBills.Rows)
                    {
                        if (row.DataBoundItem is Bill b && b.BillId == keepBillId)
                        {
                            _gridBills.CurrentCell = row.Cells[0];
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
                if (!IsDisposed) _lblCount.Text = "Could not load bills. Please check the database connection.";
            }
        }

        private void UpdateButtons()
        {
            Bill? b = Selected;
            bool has = b != null;

            _btnInvoice.Enabled = has;
            _btnReceipt.Enabled = SelectedPayment != null;

            _btnPrimary.Enabled = _mode == BillingMode.Billing
                ? has && b!.ReservationStatus == "Checked-In"
                : has && b!.Balance > 0;
        }

        private void UpdateSelectionUi()
        {
            UpdateButtons();

            Bill? b = Selected;
            if (b == null)
            {
                _lblDetails.Text = "Select a bill to see the details.";
                _gridPay.DataSource = new List<PaymentRecord>();
                _lines = null;
                _detailId++;                          // cancel any running detail load
                return;
            }

            _lblDetails.Text = BuildDetails(b, _lines);
            _ = LoadDetailsAsync(b);
        }

        private async Task LoadDetailsAsync(Bill b)
        {
            int id = ++_detailId;
            try
            {
                var (lines, pays) = await Task.Run(() => (_service.GetLines(b.BillId), _service.GetPayments(b.BillId)));
                if (IsDisposed || id != _detailId) return;

                _lines = lines;
                _gridPay.DataSource = pays;
                _lblDetails.Text = BuildDetails(b, lines);
                UpdateButtons();
            }
            catch (Exception)
            {
                if (!IsDisposed && id == _detailId) _lblDetails.Text = BuildDetails(b, null) + "  (details could not be loaded)";
            }
        }

        private static string BuildDetails(Bill b, List<BillLine>? lines)
        {
            string services = lines == null
                ? "..."
                : lines.Count == 0
                    ? "none"
                    : string.Join(", ", lines.Select(l => $"{l.ServiceName} x{l.Quantity} ({l.LineTotal:N2})"));

            return
                $"Bill #{b.BillId}   |   Reservation #{b.ReservationId}   |   {b.GuestName} ({b.GuestPhone})   |   Room {b.RoomNumber} ({b.RoomType})   |   Guest: {b.ReservationStatus}" + Environment.NewLine +
                $"Room charges {b.RoomCharges:N2} ({b.Nights} x {b.Rate:N2})   |   Services {b.ServiceCharges:N2}   |   Tax {b.Tax:N2}   |   Total {b.Total:N2}   |   Paid {b.Paid:N2}   |   Balance {b.Balance:N2} ({b.Status})" + Environment.NewLine +
                $"Services: {services}";
        }

        // ------------------------------------------------------------------ actions
        private async Task AddServiceAsync()
        {
            Bill? b = Selected;
            if (b == null) return;

            List<HotelService> services;
            try
            {
                services = await Task.Run(() => _service.GetServices());
            }
            catch (UnauthorizedAccessException ex)
            {
                ShowMessage(ex.Message, false);
                return;
            }
            catch (Exception)
            {
                ShowMessage("Could not load the services list.", false);
                return;
            }
            if (IsDisposed) return;

            if (services.Count == 0)
            {
                ShowMessage("There are no active hotel services.", false);
                return;
            }

            using var dlg = new AddServiceForm(b, services,
                (serviceId, qty) => Task.Run(() => _service.AddService(b.BillId, serviceId, qty)));

            if (dlg.ShowDialog(FindForm()) == DialogResult.OK)
            {
                ShowMessage(dlg.ResultMessage, true);
                await LoadAsync(b.BillId);
            }
        }

        private async Task RecordPaymentAsync()
        {
            Bill? b = Selected;
            if (b == null) return;

            if (b.Balance <= 0)
            {
                ShowMessage("This bill is already fully paid.", false);
                return;
            }

            using var dlg = new PaymentForm(b,
                (amount, method, reference) => Task.Run(() => _service.RecordPayment(b.BillId, amount, method, reference)));

            if (dlg.ShowDialog(FindForm()) != DialogResult.OK) return;

            await LoadAsync(b.BillId);
            if (IsDisposed) return;

            if (MessageBox.Show(dlg.ResultMessage + "\n\nPrint a receipt now?", "Payment recorded",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Information) != DialogResult.Yes)
                return;

            try
            {
                var (updated, pays) = await Task.Run(() => (_service.GetBill(b.BillId), _service.GetPayments(b.BillId)));
                if (IsDisposed) return;
                if (updated != null && pays.Count > 0)
                    await PrintReceiptAsync(updated, pays[0]);       // newest payment first
            }
            catch (Exception)
            {
                ShowMessage("Could not prepare the receipt.", false);
            }
        }

        private async Task PrintInvoiceAsync()
        {
            Bill? b = Selected;
            if (b == null) return;

            try
            {
                var (bill, lines, pays, settings) = await Task.Run(() =>
                    (_service.GetBill(b.BillId), _service.GetLines(b.BillId),
                     _service.GetPayments(b.BillId), _service.GetSettings()));
                if (IsDisposed || bill == null) return;

                DocumentPrinter.ShowInvoice(FindForm(), bill, lines, pays, settings);
            }
            catch (UnauthorizedAccessException ex)
            {
                ShowMessage(ex.Message, false);
            }
            catch (Exception)
            {
                ShowMessage("Could not prepare the invoice. Please check the database connection.", false);
            }
        }

        private async Task PrintSelectedReceiptAsync()
        {
            Bill? b = Selected;
            PaymentRecord? p = SelectedPayment;
            if (b == null || p == null) return;

            try
            {
                var (bill, _) = await Task.Run(() => (_service.GetBill(b.BillId), 0));
                if (IsDisposed || bill == null) return;
                await PrintReceiptAsync(bill, p);
            }
            catch (UnauthorizedAccessException ex)
            {
                ShowMessage(ex.Message, false);
            }
            catch (Exception)
            {
                ShowMessage("Could not prepare the receipt. Please check the database connection.", false);
            }
        }

        private async Task PrintReceiptAsync(Bill bill, PaymentRecord payment)
        {
            Dictionary<string, string> settings = await Task.Run(() => _service.GetSettings());
            if (IsDisposed) return;
            DocumentPrinter.ShowReceipt(FindForm(), bill, payment, settings);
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