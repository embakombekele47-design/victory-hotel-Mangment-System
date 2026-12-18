using VictoryHotelManagementSystem.BusinessLogic;
using VictoryHotelManagementSystem.Models;
using VictoryHotelManagementSystem.Security;
using VictoryHotelManagementSystem.UI.Theme;

namespace VictoryHotelManagementSystem.UI
{
    /// <summary>Dialog used to create a login account or edit an existing one.</summary>
    public class UserEditForm : Form
    {
        private readonly UserListItem? _existing;
        private readonly Func<UserInput, Task<OperationResult>> _save;

        private readonly ComboBox _cmbEmployee = new();
        private readonly TextBox _txtUsername = new();
        private readonly ComboBox _cmbRole = new();
        private readonly TextBox _txtPassword = new();
        private readonly TextBox _txtConfirm = new();
        private readonly CheckBox _chkShow = new();
        private readonly Button _btnGenerate = new();
        private readonly Label _lblError = new();
        private readonly Button _btnSave = new();
        private readonly Button _btnCancel = new();

        public string ResultMessage { get; private set; } = "";

        public UserEditForm(UserListItem? existing, List<EmployeeChoice>? employees,
                            Func<UserInput, Task<OperationResult>> save)
        {
            _existing = existing;
            _save = save;
            BuildUi(employees ?? new List<EmployeeChoice>());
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

        private void BuildUi(List<EmployeeChoice> employees)
        {
            bool isNew = _existing == null;

            Text = isNew ? "Create Account" : "Edit Account";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            BackColor = Color.White;
            Font = new Font("Segoe UI", 10F);

            Controls.Add(new Label
            {
                Text = isNew ? "Create a login account" : "Edit account",
                Font = new Font("Segoe UI", 15F, FontStyle.Bold),
                ForeColor = AppColors.Navy,
                AutoSize = true,
                Location = new Point(24, 18)
            });

            int y = 62;

            // ----- employee -----
            AddLabel("Employee *", y);
            if (isNew)
            {
                _cmbEmployee.Location = new Point(24, y + 24);
                _cmbEmployee.Width = 412;
                _cmbEmployee.DropDownStyle = ComboBoxStyle.DropDownList;
                foreach (EmployeeChoice c in employees) _cmbEmployee.Items.Add(c);
                Controls.Add(_cmbEmployee);
            }
            else
            {
                Controls.Add(new Label
                {
                    Text = $"{_existing!.EmployeeName}  ({_existing.Position})",
                    ForeColor = AppColors.Navy,
                    Font = new Font("Segoe UI", 10.5F, FontStyle.Bold),
                    Location = new Point(24, y + 26),
                    Size = new Size(412, 26)
                });
            }
            y += 60;

            // ----- username -----
            AddLabel("Username *", y);
            _txtUsername.Location = new Point(24, y + 24);
            _txtUsername.Width = 412;
            _txtUsername.MaxLength = 50;
            Controls.Add(_txtUsername);
            y += 60;

            // ----- role -----
            AddLabel(isNew ? "Role (set from the employee's position)" : "Role *", y);
            _cmbRole.Location = new Point(24, y + 24);
            _cmbRole.Width = 412;
            _cmbRole.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbRole.Items.AddRange(AccountRoles.All);
            _cmbRole.Enabled = !isNew;
            Controls.Add(_cmbRole);
            y += 60;

            // ----- password (new accounts only) -----
            if (isNew)
            {
                AddLabel("Password *", y);
                _txtPassword.Location = new Point(24, y + 24);
                _txtPassword.Width = 412;
                _txtPassword.MaxLength = 100;
                _txtPassword.UseSystemPasswordChar = true;
                Controls.Add(_txtPassword);
                y += 60;

                AddLabel("Confirm password *", y);
                _txtConfirm.Location = new Point(24, y + 24);
                _txtConfirm.Width = 412;
                _txtConfirm.MaxLength = 100;
                _txtConfirm.UseSystemPasswordChar = true;
                Controls.Add(_txtConfirm);
                y += 60;

                _chkShow.Text = "Show password";
                _chkShow.AutoSize = true;
                _chkShow.ForeColor = AppColors.Muted;
                _chkShow.Location = new Point(24, y);
                _chkShow.CheckedChanged += (s, e) =>
                {
                    _txtPassword.UseSystemPasswordChar = !_chkShow.Checked;
                    _txtConfirm.UseSystemPasswordChar = !_chkShow.Checked;
                };
                Controls.Add(_chkShow);

                _btnGenerate.Text = "GENERATE";
                _btnGenerate.Location = new Point(316, y - 6);
                _btnGenerate.Size = new Size(120, 30);
                Style(_btnGenerate, AppColors.Navy, Color.White);
                _btnGenerate.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
                _btnGenerate.Click += (s, e) =>
                {
                    string p = PasswordPolicy.Generate();
                    _txtPassword.Text = p;
                    _txtConfirm.Text = p;
                    _chkShow.Checked = true;        // so the administrator can read and pass it on
                };
                Controls.Add(_btnGenerate);
                y += 30;

                Controls.Add(new Label
                {
                    Text = PasswordPolicy.Hint,
                    ForeColor = AppColors.Muted,
                    Font = new Font("Segoe UI", 8.5F),
                    Location = new Point(24, y),
                    Size = new Size(412, 34)
                });
                y += 38;
            }

            _lblError.ForeColor = AppColors.Danger;
            _lblError.Location = new Point(24, y);
            _lblError.Size = new Size(412, 36);
            Controls.Add(_lblError);
            y += 42;

            _btnSave.Text = "SAVE";
            _btnSave.Location = new Point(24, y);
            _btnSave.Size = new Size(200, 42);
            Style(_btnSave, AppColors.Gold, AppColors.Navy);
            _btnSave.Click += async (s, e) => await SaveAsync();
            Controls.Add(_btnSave);

            _btnCancel.Text = "CANCEL";
            _btnCancel.Location = new Point(236, y);
            _btnCancel.Size = new Size(200, 42);
            Style(_btnCancel, AppColors.LightGray, AppColors.Navy);
            _btnCancel.DialogResult = DialogResult.Cancel;
            Controls.Add(_btnCancel);

            ClientSize = new Size(460, y + 66);
            AcceptButton = _btnSave;
            CancelButton = _btnCancel;

            if (isNew)
            {
                _cmbEmployee.SelectedIndexChanged += (s, e) =>
                {
                    if (_cmbEmployee.SelectedItem is EmployeeChoice c)
                        _cmbRole.SelectedItem = c.Position;
                };
                if (_cmbEmployee.Items.Count > 0) _cmbEmployee.SelectedIndex = 0;
            }
            else
            {
                _txtUsername.Text = _existing!.Username;
                _cmbRole.SelectedItem = _existing.Role;
            }
        }

        private async Task SaveAsync()
        {
            _lblError.Text = "";

            var input = new UserInput
            {
                UserId = _existing?.UserId ?? 0,
                Username = _txtUsername.Text,
                Role = _cmbRole.SelectedItem as string ?? ""
            };

            if (_existing == null)
            {
                if (_cmbEmployee.SelectedItem is not EmployeeChoice emp)
                {
                    _lblError.Text = "Please choose an employee.";
                    return;
                }
                if (_txtPassword.Text != _txtConfirm.Text)
                {
                    _lblError.Text = "The two passwords do not match.";
                    return;
                }
                input.EmployeeId = emp.Id;
                input.Password = _txtPassword.Text;
            }
            else
            {
                input.EmployeeId = _existing.EmployeeId;
            }

            _btnSave.Enabled = false;
            UseWaitCursor = true;
            try
            {
                OperationResult result = await _save(input);   // hashing is slow on purpose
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
                if (!IsDisposed)
                {
                    UseWaitCursor = false;
                    _btnSave.Enabled = true;
                }
            }
        }
    }
}