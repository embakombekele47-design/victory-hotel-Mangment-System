using VictoryHotelManagementSystem.BusinessLogic;
using VictoryHotelManagementSystem.Models;
using VictoryHotelManagementSystem.UI.Theme;

namespace VictoryHotelManagementSystem.UI
{
    /// <summary>Dialog used to record a payment (full or partial) on a bill.</summary>
    public class PaymentForm : Form
    {
        private readonly Func<decimal, string, string?, Task<OperationResult>> _save;

        private readonly NumericUpDown _numAmount = new();
        private readonly ComboBox _cmbMethod = new();
        private readonly TextBox _txtRef = new();
        private readonly Label _lblError = new();
        private readonly Button _btnSave = new();
        private readonly Button _btnCancel = new();

        public string ResultMessage { get; private set; } = "";

        public PaymentForm(Bill bill, Func<decimal, string, string?, Task<OperationResult>> save)
        {
            _save = save;

            Text = "Record Payment";
            ClientSize = new Size(440, 470);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            BackColor = Color.White;
            Font = new Font("Segoe UI", 10F);

            Controls.Add(new Label
            {
                Text = "Record a payment",
                Font = new Font("Segoe UI", 15F, FontStyle.Bold),
                ForeColor = AppColors.Navy,
                AutoSize = true,
                Location = new Point(24, 18)
            });

            Controls.Add(new Label
            {
                Text = $"Bill #{bill.BillId}   |   {bill.GuestName}   |   Room {bill.RoomNumber}",
                ForeColor = AppColors.Muted,
                Location = new Point(24, 58),
                Size = new Size(392, 24)
            });

            Controls.Add(new Label
            {
                Text = $"Total:    {bill.Total:N2} ETB\nPaid:      {bill.Paid:N2} ETB\nBalance: {bill.Balance:N2} ETB",
                Font = new Font("Consolas", 11F, FontStyle.Bold),
                ForeColor = AppColors.Navy,
                Location = new Point(24, 90),
                Size = new Size(392, 66)
            });

            Controls.Add(new Label { Text = "Amount to pay (ETB) *", ForeColor = AppColors.Text, AutoSize = true, Location = new Point(24, 170) });
            _numAmount.Location = new Point(24, 194);
            _numAmount.Width = 392;
            _numAmount.DecimalPlaces = 2;
            _numAmount.ThousandsSeparator = true;
            _numAmount.Minimum = 0.01m;
            _numAmount.Maximum = Math.Max(0.01m, bill.Balance);
            _numAmount.Value = _numAmount.Maximum;       // default: pay the full balance
            Controls.Add(_numAmount);

            Controls.Add(new Label { Text = "Payment method *", ForeColor = AppColors.Text, AutoSize = true, Location = new Point(24, 238) });
            _cmbMethod.Location = new Point(24, 262);
            _cmbMethod.Width = 392;
            _cmbMethod.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbMethod.Items.AddRange(PaymentMethods.All);
            _cmbMethod.SelectedIndex = 0;
            Controls.Add(_cmbMethod);

            Controls.Add(new Label { Text = "Reference (optional: card / transaction no.)", ForeColor = AppColors.Text, AutoSize = true, Location = new Point(24, 306) });
            _txtRef.Location = new Point(24, 330);
            _txtRef.Width = 392;
            _txtRef.MaxLength = 50;
            Controls.Add(_txtRef);

            _lblError.ForeColor = AppColors.Danger;
            _lblError.Location = new Point(24, 366);
            _lblError.Size = new Size(392, 38);
            Controls.Add(_lblError);

            _btnSave.Text = "RECORD PAYMENT";
            _btnSave.Location = new Point(24, 412);
            _btnSave.Size = new Size(220, 42);
            Style(_btnSave, AppColors.Gold, AppColors.Navy);
            _btnSave.Click += async (s, e) => await SaveAsync();
            Controls.Add(_btnSave);

            _btnCancel.Text = "CANCEL";
            _btnCancel.Location = new Point(256, 412);
            _btnCancel.Size = new Size(160, 42);
            Style(_btnCancel, AppColors.LightGray, AppColors.Navy);
            _btnCancel.DialogResult = DialogResult.Cancel;
            Controls.Add(_btnCancel);

            AcceptButton = _btnSave;
            CancelButton = _btnCancel;
        }

        private static void Style(Button b, Color back, Color fore)
        {
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.BackColor = back;
            b.ForeColor = fore;
            b.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            b.Cursor = Cursors.Hand;
        }

        private async Task SaveAsync()
        {
            _lblError.Text = "";
            string method = _cmbMethod.SelectedItem as string ?? "";
            decimal amount = _numAmount.Value;
            string? reference = _txtRef.Text;

            _btnSave.Enabled = false;
            try
            {
                OperationResult result = await _save(amount, method, reference);
                if (IsDisposed) return;

                if (result.Success)
                {
                    ResultMessage = result.Message;
                    DialogResult = DialogResult.OK;
                    return;
                }
                _lblError.Text = result.Message;
            }
            catch (Exception)
            {
                if (!IsDisposed) _lblError.Text = "An unexpected error occurred. Please try again.";
            }
            finally
            {
                if (!IsDisposed) _btnSave.Enabled = true;
            }
        }
    }
}