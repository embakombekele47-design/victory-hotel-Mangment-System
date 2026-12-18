using VictoryHotelManagementSystem.BusinessLogic;
using VictoryHotelManagementSystem.Models;
using VictoryHotelManagementSystem.UI.Theme;

namespace VictoryHotelManagementSystem.UI
{
    /// <summary>Dialog used to register a new guest or edit an existing one.</summary>
    public class GuestEditForm : Form
    {
        private readonly Guest? _existing;
        private readonly Func<Guest, Task<OperationResult>> _save;

        private readonly TextBox _txtName = new();
        private readonly ComboBox _cmbGender = new();
        private readonly TextBox _txtPhone = new();
        private readonly TextBox _txtEmail = new();
        private readonly TextBox _txtAddress = new();
        private readonly TextBox _txtCity = new();
        private readonly TextBox _txtRegion = new();
        private readonly TextBox _txtCountry = new();
        private readonly Label _lblError = new();
        private readonly Button _btnSave = new();
        private readonly Button _btnCancel = new();

        public GuestEditForm(Guest? existing, Func<Guest, Task<OperationResult>> save)
        {
            _existing = existing;
            _save = save;
            BuildUi();
        }

        private void BuildUi()
        {
            Text = _existing == null ? "Register Guest" : "Edit Guest";
            ClientSize = new Size(460, 640);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            BackColor = Color.White;
            Font = new Font("Segoe UI", 10F);

            Controls.Add(new Label
            {
                Text = _existing == null ? "Register a new guest" : "Edit guest",
                Font = new Font("Segoe UI", 15F, FontStyle.Bold),
                ForeColor = AppColors.Navy,
                AutoSize = true,
                Location = new Point(24, 18)
            });

            int y = 62;
            AddField("Full name *", _txtName, ref y, 100);

            AddLabel("Gender *", y);
            _cmbGender.Location = new Point(24, y + 24);
            _cmbGender.Width = 412;
            _cmbGender.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbGender.Items.AddRange(GenderOptions.All);
            _cmbGender.SelectedIndex = 0;
            Controls.Add(_cmbGender);
            y += 60;

            AddField("Phone number *", _txtPhone, ref y, 20);
            AddField("Email (optional)", _txtEmail, ref y, 100);
            AddField("Address (optional)", _txtAddress, ref y, 200);
            AddField("City (optional)", _txtCity, ref y, 60);
            AddField("State / Region (optional)", _txtRegion, ref y, 60);
            AddField("Country *", _txtCountry, ref y, 60);
            _txtCountry.Text = "Ethiopia";

            _lblError.ForeColor = AppColors.Danger;
            _lblError.Location = new Point(24, y);
            _lblError.Size = new Size(412, 22);
            Controls.Add(_lblError);

            _btnSave.Text = "SAVE";
            _btnSave.Location = new Point(24, y + 28);
            _btnSave.Size = new Size(200, 42);
            _btnSave.FlatStyle = FlatStyle.Flat;
            _btnSave.FlatAppearance.BorderSize = 0;
            _btnSave.BackColor = AppColors.Gold;
            _btnSave.ForeColor = AppColors.Navy;
            _btnSave.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            _btnSave.Cursor = Cursors.Hand;
            _btnSave.Click += async (s, e) => await SaveAsync();
            Controls.Add(_btnSave);

            _btnCancel.Text = "CANCEL";
            _btnCancel.Location = new Point(236, y + 28);
            _btnCancel.Size = new Size(200, 42);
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
                _txtName.Text = _existing.FullName;
                _cmbGender.SelectedItem = _existing.Gender;
                _txtPhone.Text = _existing.Phone;
                _txtEmail.Text = _existing.Email ?? "";
                _txtAddress.Text = _existing.Address ?? "";
                _txtCity.Text = _existing.City ?? "";
                _txtRegion.Text = _existing.Region ?? "";
                _txtCountry.Text = _existing.Country;
            }
        }

        private void AddLabel(string text, int y)
        {
            Controls.Add(new Label { Text = text, ForeColor = AppColors.Text, AutoSize = true, Location = new Point(24, y) });
        }

        private void AddField(string label, TextBox box, ref int y, int maxLength)
        {
            AddLabel(label, y);
            box.Location = new Point(24, y + 24);
            box.Width = 412;
            box.MaxLength = maxLength;
            Controls.Add(box);
            y += 60;
        }

        private async Task SaveAsync()
        {
            _lblError.Text = "";

            var guest = new Guest
            {
                GuestId = _existing?.GuestId ?? 0,
                FullName = _txtName.Text,
                Gender = _cmbGender.SelectedItem as string ?? "",
                Phone = _txtPhone.Text,
                Email = _txtEmail.Text,
                Address = _txtAddress.Text,
                City = _txtCity.Text,
                Region = _txtRegion.Text,
                Country = _txtCountry.Text
            };

            _btnSave.Enabled = false;
            try
            {
                OperationResult result = await _save(guest);
                if (IsDisposed) return;

                if (result.Success)
                {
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