using VictoryHotelManagementSystem.BusinessLogic;
using VictoryHotelManagementSystem.Models;
using VictoryHotelManagementSystem.UI.Theme;

namespace VictoryHotelManagementSystem.UI
{
    /// <summary>Dialog used to add a new employee or edit an existing one.</summary>
    public class EmployeeEditForm : Form
    {
        private readonly Employee? _existing;
        private readonly Func<Employee, Task<OperationResult>> _save;

        private readonly TextBox _txtName = new();
        private readonly ComboBox _cmbGender = new();
        private readonly TextBox _txtPhone = new();
        private readonly ComboBox _cmbPosition = new();
        private readonly NumericUpDown _numSalary = new();
        private readonly DateTimePicker _dtHired = new();
        private readonly TextBox _txtResp = new();
        private readonly Label _lblError = new();
        private readonly Button _btnSave = new();
        private readonly Button _btnCancel = new();

        public EmployeeEditForm(Employee? existing, Func<Employee, Task<OperationResult>> save)
        {
            _existing = existing;
            _save = save;
            BuildUi();
        }

        private void AddLabel(string text, int y) =>
            Controls.Add(new Label { Text = text, ForeColor = AppColors.Text, AutoSize = true, Location = new Point(24, y) });

        private static void Style(Button b, Color back, Color fore)
        {
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.BackColor = back;
            b.ForeColor = fore;
            b.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            b.Cursor = Cursors.Hand;
        }

        private void BuildUi()
        {
            Text = _existing == null ? "Add Employee" : "Edit Employee";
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
                Text = _existing == null ? "Add a new employee" : "Edit employee",
                Font = new Font("Segoe UI", 15F, FontStyle.Bold),
                ForeColor = AppColors.Navy,
                AutoSize = true,
                Location = new Point(24, 18)
            });

            AddLabel("Full name *", 62);
            _txtName.Location = new Point(24, 86);
            _txtName.Width = 412;
            _txtName.MaxLength = 100;
            Controls.Add(_txtName);

            AddLabel("Gender *", 122);
            _cmbGender.Location = new Point(24, 146);
            _cmbGender.Width = 412;
            _cmbGender.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbGender.Items.AddRange(GenderOptions.All);
            _cmbGender.SelectedIndex = 0;
            Controls.Add(_cmbGender);

            AddLabel("Phone number *", 182);
            _txtPhone.Location = new Point(24, 206);
            _txtPhone.Width = 412;
            _txtPhone.MaxLength = 20;
            Controls.Add(_txtPhone);

            AddLabel("Position *", 242);
            _cmbPosition.Location = new Point(24, 266);
            _cmbPosition.Width = 412;
            _cmbPosition.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbPosition.Items.AddRange(EmployeePositions.All);
            _cmbPosition.SelectedIndex = 0;
            Controls.Add(_cmbPosition);

            AddLabel("Monthly salary (ETB) *", 302);
            _numSalary.Location = new Point(24, 326);
            _numSalary.Width = 412;
            _numSalary.DecimalPlaces = 2;
            _numSalary.ThousandsSeparator = true;
            _numSalary.Minimum = 0;
            _numSalary.Maximum = 1_000_000m;
            _numSalary.Value = 8000m;
            Controls.Add(_numSalary);

            AddLabel("Hire date *", 362);
            _dtHired.Location = new Point(24, 386);
            _dtHired.Width = 412;
            _dtHired.Format = DateTimePickerFormat.Custom;
            _dtHired.CustomFormat = "yyyy-MM-dd";
            _dtHired.MinDate = new DateTime(1990, 1, 1);
            _dtHired.MaxDate = DateTime.Today;
            _dtHired.Value = DateTime.Today;
            Controls.Add(_dtHired);

            AddLabel("Responsibilities (optional)", 422);
            _txtResp.Location = new Point(24, 446);
            _txtResp.Size = new Size(412, 64);
            _txtResp.Multiline = true;
            _txtResp.MaxLength = 300;
            Controls.Add(_txtResp);

            _lblError.ForeColor = AppColors.Danger;
            _lblError.Location = new Point(24, 518);
            _lblError.Size = new Size(412, 36);
            Controls.Add(_lblError);

            _btnSave.Text = "SAVE";
            _btnSave.Location = new Point(24, 568);
            _btnSave.Size = new Size(200, 42);
            Style(_btnSave, AppColors.Gold, AppColors.Navy);
            _btnSave.Click += async (s, e) => await SaveAsync();
            Controls.Add(_btnSave);

            _btnCancel.Text = "CANCEL";
            _btnCancel.Location = new Point(236, 568);
            _btnCancel.Size = new Size(200, 42);
            Style(_btnCancel, AppColors.LightGray, AppColors.Navy);
            _btnCancel.DialogResult = DialogResult.Cancel;
            Controls.Add(_btnCancel);

            AcceptButton = _btnSave;
            CancelButton = _btnCancel;

            if (_existing != null)
            {
                _txtName.Text = _existing.FullName;
                _cmbGender.SelectedItem = _existing.Gender;
                _txtPhone.Text = _existing.Phone;
                _cmbPosition.SelectedItem = _existing.Position;
                _numSalary.Value = Math.Clamp(_existing.Salary, _numSalary.Minimum, _numSalary.Maximum);
                _dtHired.Value = Math.Clamp(_existing.HireDate.Date.Ticks, _dtHired.MinDate.Ticks, _dtHired.MaxDate.Ticks)
                                 is long t ? new DateTime(t) : DateTime.Today;
                _txtResp.Text = _existing.Responsibilities ?? "";
            }
        }

        private async Task SaveAsync()
        {
            _lblError.Text = "";

            var emp = new Employee
            {
                EmployeeId = _existing?.EmployeeId ?? 0,
                FullName = _txtName.Text,
                Gender = _cmbGender.SelectedItem as string ?? "",
                Phone = _txtPhone.Text,
                Position = _cmbPosition.SelectedItem as string ?? "",
                Salary = _numSalary.Value,
                HireDate = _dtHired.Value.Date,
                Responsibilities = _txtResp.Text
            };

            _btnSave.Enabled = false;
            try
            {
                OperationResult result = await _save(emp);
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