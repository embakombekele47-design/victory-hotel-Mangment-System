using VictoryHotelManagementSystem.BusinessLogic;
using VictoryHotelManagementSystem.Models;
using VictoryHotelManagementSystem.UI.Theme;

namespace VictoryHotelManagementSystem.UI
{
    /// <summary>Dialog used to add a new room or edit an existing one.</summary>
    public class RoomEditForm : Form
    {
        private readonly Room? _existing;
        private readonly Func<Room, Task<OperationResult>> _save;

        private readonly TextBox _txtNumber = new();
        private readonly ComboBox _cmbType = new();
        private readonly NumericUpDown _numPrice = new();
        private readonly TextBox _txtDesc = new();
        private readonly Label _lblError = new();
        private readonly Button _btnSave = new();
        private readonly Button _btnCancel = new();

        public RoomEditForm(Room? existing, Func<Room, Task<OperationResult>> save)
        {
            _existing = existing;
            _save = save;
            BuildUi();
        }

        private void BuildUi()
        {
            Text = _existing == null ? "Add Room" : "Edit Room";
            ClientSize = new Size(420, 440);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            BackColor = Color.White;
            Font = new Font("Segoe UI", 10F);

            Controls.Add(new Label
            {
                Text = _existing == null ? "Add a new room" : "Edit room",
                Font = new Font("Segoe UI", 15F, FontStyle.Bold),
                ForeColor = AppColors.Navy,
                AutoSize = true,
                Location = new Point(24, 18)
            });

            AddLabel("Room number", 66);
            _txtNumber.Location = new Point(24, 90);
            _txtNumber.Width = 372;
            _txtNumber.MaxLength = 10;
            Controls.Add(_txtNumber);

            AddLabel("Room type", 130);
            _cmbType.Location = new Point(24, 154);
            _cmbType.Width = 372;
            _cmbType.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbType.Items.AddRange(RoomTypes.All);
            _cmbType.SelectedIndex = 0;
            Controls.Add(_cmbType);

            AddLabel("Price per night (ETB)", 194);
            _numPrice.Location = new Point(24, 218);
            _numPrice.Width = 372;
            _numPrice.DecimalPlaces = 2;
            _numPrice.Minimum = 0.01m;
            _numPrice.Maximum = 1_000_000m;
            _numPrice.ThousandsSeparator = true;
            _numPrice.Value = 800m;
            Controls.Add(_numPrice);

            AddLabel("Description (optional)", 258);
            _txtDesc.Location = new Point(24, 282);
            _txtDesc.Size = new Size(372, 60);
            _txtDesc.Multiline = true;
            _txtDesc.MaxLength = 200;
            Controls.Add(_txtDesc);

            _lblError.ForeColor = AppColors.Danger;
            _lblError.Location = new Point(24, 350);
            _lblError.Size = new Size(372, 24);
            Controls.Add(_lblError);

            _btnSave.Text = "SAVE";
            _btnSave.Location = new Point(24, 384);
            _btnSave.Size = new Size(180, 42);
            _btnSave.FlatStyle = FlatStyle.Flat;
            _btnSave.FlatAppearance.BorderSize = 0;
            _btnSave.BackColor = AppColors.Gold;
            _btnSave.ForeColor = AppColors.Navy;
            _btnSave.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            _btnSave.Cursor = Cursors.Hand;
            _btnSave.Click += async (s, e) => await SaveAsync();
            Controls.Add(_btnSave);

            _btnCancel.Text = "CANCEL";
            _btnCancel.Location = new Point(216, 384);
            _btnCancel.Size = new Size(180, 42);
            _btnCancel.FlatStyle = FlatStyle.Flat;
            _btnCancel.FlatAppearance.BorderSize = 0;
            _btnCancel.BackColor = AppColors.LightGray;
            _btnCancel.ForeColor = AppColors.Navy;
            _btnCancel.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            _btnCancel.Cursor = Cursors.Hand;
            _btnCancel.DialogResult = DialogResult.Cancel;
            Controls.Add(_btnCancel);

            AcceptButton = _btnSave;
            CancelButton = _btnCancel;

            if (_existing != null)
            {
                _txtNumber.Text = _existing.RoomNumber;
                _cmbType.SelectedItem = _existing.RoomType;
                _numPrice.Value = Math.Clamp(_existing.Price, _numPrice.Minimum, _numPrice.Maximum);
                _txtDesc.Text = _existing.Description ?? "";
            }
        }

        private void AddLabel(string text, int y)
        {
            Controls.Add(new Label { Text = text, ForeColor = AppColors.Text, AutoSize = true, Location = new Point(24, y) });
        }

        private async Task SaveAsync()
        {
            _lblError.Text = "";

            var room = new Room
            {
                RoomId = _existing?.RoomId ?? 0,
                RoomNumber = _txtNumber.Text,
                RoomType = _cmbType.SelectedItem as string ?? "",
                Price = _numPrice.Value,
                Description = _txtDesc.Text
            };

            _btnSave.Enabled = false;
            try
            {
                OperationResult result = await _save(room);
                if (IsDisposed) return;

                if (result.Success)
                {
                    DialogResult = DialogResult.OK;   // closes the dialog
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