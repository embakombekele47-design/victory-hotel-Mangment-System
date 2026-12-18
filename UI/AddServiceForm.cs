using VictoryHotelManagementSystem.BusinessLogic;
using VictoryHotelManagementSystem.Models;
using VictoryHotelManagementSystem.UI.Theme;

namespace VictoryHotelManagementSystem.UI
{
    /// <summary>Dialog used to add an extra service (laundry, breakfast...) to a bill.</summary>
    public class AddServiceForm : Form
    {
        private readonly Func<int, int, Task<OperationResult>> _save;

        private readonly ComboBox _cmbService = new();
        private readonly NumericUpDown _numQty = new();
        private readonly Label _lblTotal = new();
        private readonly Label _lblError = new();
        private readonly Button _btnSave = new();
        private readonly Button _btnCancel = new();

        public string ResultMessage { get; private set; } = "";

        public AddServiceForm(Bill bill, List<HotelService> services, Func<int, int, Task<OperationResult>> save)
        {
            _save = save;

            Text = "Add Service";
            ClientSize = new Size(440, 360);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            BackColor = Color.White;
            Font = new Font("Segoe UI", 10F);

            Controls.Add(new Label
            {
                Text = "Add a service to the bill",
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

            Controls.Add(new Label { Text = "Service *", ForeColor = AppColors.Text, AutoSize = true, Location = new Point(24, 98) });
            _cmbService.Location = new Point(24, 122);
            _cmbService.Width = 392;
            _cmbService.DropDownStyle = ComboBoxStyle.DropDownList;
            foreach (HotelService s in services) _cmbService.Items.Add(s);
            _cmbService.SelectedIndex = 0;
            Controls.Add(_cmbService);

            Controls.Add(new Label { Text = "Quantity *", ForeColor = AppColors.Text, AutoSize = true, Location = new Point(24, 166) });
            _numQty.Location = new Point(24, 190);
            _numQty.Width = 392;
            _numQty.Minimum = 1;
            _numQty.Maximum = 100;
            _numQty.Value = 1;
            Controls.Add(_numQty);

            _lblTotal.Location = new Point(24, 232);
            _lblTotal.Size = new Size(392, 26);
            _lblTotal.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            _lblTotal.ForeColor = AppColors.Navy;
            Controls.Add(_lblTotal);

            _lblError.ForeColor = AppColors.Danger;
            _lblError.Location = new Point(24, 264);
            _lblError.Size = new Size(392, 36);
            Controls.Add(_lblError);

            _btnSave.Text = "ADD";
            _btnSave.Location = new Point(24, 306);
            _btnSave.Size = new Size(190, 42);
            Style(_btnSave, AppColors.Gold, AppColors.Navy);
            _btnSave.Click += async (s, e) => await SaveAsync();
            Controls.Add(_btnSave);

            _btnCancel.Text = "CANCEL";
            _btnCancel.Location = new Point(226, 306);
            _btnCancel.Size = new Size(190, 42);
            Style(_btnCancel, AppColors.LightGray, AppColors.Navy);
            _btnCancel.DialogResult = DialogResult.Cancel;
            Controls.Add(_btnCancel);

            AcceptButton = _btnSave;
            CancelButton = _btnCancel;

            _cmbService.SelectedIndexChanged += (s, e) => UpdateTotal();
            _numQty.ValueChanged += (s, e) => UpdateTotal();
            UpdateTotal();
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

        private void UpdateTotal()
        {
            if (_cmbService.SelectedItem is HotelService s)
                _lblTotal.Text = $"Line total: {s.UnitPrice * _numQty.Value:N2} ETB";
        }

        private async Task SaveAsync()
        {
            _lblError.Text = "";
            if (_cmbService.SelectedItem is not HotelService service)
            {
                _lblError.Text = "Please choose a service.";
                return;
            }

            int qty = (int)_numQty.Value;

            _btnSave.Enabled = false;
            try
            {
                OperationResult result = await _save(service.ServiceId, qty);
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